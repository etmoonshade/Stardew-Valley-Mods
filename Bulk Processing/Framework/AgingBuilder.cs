using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley.GameData.Machines;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Builds a cask-like machine from a list of products rather than from vanilla's rules.
    /// </summary>
    /// <remarks>
    /// The cask is the one machine in the pack whose rules are not a multiplication of
    /// vanilla's, so it is the one that needs its own builder. The shape of the problem:
    /// aging is three quality steps, each taking a different length of time, and a rule
    /// carries exactly one MinutesUntilReady. A content pack has no way out of that, so the
    /// Content Patcher version writes three rules per product - 48 rules across 982 lines
    /// for sixteen products.
    ///
    /// An output method returns the time through overrideMinutesUntilReady, so here one
    /// product is one rule and the ladder is a calculation. Twenty-six rules, and the gate
    /// that used to be three quality conditions is now one range.
    ///
    /// The six products vanilla already handles are not listed anywhere in this mod: they
    /// are read out of vanilla's own cask entry by <see cref="ReadVanillaProducts"/>, so a
    /// seventh arriving in a game update appears on its own.
    /// </remarks>
    internal static class AgingBuilder
    {
        /// <summary>The output method named in the machine data, as the game resolves it.</summary>
        /// <remarks>
        /// Format is "Namespace.Type, AssemblyName: MethodName". The assembly name is the
        /// one in the csproj, not the mod id, and getting it wrong fails at runtime rather
        /// than at compile time - so it is built from the type itself where possible.
        /// </remarks>
        public const string OutputMethodRef = "BulkProcessing.Framework.AgingOutput, BulkProcessing: Output";

        /*********
        ** Public methods
        *********/
        /// <summary>Build an aging machine at one tier.</summary>
        /// <param name="vanilla">Vanilla's cask entry, used for its presentation fields and
        /// as the source of the inherited products.</param>
        /// <param name="definition">The machine definition.</param>
        /// <param name="modId">This mod's unique id.</param>
        /// <param name="capacity">Items per operation.</param>
        /// <param name="speed">A player-facing multiplier; 2 means twice as fast.</param>
        /// <param name="isEnabled">Whether the player has this product switched on.</param>
        /// <param name="invalidCountMessage">Shown when too few items are offered.</param>
        public static MachineData Build(
            MachineData vanilla,
            MachineDefinition definition,
            string modId,
            int capacity,
            float speed,
            Func<AgingProduct, bool> isEnabled,
            string invalidCountMessage)
        {
            // Vanilla's entry is cloned for its presentation - the bubbling, the sounds,
            // the light - and then emptied of rules, because none of them apply: every one
            // of them calls Cask.OutputCask, which returns null for anything that is not a
            // Cask instance.
            // HasInput and HasOutput are left as vanilla has them, which is false. They
            // only force the machine_input / machine_output context tags, and the game
            // sets those from OutputRules anyway - see MachineBuilder.Build.
            MachineData machine = MachineBuilder.Clone(vanilla);
            machine.OutputRules = new List<MachineOutputRule>();
            machine.AdditionalConsumedItems = null;

            foreach (AgingProduct product in GetProducts(vanilla, definition))
            {
                if (!isEnabled(product))
                    continue;

                machine.OutputRules.Add(BuildRule(product, modId, capacity, speed, invalidCountMessage));
            }

            return machine;
        }

        /// <summary>Every product this machine ages, inherited ones first.</summary>
        public static IEnumerable<AgingProduct> GetProducts(MachineData vanilla, MachineDefinition definition)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var products = new List<AgingProduct>();

            if (definition.Aging?.InheritVanilla != false)
            {
                foreach (AgingProduct product in ReadVanillaProducts(vanilla))
                {
                    if (seen.Add(product.Id))
                        products.Add(product);
                }
            }

            if (definition.Aging?.Products != null)
            {
                foreach (AgingProduct product in definition.Aging.Products)
                {
                    if (product?.Id == null)
                        continue;

                    // A declared product of the same name wins, so a pack can retune one of
                    // vanilla's without having to turn inheritance off wholesale.
                    int at = products.FindIndex(p => string.Equals(p.Id, product.Id, StringComparison.OrdinalIgnoreCase));
                    if (at >= 0)
                        products[at] = product;
                    else
                    {
                        products.Add(product);
                        seen.Add(product.Id);
                    }
                }
            }

            return products;
        }

        /// <summary>
        /// Vanilla's own cask products, read out of its machine data.
        /// </summary>
        /// <remarks>
        /// Each of vanilla's six rules carries an AgingMultiplier in CustomData, and days
        /// per quality step is 14 divided by it: Cheese 4, Goat Cheese 4, Wine 1, Mead 2,
        /// Pale Ale 1.66, Beer 2. Multiplied out those are exactly the times the Content
        /// Patcher version spells out by hand - cheese 3.5 days, pale ale 8.4337 - so this
        /// is the same list, read rather than kept.
        ///
        /// The product id is taken from the required item id, which is what the config key
        /// and the translation key hang off. That makes the keys stable against a rule
        /// being renamed, and unstable against an item id changing - the safer way round,
        /// since an item id changing would break saved machines anyway.
        /// </remarks>
        public static IEnumerable<AgingProduct> ReadVanillaProducts(MachineData vanilla)
        {
            if (vanilla?.OutputRules == null)
                yield break;

            foreach (MachineOutputRule rule in vanilla.OutputRules)
            {
                if (rule.Triggers == null || rule.OutputItem == null)
                    continue;

                foreach (MachineItemOutput output in rule.OutputItem)
                {
                    if (output.CustomData == null
                        || !output.CustomData.TryGetValue("AgingMultiplier", out string raw)
                        || !float.TryParse(raw, out float multiplier)
                        || multiplier <= 0)
                    {
                        continue;
                    }

                    MachineOutputTriggerRule trigger = rule.Triggers.FirstOrDefault(t => t.RequiredItemId != null)
                                                       ?? rule.Triggers.FirstOrDefault();
                    if (trigger == null)
                        continue;

                    yield return new AgingProduct
                    {
                        Id = IdFor(rule, trigger),
                        Input = trigger.RequiredItemId,
                        InputTag = trigger.RequiredTags != null && trigger.RequiredTags.Count > 0
                            ? trigger.RequiredTags[0]
                            : null,
                        DaysPerStep = BaseDaysPerStep / multiplier,
                        EnabledByDefault = true,
                        Notes = "Inherited from vanilla, AgingMultiplier " + raw + "."
                    };

                    break;
                }
            }
        }

        /*********
        ** Private methods
        *********/
        /// <summary>Days to climb one quality step at an aging multiplier of 1.</summary>
        /// <remarks>
        /// Confirmed from Cask.GetDaysForQuality, which returns 56 at normal, 42 at silver,
        /// 28 at gold and 0 at iridium - so 14, 14 and then 28 for the last step.
        /// </remarks>
        private const double BaseDaysPerStep = 14d;

        private static string IdFor(MachineOutputRule rule, MachineOutputTriggerRule trigger)
        {
            if (!string.IsNullOrWhiteSpace(rule.Id))
                return rule.Id.Replace("Default_", string.Empty);

            return trigger.RequiredItemId?.Replace("(O)", "Item") ?? "Unknown";
        }

        private static MachineOutputRule BuildRule(
            AgingProduct product,
            string modId,
            int capacity,
            float speed,
            string invalidCountMessage)
        {
            var trigger = new MachineOutputTriggerRule
            {
                Id = "Default",
                Trigger = MachineOutputTrigger.ItemPlacedInMachine,
                RequiredCount = capacity,

                // One rule covers all three steps, because the time comes back from the
                // output method rather than from the rule. Iridium is excluded here rather
                // than refused later, so a bulk cask will not accept what it cannot improve.
                Condition = "ITEM_QUALITY Input 0 2"
            };

            if (!string.IsNullOrWhiteSpace(product.Input))
                trigger.RequiredItemId = product.Input;
            if (!string.IsNullOrWhiteSpace(product.InputTag))
                trigger.RequiredTags = new List<string> { product.InputTag };

            var output = new MachineItemOutput
            {
                Id = "Default",

                // The output method supplies the item, so this is only the fallback the
                // game needs a value in. Our method never returns null for a valid input.
                ItemId = "DROP_IN_ID",
                OutputMethod = OutputMethodRef,
                CustomData = new Dictionary<string, string>
                {
                    ["DaysPerStep"] = product.DaysPerStep.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                    ["Capacity"] = capacity.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["Speed"] = speed.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                }
            };

            return new MachineOutputRule
            {
                Id = modId + "_Age_" + product.Id,
                Triggers = new List<MachineOutputTriggerRule> { trigger },
                OutputItem = new List<MachineItemOutput> { output },
                InvalidCountMessage = invalidCountMessage,

                // A placeholder the output method always replaces. It has to be positive or
                // the game treats the rule as instant.
                MinutesUntilReady = 1
            };
        }
    }
}
