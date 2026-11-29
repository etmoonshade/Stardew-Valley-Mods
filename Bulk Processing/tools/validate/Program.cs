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
                // A content pack may add machines, art, or both, so a pack with an assets
                // folder and no machines folder is an ART PACK rather than a mistake -
                // examples/[BP] Example Art Pack is exactly that. The FIRST folder is the
                // mod itself and still has to have its definitions.
                bool isArtOnly = folder != root
                    && !Directory.Exists(Path.Combine(folder, "machines"))
                    && Directory.Exists(Path.Combine(folder, "assets"));

                if (isArtOnly)
                    continue;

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
            CheckStyleCollisions(args);
            CheckCapacityLadder();
            CheckSpriteNaming();

            // Structure only: which keys exist and which tokens they are given. Never the
            // wording, which is the author's to rewrite whenever they like.
            if (!I18nCheck.TryRun(root, Check, Warn))
            {
                Console.WriteLine();
                Console.WriteLine("skip  no Framework/ beside the definitions, so the translation checks did not run");
                Console.WriteLine("      (point this at the source tree to include them)");
            }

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

            // Only the description. There is deliberately no machine.<Id>.name any more:
            // the name is assembled from the tier and the vanilla machine the definition
            // derives from, both of which the game has already translated, and the shared
            // machine.tiered key is what puts those two in the right order for a language.
            // Warning about a missing per-machine name key would be asking for fourteen
            // keys back whose only content was English word order.
            string descriptionKey = $"machine.{definition.Id}.description";
            Warn(translations.ContainsKey(descriptionKey),
                $"{definition.Id}: no translation '{descriptionKey}'; it will fall back to English built from the definition");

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
            string spriteName = SpriteNaming.NameFor(definition);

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
                string expected = $"Stock/{SpriteNaming.BaseFile(tier.Key, spriteName)}";
                Check(sprites.Contains(expected), $"{definition.Id}: no sprite at assets/{expected}");
            }

            CheckSecondFrames(definition, spriteName, sprites);
        }

        /// <summary>Within one style, a machine's second frames are all-or-nothing.</summary>
        /// <remarks>
        /// This cannot ask whether the game animates a given machine: that is
        /// ShowNextIndexWhileWorking in Data/Machines, and this tool deliberately does not
        /// load the game. The mod checks that at runtime and logs an ERROR naming the file
        /// it wanted.
        ///
        /// What it CAN catch is the slip that actually happens - three tiers with a
        /// "(working)" file and the fourth without - which produces one machine in a set
        /// that stops animating, and which nothing else notices. A style with no second
        /// frames at all is left alone: most machines never draw one.
        /// </remarks>
        private static void CheckSecondFrames(MachineDefinition definition, string spriteName, HashSet<string> sprites)
        {
            var styles = sprites
                .Select(path => path.Substring(0, Math.Max(0, path.IndexOf('/'))))
                .Where(style => style.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(style => style, StringComparer.OrdinalIgnoreCase);

            foreach (string style in styles)
            {
                var have = new List<string>();
                var missing = new List<string>();

                foreach (Tier tier in Tiers.All)
                {
                    bool found = SpriteNaming
                        .SecondFrameFiles(tier.Key, spriteName)
                        .Any(file => sprites.Contains($"{style}/{file}"));

                    (found ? have : missing).Add(tier.Key);
                }

                Check(
                    have.Count == 0 || missing.Count == 0,
                    $"{definition.Id}: style '{style}' has a second animation frame for "
                    + $"{string.Join(", ", have)} but not {string.Join(", ", missing)}");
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

        /// <summary>
        /// The capacity arithmetic, as properties plus the figures this mod actually ships.
        /// </summary>
        /// <remarks>
        /// CapacityLadder is compiled in rather than copied, so these cannot drift from what
        /// the mod does. The per-operation counts are vanilla's own, measured from
        /// Data/Machines: the heavy furnace is handed 25 ore and can return 20 of something,
        /// the charcoal kiln is handed 10 wood and returns 1 coal, the wood chipper is handed
        /// 1 and returns up to 20, the example pack's slime egg-press is handed 100 slime.
        ///
        /// SHAPED AS PROPERTIES because the scheme changed on 2026-11-28. The old one scaled
        /// in fifths, so the answer sat on plateaus with sharp edges, and this check was a
        /// band table pinning each edge - 450, 500, 900, 1000 and so on up. That table caught
        /// all three bugs this arithmetic has had, and it is also why they were possible:
        /// edges exist to be got wrong by one. Scaling by a single factor has no edges, so a
        /// table of samples would pin nothing a reader could verify. What replaces it is the
        /// set of things any answer has to be true of, swept over every ceiling the supported
        /// range reaches, plus explicit rows for the figures already in people's saves.
        ///
        /// The No-limit rows are the 2026-11-26 regression. That setting lifts the ceiling on
        /// what a batch may PRODUCE, where the surplus is silently lost; it must not lift the
        /// ceiling on what the machine has to be HANDED, because the game refuses an input it
        /// cannot take from a single stack and a machine built past that cannot be loaded at
        /// all, by hand or by Automate.
        /// </remarks>
        private static void CheckCapacityLadder()
        {
            int[] wanted = { 10, 25, 50, 100 };
            const int noLimit = int.MaxValue;

            // ---- Properties, over every ceiling the supported range reaches ----
            // Supported starts at a ceiling of 5, which is 199 items an operation at a
            // vanilla stack. Below that the floor and the ceiling conflict and tiers tie,
            // which is checked on its own further down.
            const int sweptFrom = 5;
            const int sweptTo = 2000;
            var faults = new List<string>();

            for (int ceiling = sweptFrom; ceiling <= sweptTo; ceiling++)
            {
                int[] got = CapacityLadder.Ladder(wanted, ceiling);

                if (got.Length != wanted.Length)
                {
                    faults.Add($"ceiling {ceiling}: {got.Length} tiers, not {wanted.Length}");
                    continue;
                }

                for (int i = 1; i < got.Length; i++)
                {
                    if (got[i] <= got[i - 1])
                        faults.Add($"ceiling {ceiling}: {Show(got)} does not climb at tier {i}");
                }

                for (int i = 0; i < got.Length; i++)
                {
                    if (got[i] > ceiling)
                        faults.Add($"ceiling {ceiling}: {Show(got)} puts tier {i} over the ceiling");

                    if (got[i] > wanted[i])
                        faults.Add($"ceiling {ceiling}: {Show(got)} puts tier {i} above what was asked for");

                    if (got[i] < Math.Min(CapacityLadder.SmallestBottomTier + i, wanted[i]))
                        faults.Add($"ceiling {ceiling}: {Show(got)} puts tier {i} under its floor");
                }

                // Monotone in the ceiling: more room must never buy less machine. Compared
                // against one step down rather than across the sweep, which is the same claim
                // one pair at a time. This is the property the 2026-11-28 complaint was about
                // - a ceiling of 49 buying less than a ceiling of 40 would is the same fault
                // in a different scheme.
                if (ceiling > sweptFrom)
                {
                    int[] tighter = CapacityLadder.Ladder(wanted, ceiling - 1);
                    for (int i = 0; i < got.Length; i++)
                    {
                        if (got[i] < tighter[i])
                            faults.Add($"ceiling {ceiling}: {Show(got)} is smaller at tier {i} than {Show(tighter)} is at {ceiling - 1}");
                    }
                }
            }

            Check(faults.Count == 0,
                faults.Count == 0
                    ? $"every ladder from a ceiling of {sweptFrom} to {sweptTo} climbs, fits, honours its floor and never exceeds what was asked"
                    : $"{faults.Count} bad ladders in the swept range, first: {faults[0]}");

            // The whole ladder wherever there is room for it. Nothing may cut a tier that
            // fits, which is the old scheme's complaint stated as a rule.
            Check(CapacityLadder.Ladder(wanted, 100).SequenceEqual(wanted),
                "a ceiling of exactly the top tier should leave the ladder whole");
            Check(CapacityLadder.Ladder(wanted, 101).SequenceEqual(wanted),
                "a ceiling above the top tier should leave the ladder whole");
            Check(CapacityLadder.Ladder(wanted, noLimit).SequenceEqual(wanted),
                "an unlimited ceiling should leave the ladder alone");
            Check(CapacityLadder.Ceiling(int.MaxValue, 25) == int.MaxValue,
                "an unlimited limit should give an unlimited ceiling");

            // ---- The figures that are in saves and on the README's table ----
            var rows = new (string Name, int Stack, int OutputLimit, int LoadPer, int OutputPer, int[] Expect)[]
            {
                // Detect, which is both limits at once. These are the numbers the tooltips
                // show and the README's table prints, so they are spelled out rather than
                // left to the properties above.
                ("furnace, 999 stack", 999, 999, 5, 3, new[] { 10, 25, 50, 100 }),
                ("bait maker, 999 stack", 999, 999, 1, 10, new[] { 10, 25, 50, 99 }),
                ("charcoal kiln, 999 stack", 999, 999, 10, 1, new[] { 10, 25, 50, 99 }),
                ("mayonnaise machine, 999 stack", 999, 999, 1, 10, new[] { 10, 25, 50, 99 }),
                ("heavy furnace, 999 stack", 999, 999, 25, 20, new[] { 4, 10, 20, 39 }),
                ("wood chipper, 999 stack", 999, 999, 1, 20, new[] { 5, 12, 25, 49 }),

                // The example pack's machine, which the old scheme gave up on and handed four
                // identical numbers. It is most of the reason the scheme changed.
                ("slime egg-press, 999 stack", 999, 999, 100, 1, new[] { 2, 3, 5, 9 }),

                // No limit: an unlimited OUTPUT must leave the loading side alone.
                ("heavy furnace, 999 stack, No limit", 999, noLimit, 25, 20, new[] { 4, 10, 20, 39 }),
                ("charcoal kiln, 999 stack, No limit", 999, noLimit, 10, 1, new[] { 10, 25, 50, 99 }),
                ("slime egg-press, 999 stack, No limit", 999, noLimit, 100, 1, new[] { 2, 3, 5, 9 }),

                // ... while still lifting it where only the output was binding.
                ("wood chipper, 999 stack, No limit", 999, noLimit, 1, 20, new[] { 10, 25, 50, 100 }),
                ("bait maker, 999 stack, No limit", 999, noLimit, 1, 10, new[] { 10, 25, 50, 100 }),

                // Clamp to 999 with a stack mod installed: the loading side is held to 999
                // too, because the player is saying not to trust the detected figure.
                ("heavy furnace, 9999 stack, Clamp to 999", 999, 999, 25, 20, new[] { 4, 10, 20, 39 }),

                // 2,500 is the figure the README quotes as "everything at full capacity", and
                // it is exact rather than round: the heavy furnace needs 25 x 100 in one load,
                // and one item less in a stack costs it the top tier.
                ("heavy furnace, 2500 stack", 2500, 2500, 25, 20, new[] { 10, 25, 50, 100 }),
                ("heavy furnace, 2499 stack", 2499, 2499, 25, 20, new[] { 10, 25, 50, 99 }),
                ("wood chipper, 2500 stack", 2500, 2500, 1, 20, new[] { 10, 25, 50, 100 }),
            };

            foreach (var row in rows)
            {
                int ceiling = CapacityLadder.CeilingFor(row.Stack, row.LoadPer, row.OutputLimit, row.OutputPer);
                int[] got = CapacityLadder.Ladder(wanted, ceiling);

                Check(got.SequenceEqual(row.Expect),
                    $"{row.Name}: expected {Show(row.Expect)}, got {Show(got)}");
            }

            // Which note a tooltip shows is read off the ladder by MachineRegistry: a tier is
            // trimmed when it came back under what was asked for, and the machine is scaled
            // down when even its bottom tier did. Both are reachable and the wrong note is
            // worse than none, so both are pinned.
            int[] held = CapacityLadder.Ladder(wanted, CapacityLadder.Ceiling(999, 10));
            Check(held[0] == wanted[0] && held[3] < wanted[3],
                "a machine held to 99 by its own output keeps a full bottom tier, so it reads as trimmed rather than scaled down");

            int[] smaller = CapacityLadder.Ladder(wanted, CapacityLadder.Ceiling(999, 25));
            Check(smaller[0] < wanted[0],
                "the heavy furnace's bottom tier comes down too, so it reads as scaled down");

            // The floor, which is this pack's taste about its own machines rather than a rule
            // about anybody else's: a definition that declares a smaller ladder keeps it.
            Check(CapacityLadder.Ladder(wanted, 5).SequenceEqual(new[] { 2, 3, 4, 5 }),
                "the smallest supported ceiling gives exactly the floor");
            Check(CapacityLadder.Ladder(wanted, 9).SequenceEqual(new[] { 2, 3, 5, 9 }),
                "the floor lifts the tiers under it and leaves the ones that clear it alone");
            Check(CapacityLadder.Ladder(new[] { 1, 2, 3, 4 }, 4).SequenceEqual(new[] { 1, 2, 3, 4 }),
                "a declared ladder below this pack's floor is left as declared when it fits");

            // Below a ceiling of 5 the floor cannot be honoured and tiers tie. Unsupported,
            // but REACHABLE TWO WAYS and not hypothetical: a machine wanting 200 items an
            // operation gets there at a vanilla stack, and any machine gets there if the
            // player lowers the stack far enough. The second route is the one that has
            // actually been walked - the example pack's Slime Egg-Press wants 100 an
            // operation, so a stack of 400 puts its ceiling at 4, and TESTING.md item 143
            // records 2 / 3 / 4 / 4 in game from exactly that.
            //
            // A tie is still better than refusing to build a machine somebody has already
            // placed, which would be an Error Item. Both the shape and the tie are pinned,
            // because they fail differently: 2/3/4/4 and 2/2/2/2 both fail to climb, and
            // only one of them is this clamp still working.
            Check(CapacityLadder.Ladder(wanted, 4).SequenceEqual(new[] { 2, 3, 4, 4 }),
                "a ceiling of 4 clamps the floor's top rung, tying the top two tiers");
            Check(!Climbs(CapacityLadder.Ladder(wanted, 4)),
                "a ceiling of 4 cannot give four distinct tiers, and the ladder does not pretend otherwise");
            Check(Climbs(CapacityLadder.Ladder(wanted, 5)),
                "a ceiling of 5 is the first that can");
        }

        /// <summary>Whether every tier of a ladder is larger than the one below it.</summary>
        private static bool Climbs(int[] ladder)
        {
            for (int i = 1; i < ladder.Length; i++)
            {
                if (ladder[i] <= ladder[i - 1])
                    return false;
            }

            return true;
        }

        /// <summary>No two sources may offer a style of the same name.</summary>
        /// <remarks>
        /// The mod is scanned before any content pack and the FIRST source offering a file
        /// wins, so a pack folder sharing a style name with one shipped here is shadowed
        /// completely: every sprite in it is ignored and nothing is logged, because from
        /// the mod's side the file was found. The pack author sees their art simply not
        /// appear, with the style still in the dropdown because the shadowing source put
        /// it there.
        ///
        /// Checked here because the likeliest way to hit it is copying the example art
        /// pack and renaming its folder to the style it was copied from, and because
        /// `examples/[BP] Example Art Pack/README.md` tells authors the rule - a rule with
        /// no check behind it is the kind that drifts.
        ///
        /// Only fires on a multi-folder run. One folder cannot collide with itself: a
        /// style IS a folder, so the names are distinct by the filesystem's doing.
        /// </remarks>
        private static void CheckStyleCollisions(string[] folders)
        {
            var sources = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (string folder in folders)
            {
                string assets = Path.Combine(folder, "assets");
                if (!Directory.Exists(assets))
                    continue;

                foreach (string style in Directory.EnumerateDirectories(assets).Select(Path.GetFileName))
                {
                    if (!sources.TryGetValue(style, out List<string> offering))
                        sources[style] = offering = new List<string>();

                    offering.Add(folder);
                }
            }

            foreach ((string style, List<string> offering) in sources.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                Check(offering.Count == 1,
                    $"the '{style}' art style is offered by {offering.Count} sources, so all but the first are "
                    + $"silently ignored: {string.Join(", ", offering)}");
            }
        }

        /// <summary>The sprite-name fall-through, which nothing in this pack exercises.</summary>
        /// <remarks>
        /// Pinned precisely BECAUSE nothing in the pack sets SpriteName any more - the
        /// preserves jar was the last and gave it up on 2026-11-28. Every other check here
        /// reads the shipped definitions, so with no definition declaring one, dropping
        /// SpriteName support altogether would have passed the whole suite in silence while
        /// quietly breaking any content pack that relies on it.
        ///
        /// Synthetic definitions rather than the shipped ones, since the case under test is
        /// one this pack deliberately no longer has.
        /// </remarks>
        private static void CheckSpriteNaming()
        {
            Check(SpriteNaming.NameFor(new MachineDefinition { Id = "X", Name = "Preserves Jar" }) == "Preserves Jar",
                "with no SpriteName the art is filed under the machine's Name");

            Check(SpriteNaming.NameFor(new MachineDefinition { Id = "X", Name = "Preserves Jar", SpriteName = "Jar" }) == "Jar",
                "a declared SpriteName wins over Name, which is the whole point of the field");

            Check(SpriteNaming.NameFor(new MachineDefinition { Id = "SlimeEggPress" }) == "SlimeEggPress",
                "a definition naming neither falls through to its Id");

            // Blank is unset, the same way DefinitionMerger.Pick reads it.
            Check(SpriteNaming.NameFor(new MachineDefinition { Id = "X", Name = "Loom", SpriteName = "  " }) == "Loom",
                "a blank SpriteName is no SpriteName, not a filename with a hole in it");

            // The filename shape itself, which the mod and this tool both build from.
            Check(SpriteNaming.BaseFile("Copper", "Preserves Jar") == "Copper Preserves Jar.png",
                "a sprite filename is tier, space, machine, .png");
            Check(SpriteNaming.SecondFrameFiles("Iridium", "Furnace").First() == "Iridium Furnace (working).png",
                "the second frame is tried as (working) before (ready)");
        }

        private static string Show(int[] values)
        {
            return string.Join(" / ", values);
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
