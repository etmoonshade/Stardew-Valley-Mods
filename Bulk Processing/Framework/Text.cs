using System;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Player-facing strings, looked up in the right mod's translations.
    /// </summary>
    /// <remarks>
    /// A machine's text is looked for in whichever mod or content pack supplied the
    /// definition first, then here, then falls back to an English string built from the
    /// definition itself. That ordering is what lets someone else add a machine and have
    /// it named properly in their own language files, without anything being added to this
    /// mod - and lets them add one with no i18n at all and still see a sensible name.
    /// </remarks>
    internal sealed class Text
    {
        /*********
        ** Fields
        *********/
        private readonly ITranslationHelper Mine;

        /*********
        ** Public methods
        *********/
        public Text(ITranslationHelper mine)
        {
            this.Mine = mine;
        }

        /// <summary>The display name of a machine at one tier, e.g. "Copper Furnace".</summary>
        /// <remarks>
        /// Three routes, in order. A per-machine key still wins, which is how a content
        /// pack names its own machine - the example pack does exactly that. Failing that,
        /// one shared key assembles the name out of the tier and the machine, so a
        /// translation can put the two in whichever order its language wants rather than
        /// being stuck with English order fourteen times over. The code fallback is last
        /// and is only reached if the shared key is missing too.
        ///
        /// WITH rawVanillaDisplayName THE RESULT IS A TOKENIZABLE STRING, not a finished
        /// one: it can carry a [LocalizedText ...] token through the middle of itself, and
        /// it is only fit for a data field the game runs through TokenParser. Do not log it
        /// or draw it. Without that argument the result is finished and safe anywhere.
        /// </remarks>
        /// <param name="rawVanillaDisplayName">The DisplayName of the machine this one
        /// derives from, UNRESOLVED, where the caller already has it - see
        /// BaseMachineName.</param>
        public string MachineName(MachineDefinition definition, Tier tier, string rawVanillaDisplayName = null)
        {
            string tierName = this.TierName(tier);
            string baseName = this.BaseMachineName(definition, rawVanillaDisplayName);

            // Both token objects are written out in full on purpose. Hoisting them into a
            // local reads better and silently blinds the validator: its token check reads
            // the anonymous object at the call site to learn which tokens are supplied, and
            // a variable gives it nothing to read, so it skips the site instead of failing.
            // Measured, not guessed - hoisting these two cost 28 checks.
            return this.Lookup(
                       definition,
                       $"machine.{definition.Id}.name",
                       new { tier = tierName, machine = baseName })
                   ?? this.Lookup(
                       definition,
                       "machine.tiered",
                       new { tier = tierName, machine = baseName })
                   ?? $"{tierName} {baseName}";
        }

        /// <summary>The name of a machine kind without a tier on it, e.g. "Cask".</summary>
        /// <remarks>
        /// Read off the vanilla machine this one derives from, which is the same trick the
        /// cask product rows use and it works here for the same reason: every machine in
        /// this pack is a bigger version of one the game already has and already names, in
        /// the player's language. That is what the config rows want - "Cask", not "Copper
        /// Cask" - and it is what {{machine}} fills in the tiered name.
        ///
        /// The per-machine key is first and nothing ships one. It is the way to disagree
        /// with the game on purpose: setting machine.PreservesJar.base to "Jar" shortens
        /// both the config row and "Copper Preserves Jar" in one place.
        ///
        /// A RAW NAME IS RETURNED UNRESOLVED, tokens and all. It used to go through
        /// TokenParser.ParseText here, which is what broke item 121 in TESTING.md: the only
        /// caller that supplies one is the Data/BigCraftables editor, running during that
        /// asset's load, and resolving the token that early gave English no matter what
        /// language the game was in - either because the parse itself came out English or
        /// because it came out empty and the chain fell through to definition.Name. The
        /// string was then frozen in the asset, so a restart in French did not help and the
        /// item read "Gold Heavy Furnace" while the config rows, composed live per menu,
        /// read French.
        ///
        /// Handing the token through instead puts the resolving where it belongs. Read off
        /// the game's IL with tools/ilpeek, not assumed:
        /// BigCraftableDataDefinition.GetData runs DisplayName and Description through
        /// TokenParser.ParseText as it builds the ParsedItemData, and TokenParser.ParseText
        /// opens with IndexOf('[') over the whole string, so a token sitting in the middle
        /// of "Gold [LocalizedText Strings\BigCraftables:HeavyFurnace]" is found and
        /// resolved per draw, in whatever language is current. machine.tiered keeps deciding
        /// the word order, because the token is only what fills {{machine}}.
        /// </remarks>
        /// <param name="rawVanillaDisplayName">
        /// The DisplayName of the machine this one derives from, straight out of
        /// Data/BigCraftables and NOT resolved, where the caller already has it. The
        /// Data/BigCraftables editor must pass it, because it runs DURING that asset's
        /// load: the registry resolves a (BC) id by reading Game1.bigCraftableData, and the
        /// IL of BigCraftableDataDefinition.GetRawData does a plain TryGetValue on that
        /// static with no lazy load behind it - so inside the load that assigns it, there is
        /// nothing there to read. Every other caller runs later and leaves this null, and
        /// gets a finished string off the item registry below.
        /// </param>
        public string BaseMachineName(MachineDefinition definition, string rawVanillaDisplayName = null)
        {
            string translated = this.Lookup(definition, $"machine.{definition.Id}.base", null);
            if (translated != null)
                return translated;

            if (!string.IsNullOrWhiteSpace(rawVanillaDisplayName))
                return rawVanillaDisplayName;

            // Guarded on the static rather than wrapped in a catch, because the IL says
            // exactly what goes wrong: an unguarded TryGetValue on a null dictionary. A
            // caller that reaches here too early gets the English fallback, not a crash.
            if (!string.IsNullOrWhiteSpace(definition?.DeriveFrom) && Game1.bigCraftableData != null)
            {
                ParsedItemData data = ItemRegistry.GetData(definition.DeriveFrom);
                if (data != null && !data.IsErrorItem)
                    return data.DisplayName;
            }

            return definition?.Name ?? definition?.Id;
        }

        /// <summary>The tooltip for a machine at one tier.</summary>
        /// <param name="machine">The machine being described. Where the stack limit cut its
        /// capacity the tooltip says so, rather than quietly disagreeing with the config.</param>
        public string MachineDescription(BulkMachine machine)
        {
            MachineDefinition definition = machine.Definition;

            string text = this.Lookup(
                definition,
                $"machine.{definition.Id}.description",
                DescriptionTokens(definition, machine.Capacity, machine.Operation))
                ?? $"Processes {machine.Capacity} items at a time.";

            // Two different situations, and saying the wrong one is worse than saying
            // nothing. A trimmed machine is the normal size except at the top, where its own
            // output or load would pass a stack; a scaled-down one is smaller at every tier.
            // The two i18n keys predate the 2026-11-28 scheme change and still read
            // correctly, so they keep their names - a renamed key is a lost translation.
            string note = machine.OnReducedLadder
                ? this.Note("msg.stackLadder", "Scaled down at every tier, because a full load at the normal capacity would not fit in a single stack.")
                : machine.WasTrimmed
                    ? this.Note("msg.stackNote", "Trimmed to fit one inventory stack.")
                    : null;

            return note == null ? text : text + " " + note;
        }

        private string Note(string key, string fallback)
        {
            Translation translation = this.Mine.Get(key);
            return translation.HasValue() ? translation.ToString() : fallback;
        }

        /// <summary>
        /// The tokens a description may use: the capacity, the machine name, and any ratio
        /// the definition declares.
        /// </summary>
        /// <remarks>
        /// A dictionary rather than an anonymous type, because the extra tokens are not
        /// known until the definition is read - which is the point of them.
        /// </remarks>
        private static Dictionary<string, object> DescriptionTokens(MachineDefinition definition, int capacity, MachineOperation operation)
        {
            var tokens = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                ["count"] = capacity,
                ["machine"] = definition.Name ?? definition.Id
            };

            // Measured from the machine's own rules rather than declared, so a tooltip
            // cannot drift from what the machine does. {{output}} is already formatted as
            // "100" or "100 to 120", because a range is the machine's business and not
            // something every translation should have to assemble.
            if (operation != null)
            {
                tokens["input"] = operation.Input;
                tokens["fuel"] = operation.Fuel;
                tokens["output"] = operation.OutputRange;
            }

            if (definition.DescriptionTokens != null)
            {
                foreach (KeyValuePair<string, double> pair in definition.DescriptionTokens)
                    tokens[pair.Key] = (int)Math.Round(pair.Value * capacity, MidpointRounding.AwayFromZero);
            }

            return tokens;
        }

        /// <summary>The name of an aging product, for the config menu.</summary>
        /// <remarks>
        /// The game already knows what the player calls the item, in the player's own
        /// language, so this asks it instead of shipping a key per product. That is not
        /// only shorter: the six products read out of vanilla's cask data never had keys
        /// and so were hard-coded English whatever language the game was in, and a
        /// translator handed a key per product would have been re-translating names the
        /// game had already translated, with nothing keeping the two spellings together.
        ///
        /// ParsedItemData.DisplayName is the BASE name, not the flavoured one.
        /// Object.GetObjectDisplayName reads this same field and then wraps it, which is
        /// how "Starfruit Dried Fruit" gets built - so a config row that governs every
        /// flavour at once wants exactly the unwrapped field.
        ///
        /// The i18n lookup stays first, as an override. Nothing in this mod supplies one
        /// any more, but it is the only route for a product declared by context tag
        /// rather than an item id, and it lets a content pack label a row differently
        /// from the item it accepts.
        /// </remarks>
        public string ProductName(MachineDefinition definition, AgingProduct product)
        {
            string translated = this.Lookup(definition, $"product.{product.Id}.name", null);
            if (translated != null)
                return translated;

            if (!string.IsNullOrWhiteSpace(product.Input))
            {
                ParsedItemData data = ItemRegistry.GetData(product.Input);
                if (data != null && !data.IsErrorItem)
                    return data.DisplayName;
            }

            return Humanise(product.Id);
        }

        /// <summary>Shown when a machine is offered too few items.</summary>
        public string NeedsCount(int count)
        {
            Translation translation = this.Mine.Get("msg.needsCount", new { count });
            return translation.HasValue() ? translation.ToString() : $"Needs {count} at a time.";
        }

        /// <summary>Shown when a machine is offered too little fuel.</summary>
        public string NeedsFuel(int count)
        {
            Translation translation = this.Mine.Get("msg.needsFuel", new { count });
            return translation.HasValue() ? translation.ToString() : $"Needs {count} coal.";
        }

        /// <summary>An art style a machine is set to that is no longer on disk.</summary>
        /// <remarks>
        /// Marked rather than hidden, so the dropdown shows the player what their setting
        /// actually says instead of a value that silently is not being used.
        /// </remarks>
        public string NotInstalled(string style)
        {
            Translation translation = this.Mine.Get("config.appearance.notInstalled", new { style });
            return translation.HasValue() ? translation.ToString() : $"{style} (not installed)";
        }

        /// <summary>The name of a tier, e.g. "Copper".</summary>
        public string TierName(Tier tier)
        {
            Translation translation = this.Mine.Get($"tier.{tier.Key.ToLowerInvariant()}");
            return translation.HasValue() ? translation.ToString() : tier.Key;
        }

        /*********
        ** Private methods
        *********/
        /// <summary>Try the definition's own source, then this mod. Null if neither has
        /// the key.</summary>
        private string Lookup(MachineDefinition definition, string key, object tokens)
        {
            foreach (ITranslationHelper source in this.Sources(definition))
            {
                if (source == null)
                    continue;

                Translation translation = tokens == null
                    ? source.Get(key)
                    : source.Get(key, tokens);

                if (translation.HasValue())
                    return translation.ToString();
            }

            return null;
        }

        private IEnumerable<ITranslationHelper> Sources(MachineDefinition definition)
        {
            if (definition?.Translations != null && !ReferenceEquals(definition.Translations, this.Mine))
                yield return definition.Translations;

            yield return this.Mine;
        }

        /// <summary>"GoatCheese" to "Goat Cheese", for a product with no translation.</summary>
        private static string Humanise(string id)
        {
            if (string.IsNullOrEmpty(id))
                return string.Empty;

            var builder = new System.Text.StringBuilder(id.Length + 4);
            for (int i = 0; i < id.Length; i++)
            {
                if (i > 0 && char.IsUpper(id[i]) && !char.IsUpper(id[i - 1]))
                    builder.Append(' ');
                builder.Append(id[i]);
            }

            return builder.ToString();
        }
    }
}
