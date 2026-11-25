using System.Collections.Generic;
using StardewValley.GameData;
using StardewValley.GameData.Machines;

namespace BulkProcessing
{
    /// <summary>One tier of bulk machine.</summary>
    internal sealed record Tier(string Key, int Capacity);

    /// <summary>
    /// Builds the four bulk cask entries for Data/Machines.
    /// </summary>
    /// <remarks>
    /// This replaces includes/cask.json, which is 982 lines and holds 48 rules - sixteen
    /// products times three quality steps, each written out with its own trigger,
    /// condition, time and output. Here it is one rule per product, because the quality
    /// ladder moved into CaskOutput where it is a loop instead of a transcription.
    ///
    /// Two things are deliberately NOT done the way vanilla does them:
    ///
    /// 1. The rules do not reuse vanilla's own output method. Checked against the 1.6.15
    ///    assembly with tools/ilpeek: Cask.OutputCask opens with "isinst Cask" and
    ///    returns null when that fails, so it only works on an actual Cask instance. Its
    ///    next act is IsValidCaskLocation, which is true only in a Cellar or a map with
    ///    the CanCaskHere property. Borrowing vanilla's behaviour would therefore mean
    ///    bulk casks that work in the cellar and nowhere else - a regression from what
    ///    the pack does today, not an improvement.
    ///
    /// 2. Real OutputRules are declared rather than inherited at runtime. Automate 1.6+
    ///    drives everything through Data/Machines and refuses a machine that lacks the
    ///    machine_input context tag, which is derived from OutputRules. That is the
    ///    suspected cause of the Automate complaints on (CP) Upgraded Casks, which
    ///    inherits its rules late through Extra Machine Configs. Building the rules
    ///    ourselves, in our own entry, before anything else reads the asset, gets the
    ///    inheritance without the ordering risk.
    /// </remarks>
    internal static class CaskMachines
    {
        public const string ModId = "Epsilon.BulkProcessing";

        /// <summary>Where the game finds our output method, as Data/Machines spells it.</summary>
        private const string OutputMethodRef =
            "BulkProcessing.CaskOutput, BulkProcessing: Output";

        public static readonly Tier[] Tiers =
        {
            new("Copper", 10),
            new("Iron", 25),
            new("Gold", 50),
            new("Iridium", 100),
        };

        /// <summary>Add our four casks to Data/Machines, reading vanilla's for its product list.</summary>
        public static void Apply(IDictionary<string, MachineData> machines, Config config)
        {
            if (!machines.TryGetValue(CaskProducts.VanillaCaskId, out MachineData vanilla))
                return;

            Dictionary<string, float> products = CaskProducts.All(vanilla);

            foreach (Tier tier in Tiers)
            {
                if (!config.EnableCask)
                    continue;

                machines[$"(BC){ModId}_{tier.Key}Cask"] = Build(vanilla, tier, products, config);
            }
        }

        private static MachineData Build(
            MachineData vanilla, Tier tier, Dictionary<string, float> products, Config config)
        {
            int capacity = config.CapacityFor("Cask", tier);

            var data = new MachineData
            {
                // Spelled out rather than inherited, so the context tag Automate needs
                // cannot depend on what else has edited the asset.
                HasInput = true,
                HasOutput = true,

                // Carried over from vanilla so a bulk cask still looks and sounds right.
                LoadEffects = vanilla.LoadEffects,
                WobbleWhileWorking = vanilla.WobbleWhileWorking,
                WorkingEffectChance = vanilla.WorkingEffectChance,
                AllowFairyDust = vanilla.AllowFairyDust,

                ReadyTimeModifierMode = QuantityModifier.QuantityModifierMode.Stack,
                ReadyTimeModifiers = SpeedModifier(config.AgingSpeed),

                OutputRules = new List<MachineOutputRule>(),
            };

            foreach ((string itemId, float multiplier) in products)
            {
                if (!config.AgeProduct(itemId))
                    continue;

                data.OutputRules.Add(new MachineOutputRule
                {
                    Id = $"{ModId}_{itemId}",

                    // One rule, not three. The quality gate that forced a rule per step
                    // in the data version is a comparison inside CaskOutput now.
                    Triggers = new List<MachineOutputTriggerRule>
                    {
                        new()
                        {
                            Id = "Default",
                            Trigger = MachineOutputTrigger.ItemPlacedInMachine,
                            RequiredItemId = itemId,
                            RequiredCount = capacity,
                            Condition = "ITEM_QUALITY Input 0 2",
                        },
                    },

                    OutputItem = new List<MachineItemOutput>
                    {
                        new()
                        {
                            Id = "Default",
                            OutputMethod = OutputMethodRef,
                            CustomData = new Dictionary<string, string>
                            {
                                ["AgingMultiplier"] = multiplier.ToString("R"),
                                ["Capacity"] = capacity.ToString(),
                            },
                        },
                    },

                    // MinutesUntilReady is per rule and we need it per quality step, which
                    // is exactly what forced 48 rules in the data version. The output
                    // method returns the real figure through overrideMinutesUntilReady.
                    MinutesUntilReady = 1,
                });
            }

            return data;
        }

        private static List<QuantityModifier> SpeedModifier(float speed)
        {
            if (speed == 1f)
                return null;

            return new List<QuantityModifier>
            {
                new()
                {
                    Id = $"{ModId}_AgingSpeed",
                    Modification = QuantityModifier.ModificationType.Multiply,
                    Amount = 1f / speed,
                },
            };
        }
    }
}
