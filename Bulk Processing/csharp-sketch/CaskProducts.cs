using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley.GameData.Machines;

namespace BulkProcessing
{
    /// <summary>What the bulk casks will age, and how fast.</summary>
    /// <remarks>
    /// The point of this file: vanilla's own cask entry already carries the whole stock
    /// product list and the rate of each one, as an "AgingMultiplier" in the CustomData
    /// of each rule. Reading it means "everything stock handles" is not a list we keep -
    /// it is a query. If a game update adds a seventh product, we get it.
    ///
    /// Confirmed against 1.6.15: the six rules carry Cheese 4, GoatCheese 4, Wine 1,
    /// Mead 2, PaleAle 1.66, Beer 2. Those multiplied out are exactly the times this
    /// pack's 982-line cask include spells out by hand - 14 days per quality step
    /// divided by the multiplier, so cheese is 3.5 and pale ale is 8.4337.
    /// </remarks>
    internal static class CaskProducts
    {
        /// <summary>Days per quality step at an AgingMultiplier of 1, which is wine.</summary>
        public const float BaseDaysPerStep = 14f;

        /// <summary>The item id of vanilla's cask, whose rules we read.</summary>
        public const string VanillaCaskId = "(BC)163";

        /// <summary>
        /// Products this pack adds, which vanilla's cask will not take. The multiplier
        /// means the same thing as vanilla's: days per quality step is 14 / multiplier.
        /// </summary>
        /// <remarks>
        /// This is the ONLY hand-maintained list in the cask, and it is ten lines.
        /// </remarks>
        public static readonly IReadOnlyDictionary<string, float> Extras =
            new Dictionary<string, float>
            {
                ["(O)447"] = 2f,     // Aged Roe        7 days per step
                ["(O)445"] = 2f,     // Caviar          7
                ["(O)395"] = 4f,     // Coffee          3.5
                ["(O)903"] = 4f,     // Ginger Ale      3.5
                ["(O)614"] = 4f,     // Green Tea       3.5
                ["(O)340"] = 4f,     // Honey           3.5
                ["(O)344"] = 1.75f,  // Jelly           8
                ["(O)350"] = 1.75f,  // Juice           8
                ["(O)342"] = 1.75f,  // Pickles         8
                ["(O)419"] = 2.8f,   // Vinegar         5
            };

        /// <summary>
        /// Every product a bulk cask accepts: vanilla's, read out of its own machine
        /// entry, plus ours. Vanilla wins a tie, so we can never silently re-time a
        /// stock product.
        /// </summary>
        public static Dictionary<string, float> All(MachineData vanillaCask)
        {
            var products = new Dictionary<string, float>();

            foreach ((string itemId, float multiplier) in ReadVanilla(vanillaCask))
                products[itemId] = multiplier;

            foreach ((string itemId, float multiplier) in Extras)
            {
                if (!products.ContainsKey(itemId))
                    products[itemId] = multiplier;
            }

            return products;
        }

        /// <summary>Pull the stock products and their rates out of vanilla's rules.</summary>
        private static IEnumerable<(string ItemId, float Multiplier)> ReadVanilla(MachineData cask)
        {
            foreach (MachineOutputRule rule in cask?.OutputRules ?? new List<MachineOutputRule>())
            {
                string itemId = rule.Triggers?.FirstOrDefault()?.RequiredItemId;
                if (string.IsNullOrWhiteSpace(itemId))
                    continue;

                MachineItemOutput output = rule.OutputItem?.FirstOrDefault();
                float multiplier = 1f;
                if (output?.CustomData != null
                    && output.CustomData.TryGetValue("AgingMultiplier", out string raw)
                    && float.TryParse(raw, out float parsed)
                    && parsed > 0f)
                {
                    multiplier = parsed;
                }

                yield return (itemId, multiplier);
            }
        }

        /// <summary>
        /// Minutes for one quality step. The last step - gold to iridium - takes twice as
        /// long, which is vanilla's rule and the reason the pack's times read 14/14/28
        /// rather than 14/14/14.
        /// </summary>
        public static int MinutesForStep(float multiplier, int inputQuality)
        {
            float days = BaseDaysPerStep / multiplier;
            if (inputQuality >= 2)
                days *= 2f;

            // The clock moves in ten-minute steps, so anything finer is a lie. Pale ale's
            // 8.4337 days becomes 12,140 minutes rather than 12,144.6.
            int minutes = (int)Math.Round(days * 1440f / 10f) * 10;
            return Math.Max(10, minutes);
        }
    }
}
