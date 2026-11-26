using System;
using System.Collections.Generic;
using System.Globalization;
using StardewValley;
using StardewValley.GameData.Machines;
using Object = StardewValley.Object;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// What a bulk cask hands back. One method in place of three rules per product.
    /// </summary>
    /// <remarks>
    /// Data/Machines names this through MachineItemOutput.OutputMethod. The signature is
    /// fixed by the game; it was read off StardewValley.Objects.Cask.OutputCask with
    /// tools/ilpeek rather than copied from documentation.
    ///
    /// Three things the data version could not express, all of them here:
    ///
    ///   the quality step    input quality + 1, skipping 3, which the game does not use
    ///   the per-step time   a rule carries one MinutesUntilReady and aging needs three,
    ///                       so it comes back through overrideMinutesUntilReady
    ///   the stack           capacity items out for capacity items in, where vanilla
    ///                       returns exactly one
    ///
    /// And one it could only express awkwardly. The Content Patcher version needs
    /// FLAVORED_ITEM queries for the six products whose flavour has to survive - wine,
    /// jelly, juice, pickles, honey, aged roe - plus CopyPrice and ObjectInternalName on
    /// every output. Cloning the input needs none of that: Object.GetOneCopyFrom copies
    /// preserve and preservedParentSheetIndex along with price, name and edibility, which
    /// was confirmed by reading its IL, so a Starfruit Wine stays a Starfruit Wine without
    /// anything being said about it.
    /// </remarks>
    internal static class AgingOutput
    {
        /// <summary>The settings, handed over by ModEntry at startup.</summary>
        /// <remarks>
        /// Static because the game calls this method by name out of Data/Machines and gives
        /// it no way to reach the mod instance. One field, set once.
        /// </remarks>
        public static ModConfig Config { get; set; } = new ModConfig();

        /// <summary>Quality 3 does not exist in Stardew; silver goes to gold, gold to
        /// iridium. Confirmed against Cask.GetNextQuality.</summary>
        private static int NextQuality(int quality)
        {
            switch (quality)
            {
                case 0:
                    return 1;
                case 1:
                    return 2;
                case 2:
                    return 4;
                default:
                    return -1;
            }
        }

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

            // Vanilla's cellar restriction, as an option. Off by default, because the
            // Content Patcher version works anywhere and turning that off silently would be
            // a regression for everyone who already has casks outdoors.
            if (!CaskLocations.Allows(machine, Config.CaskLocations))
            {
                CaskLocations.Explain(probe);
                return null;
            }

            // Iridium is the top of the ladder, so an iridium input has nowhere to go. The
            // rule's quality condition already excludes it; this is the belt to that
            // braces, since another mod may edit the condition.
            int nextQuality = NextQuality(inputItem.Quality);
            if (nextQuality < 0)
                return null;

            Dictionary<string, string> custom = outputData?.CustomData;
            double daysPerStep = ReadDouble(custom, "DaysPerStep", 14d);
            int capacity = (int)ReadDouble(custom, "Capacity", 1d);
            double speed = ReadDouble(custom, "Speed", 1d);

            overrideMinutesUntilReady = MinutesForStep(daysPerStep, inputItem.Quality, speed);

            Item output = inputItem.getOne();
            output.Quality = nextQuality;
            output.Stack = Math.Max(1, capacity);

            return output;
        }

        /// <summary>
        /// How long one quality step takes, in minutes on the game clock.
        /// </summary>
        /// <remarks>
        /// The last step is twice the others. That is vanilla's shape, not a choice:
        /// Cask.GetDaysForQuality returns 56 days remaining at normal, 42 at silver and 28
        /// at gold, which is 14, 14 and then 28.
        ///
        /// The result is rounded to the ten-minute clock the game actually ticks on. An
        /// unrounded figure would leave a machine finishing at 6:03am, which the game
        /// renders as not finished until 6:10 and which makes a timing test read as a bug.
        /// </remarks>
        public static int MinutesForStep(double daysPerStep, int inputQuality, double speed)
        {
            double days = daysPerStep;
            if (inputQuality >= 2)
                days *= 2;

            if (speed > 0)
                days /= speed;

            int minutes = (int)Math.Round(days * 1440d, MidpointRounding.AwayFromZero);
            minutes = minutes / 10 * 10;

            return Math.Max(10, minutes);
        }

        private static double ReadDouble(Dictionary<string, string> data, string key, double fallback)
        {
            if (data != null
                && data.TryGetValue(key, out string raw)
                && double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                return value;
            }

            return fallback;
        }
    }
}
