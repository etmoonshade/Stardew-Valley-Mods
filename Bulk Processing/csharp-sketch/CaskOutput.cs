using System;
using System.Collections.Generic;
using StardewValley;
using StardewValley.GameData.Machines;
using Object = StardewValley.Object;

namespace BulkProcessing
{
    /// <summary>
    /// What a bulk cask hands back. One method instead of 48 rules.
    /// </summary>
    /// <remarks>
    /// Data/Machines names this through MachineItemOutput.OutputMethod as
    /// "BulkProcessing.CaskOutput, BulkProcessing: Output". The signature is fixed by the
    /// game; it was read off StardewValley.Objects.Cask.OutputCask with tools/ilpeek
    /// rather than copied from documentation:
    ///
    ///     static Item OutputCask(Object machine, Item inputItem, bool probe,
    ///                            MachineItemOutput outputData, Farmer player,
    ///                            out int? overrideMinutesUntilReady)
    ///
    /// The three things the data version could not express, all of them here:
    ///
    ///   the quality step      input quality + 1, skipping 3, which is unused
    ///   the per-step time     a rule has one MinutesUntilReady; we need one per step,
    ///                         so it comes back through overrideMinutesUntilReady
    ///   the stack             capacity items out for capacity items in, where vanilla
    ///                         returns exactly one
    /// </remarks>
    internal static class CaskOutput
    {
        /// <summary>Quality 3 does not exist in Stardew; silver 1 goes to gold 2 to iridium 4.</summary>
        private static int NextQuality(int quality) => quality switch
        {
            0 => 1,
            1 => 2,
            2 => 4,
            _ => -1,
        };

        public static Item Output(
            Object machine,
            Item inputItem,
            bool probe,
            MachineItemOutput outputData,
            Farmer player,
            out int? overrideMinutesUntilReady)
        {
            overrideMinutesUntilReady = null;

            if (inputItem == null)
                return null;

            // Iridium is the top of the ladder, so an iridium input has nowhere to go.
            // In the data version this fell out of the rules' quality conditions; here it
            // is the reason a bulk cask refuses iridium wine rather than sitting on it.
            int nextQuality = NextQuality(inputItem.Quality);
            if (nextQuality < 0)
                return null;

            Dictionary<string, string> custom = outputData?.CustomData;
            float multiplier = ReadFloat(custom, "AgingMultiplier", 1f);
            int capacity = (int)ReadFloat(custom, "Capacity", 1f);

            overrideMinutesUntilReady =
                CaskProducts.MinutesForStep(multiplier, inputItem.Quality);

            // The output is the input, one quality step up, in bulk. Taking a copy of the
            // input is what keeps a Starfruit Wine a Starfruit Wine - the flavour, the
            // preserve id and the derived price all ride along, which in the data version
            // needed DROP_IN_ID plus CopyPrice plus ObjectInternalName on every one of the
            // 48 outputs.
            Item output = inputItem.getOne();
            output.Quality = nextQuality;
            output.Stack = Math.Max(1, capacity);

            return output;
        }

        private static float ReadFloat(Dictionary<string, string> data, string key, float fallback)
        {
            if (data != null
                && data.TryGetValue(key, out string raw)
                && float.TryParse(raw, out float value))
            {
                return value;
            }
            return fallback;
        }
    }
}
