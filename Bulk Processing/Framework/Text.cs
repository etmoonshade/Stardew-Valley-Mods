using System;
using System.Collections.Generic;
using StardewModdingAPI;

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
        public string MachineName(MachineDefinition definition, Tier tier)
        {
            string tierName = this.TierName(tier);

            string translated = this.Lookup(
                definition,
                $"machine.{definition.Id}.name",
                new { tier = tierName, machine = definition.Name ?? definition.Id });

            return translated ?? $"{tierName} {definition.Name ?? definition.Id}";
        }

        /// <summary>The tooltip for a machine at one tier.</summary>
        /// <param name="trimmed">Whether the stack limit cut this tier's capacity, in which
        /// case the tooltip says so rather than quietly disagreeing with the config.</param>
        public string MachineDescription(BulkMachine machine)
        {
            MachineDefinition definition = machine.Definition;

            string text = this.Lookup(
                definition,
                $"machine.{definition.Id}.description",
                DescriptionTokens(definition, machine.Capacity, machine.Operation))
                ?? $"Processes {machine.Capacity} items at a time.";

            // Two different situations, and saying the wrong one is worse than saying
            // nothing. A trimmed tier sits a little under a round number; a reduced
            // ladder is on round numbers already, just smaller ones.
            string note = machine.OnReducedLadder
                ? this.Note("msg.stackLadder", "On its smaller ladder, because a full load on the normal one would not fit in a single stack.")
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
        public string ProductName(MachineDefinition definition, AgingProduct product)
        {
            return this.Lookup(definition, $"product.{product.Id}.name", null)
                   ?? Humanise(product.Id);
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
