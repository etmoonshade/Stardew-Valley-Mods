using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BulkProcessing.Framework;
using Newtonsoft.Json;

namespace BulkProcessing.Tools
{
    /// <summary>
    /// Checks the machine definitions without launching the game.
    /// </summary>
    /// <remarks>
    /// What this can check, and what it deliberately does not:
    ///
    /// CAN - the definitions parse into the mod's own classes, pass the mod's own
    /// validator, name distinct ids, point at plausible machines, have the translations
    /// and the artwork they claim, and declare aging timings in a sane range.
    ///
    /// DOES NOT - compare the resulting machine rules against vanilla's, which is most of
    /// what the Content Patcher version's audit exists for. There is nothing to compare:
    /// the rules are vanilla's own, cloned and multiplied at runtime, so the failure mode
    /// that audit catches cannot occur here.
    ///
    /// usage: validate &lt;mod folder&gt;
    /// </remarks>
    internal static class Program
    {
        private static int Failures;
        private static int Warnings;
        private static int Checks;

        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.Error.WriteLine("usage: validate <mod folder> [content pack folder ...]");
                return 2;
            }

            string root = args[0];
            Console.WriteLine($"Validating {root}");
            foreach (string pack in args.Skip(1))
                Console.WriteLine($"     +  {pack}");
            Console.WriteLine();

            // Merged exactly as the mod merges, using the mod's own DefinitionMerger, so a
            // content pack that only extends an existing machine is judged on the result
            // rather than on its own half of it. Validating a pack on its own reports a
            // missing DeriveFrom, which is correct for a file and wrong for a machine.
            var merged = new Dictionary<string, MachineDefinition>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();

            foreach (string folder in args)
            {
                List<MachineDefinition> read = ReadDefinitions(Path.Combine(folder, "machines"));
                if (read == null)
                    return 2;

                CheckDistinctIds(read, folder);

                foreach (MachineDefinition definition in read)
                {
                    if (string.IsNullOrWhiteSpace(definition.Id))
                    {
                        Check(false, $"{folder}: a definition has no Id");
                        continue;
                    }

                    if (merged.TryGetValue(definition.Id, out MachineDefinition existing))
                        DefinitionMerger.Overlay(existing, definition);
                    else
                    {
                        merged[definition.Id] = definition;
                        order.Add(definition.Id);
                    }
                }
            }

            // Translations and sprites may come from any of the folders, since each source
            // is searched for its own.
            Dictionary<string, string> translations = ReadAllTranslations(args);
            HashSet<string> sprites = ReadAllSprites(args);

            foreach (string id in order)
            {
                MachineDefinition definition = merged[id];
                CheckValidator(definition);
                CheckDeriveFrom(definition);
                CheckTranslations(definition, translations);
                CheckSprites(definition, sprites);
                CheckAging(definition);
            }

            CheckApiIsPublic(Path.Combine(root, "BulkProcessing.dll"));

            Console.WriteLine();
            Console.WriteLine($"{merged.Count} definitions, {Checks} checks, {Failures} failures, {Warnings} warnings.");
            return Failures == 0 ? 0 : 1;
        }

        /*********
        ** Checks
        *********/
        private static void CheckDistinctIds(List<MachineDefinition> definitions, string folder)
        {
            foreach (IGrouping<string, MachineDefinition> group in definitions.GroupBy(d => d.Id, StringComparer.OrdinalIgnoreCase))
            {
                Check(group.Count() == 1, $"{folder}: id '{group.Key}' is declared {group.Count()} times in one folder");
            }
        }

        private static void CheckValidator(MachineDefinition definition)
        {
            string error = DefinitionValidator.Validate(definition);
            Check(error == null, $"{definition.Id}: {error}");
        }

        private static void CheckDeriveFrom(MachineDefinition definition)
        {
            Check(
                definition.DeriveFrom != null && definition.DeriveFrom.StartsWith("(BC)", StringComparison.Ordinal),
                $"{definition.Id}: DeriveFrom '{definition.DeriveFrom}' is not a big craftable id");
        }

        private static void CheckTranslations(MachineDefinition definition, Dictionary<string, string> translations)
        {
            if (translations == null)
                return;

            foreach (string suffix in new[] { "name", "description" })
            {
                string key = $"machine.{definition.Id}.{suffix}";
                Warn(translations.ContainsKey(key), $"{definition.Id}: no translation '{key}'; it will fall back to English built from the definition");
            }

            // A description that quotes a number must take it as a token, or it goes stale
            // the moment a capacity changes - which is exactly how the heavy furnace
            // tooltips came to be wrong in the data version.
            if (translations.TryGetValue($"machine.{definition.Id}.description", out string description))
            {
                bool hasDigits = description.Any(char.IsDigit);
                bool hasToken = description.Contains("{{");
                Check(!hasDigits || hasToken,
                    $"{definition.Id}: description has a literal number and no token: \"{description}\"");

                foreach (string token in Tokens(description))
                {
                    bool known = token is "count" or "machine" or "input" or "fuel" or "output"
                                 || (definition.DescriptionTokens?.ContainsKey(token) ?? false);
                    Check(known, $"{definition.Id}: description uses {{{{{token}}}}}, which nothing supplies");
                }
            }
        }

        private static void CheckSprites(MachineDefinition definition, HashSet<string> sprites)
        {
            string spriteName = definition.SpriteName ?? definition.Name ?? definition.Id;

            // A FAILURE, not a warning. Stock is the fallback for every other style, so
            // any machine that ships should have Stock art at every tier; without it the
            // machine wears the face of the thing it scales, which is the one case where
            // a player cannot tell a bulk machine from an ordinary one.
            //
            // This was briefly downgraded to a warning so the example content pack, which
            // deliberately ships no art, would validate cleanly. That was the wrong way
            // round: the example should fail this check, because a pack author adding a
            // machine needs telling the same thing.
            foreach (Tier tier in Tiers.All)
            {
                string expected = $"Stock/{tier.Key} {spriteName}.png";
                Check(sprites.Contains(expected), $"{definition.Id}: no sprite at assets/{expected}");
            }
        }

        private static void CheckAging(MachineDefinition definition)
        {
            if (definition.Aging?.Products == null)
                return;

            foreach (AgingProduct product in definition.Aging.Products)
            {
                // Vanilla's own range is 3.5 to 14 days a step. Well outside that is more
                // likely a minutes-for-days slip than a deliberate choice.
                Check(product.DaysPerStep is >= 0.5 and <= 60,
                    $"{definition.Id}/{product.Id}: {product.DaysPerStep} days a step is outside the plausible range");

                Check(product.Input == null || product.Input.StartsWith("(", StringComparison.Ordinal),
                    $"{definition.Id}/{product.Id}: input '{product.Input}' is not a qualified item id");
            }
        }

        /// <summary>
        /// The API instance's type must be public, or no other mod can reach it.
        /// </summary>
        /// <remarks>
        /// Added because this shipped broken once. SMAPI builds its proxy from the
        /// INSTANCE's type rather than from the interface it implements, so an internal
        /// class produces one warning at startup and no other symptom:
        ///
        ///   "Bulk Processing provides an API instance with a non-public type. This isn't
        ///    currently supported, so the API won't be available to other mods."
        ///
        /// Read from the built assembly's metadata rather than from the source, so it
        /// checks what actually shipped. MetadataLoadContext never runs any of it.
        /// </remarks>
        private static void CheckApiIsPublic(string dllPath)
        {
            if (!File.Exists(dllPath))
            {
                // Said out loud rather than skipped quietly. A check that silently does
                // not run reads as a check that passed, and the count moving from 190 to
                // 188 is not something anyone would notice.
                Console.WriteLine($"skip  no BulkProcessing.dll beside the definitions, so the API visibility check did not run");
                Console.WriteLine($"      (point this at a built mod folder, e.g. bin/Debug/net6.0, to include it)");
                return;
            }

            try
            {
                var searchPaths = new List<string>();
                searchPaths.AddRange(Directory.GetFiles(Path.GetDirectoryName(dllPath), "*.dll"));
                searchPaths.AddRange(Directory.GetFiles(GamePath, "*.dll"));
                searchPaths.AddRange(Directory.GetFiles(Path.Combine(GamePath, "smapi-internal"), "*.dll"));

                using var context = new MetadataLoadContext(new PathAssemblyResolver(searchPaths));
                Assembly assembly = context.LoadFromAssemblyPath(dllPath);

                Type api = assembly.GetType("BulkProcessing.BulkProcessingApi");
                Check(api != null, "BulkProcessing.BulkProcessingApi is missing from the built assembly");

                if (api != null)
                {
                    Check(api.IsPublic,
                        "BulkProcessing.BulkProcessingApi is not public, so SMAPI will refuse to hand it to other mods");
                }
            }
            catch (Exception ex)
            {
                Warn(false, $"could not read {Path.GetFileName(dllPath)} to check the API type: {ex.Message}");
            }
        }

        /// <summary>Where the game and SMAPI assemblies live, for resolving references.</summary>
        private const string GamePath = @"C:\Steam\steamapps\common\Stardew Valley";

        /*********
        ** Reading
        *********/
        private static List<MachineDefinition> ReadDefinitions(string folder)
        {
            if (!Directory.Exists(folder))
            {
                Console.Error.WriteLine($"No machines folder at {folder}");
                return null;
            }

            var all = new List<MachineDefinition>();
            foreach (string path in Directory.EnumerateFiles(folder, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var file = JsonConvert.DeserializeObject<DefinitionFileShape>(File.ReadAllText(path));
                    if (file?.Machines == null)
                    {
                        Check(false, $"{Path.GetFileName(path)}: no Machines array");
                        continue;
                    }
                    all.AddRange(file.Machines);
                }
                catch (Exception ex)
                {
                    Check(false, $"{Path.GetFileName(path)}: {ex.Message}");
                }
            }

            return all;
        }

        /// <summary>Every folder's translations, flattened, since each source supplies
        /// its own and the mod looks in all of them.</summary>
        private static Dictionary<string, string> ReadAllTranslations(IEnumerable<string> folders)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (string folder in folders)
            {
                string path = Path.Combine(folder, "i18n", "default.json");
                if (!File.Exists(path))
                    continue;

                var read = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path));
                if (read == null)
                    continue;

                foreach (KeyValuePair<string, string> pair in read)
                    all[pair.Key] = pair.Value;
            }

            return all;
        }

        private static HashSet<string> ReadAllSprites(IEnumerable<string> folders)
        {
            var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string folder in folders)
                all.UnionWith(ReadSprites(Path.Combine(folder, "assets")));
            return all;
        }

        /// <summary>Every sprite on disk, as "Style/File.png".</summary>
        private static HashSet<string> ReadSprites(string root)
        {
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(root))
                return found;

            foreach (string path in Directory.EnumerateFiles(root, "*.png", SearchOption.AllDirectories))
            {
                string style = Path.GetFileName(Path.GetDirectoryName(path));
                found.Add($"{style}/{Path.GetFileName(path)}");
            }

            return found;
        }

        private static IEnumerable<string> Tokens(string text)
        {
            int at = 0;
            while (true)
            {
                int open = text.IndexOf("{{", at, StringComparison.Ordinal);
                if (open < 0)
                    yield break;

                int close = text.IndexOf("}}", open, StringComparison.Ordinal);
                if (close < 0)
                    yield break;

                yield return text.Substring(open + 2, close - open - 2).Trim();
                at = close + 2;
            }
        }

        /*********
        ** Reporting
        *********/
        private static void Check(bool ok, string message)
        {
            Checks++;
            if (ok)
                return;

            Failures++;
            Console.WriteLine("FAIL  " + message);
        }

        /// <summary>Something worth saying that is not wrong.</summary>
        private static void Warn(bool ok, string message)
        {
            Checks++;
            if (ok)
                return;

            Warnings++;
            Console.WriteLine("warn  " + message);
        }

        private sealed class DefinitionFileShape
        {
            public string Format { get; set; }
            public List<MachineDefinition> Machines { get; set; }
        }
    }
}
