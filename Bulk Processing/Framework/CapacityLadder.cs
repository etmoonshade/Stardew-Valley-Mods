using System;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// The capacity arithmetic: how big a ladder fits inside a ceiling.
    /// </summary>
    /// <remarks>
    /// Deliberately knows nothing about the game or the config - no using StardewValley in
    /// this file. That is what lets the build-time validator compile it and assert the
    /// ladders directly, which it cannot do for <see cref="StackLimit"/> (that one has to
    /// ask the running game how big a stack is).
    ///
    /// Worth having under test: this is the trickiest arithmetic in the mod and it has been
    /// wrong three times. Once by over-correcting - any trimming at all scaled the whole
    /// ladder, which dropped the heavy furnace to 2 / 5 / 10 / 20 at a 1,500 stack. Once by
    /// taking a single ceiling for both sides of an operation, which let the "No limit"
    /// setting build machines that could not be loaded at all. Once by offering a shave to
    /// the full ladder only, which cost the heavy furnace half its capacity to save a
    /// single ore.
    ///
    /// All three were bugs in a scheme that scaled in fifths and shaved the top tier to
    /// fit. That scheme is gone - see <see cref="Ladder"/> - so those particular mistakes
    /// are no longer expressible, which is most of the reason for replacing it. The tests
    /// changed shape with it: there are no bands to pin any more, because there are no
    /// plateaus, so the validator asserts the properties the answer has to have and pins
    /// the handful of figures that are already in people's saves.
    /// </remarks>
    internal static class CapacityLadder
    {
        /// <summary>
        /// The smallest the bottom tier may be scaled to. Each tier above it is floored one
        /// higher, giving 2 / 3 / 4 / 5 for the four tiers.
        /// </summary>
        /// <remarks>
        /// The one judgement call left in here, and it has a reading: the point of a tier is
        /// that it does more than the tier below, so every tier has to clear the one under
        /// it by at least one item. A bottom tier scaled to 1 would be a bulk machine that
        /// holds exactly what the vanilla machine holds, while costing a bar, a recipe, a
        /// shop slot and a line in the config.
        /// </remarks>
        public const int SmallestBottomTier = 2;

        /// <summary>
        /// The largest ladder that fits the ceiling: the whole thing where it fits, and
        /// otherwise every tier scaled by one factor and floored so each tier still climbs.
        /// </summary>
        /// <remarks>
        /// ONE FACTOR FOR EVERY TIER - the ceiling over the top tier - with each result
        /// rounded away from zero, the same way ContentInjector.Round rounds a recipe. A
        /// machine whose ceiling is 49 comes out 5 / 12 / 25 / 49 rather than being pushed
        /// down to a smaller ladder that happens to fit whole.
        ///
        /// This replaced a scheme that scaled only in fifths and then shaved the top tier,
        /// on 2026-11-28. Fifths were a consequence of the default ladder rather than a
        /// decision: 10 / 25 / 50 / 100 stays whole only under a factor of p/5, so the
        /// mechanism existed to keep the numbers round. Three things it cost, each worth
        /// more than round numbers:
        ///
        ///   THE WOOD CHIPPER lost nine operations. Its ceiling is 49, two fifths fits
        ///   whole at 40, and the nine in between went nowhere. Recovering them by lowering
        ///   the shave floor would have taken its gold-to-iridium step from 2.00 to 1.23 and
        ///   dragged the heavy furnace to 1.30 on the way, so that capacity was unreachable
        ///   at any setting of the knob rather than merely unclaimed.
        ///
        ///   A MACHINE WANTING MORE THAN 55 ITEMS an operation had no ladder at all. The
        ///   smallest fifth is 2 / 5 / 10 / 20 and it needs a ceiling of 18 to survive, so
        ///   anything past that collapsed to four identical numbers. The example pack's
        ///   slime egg-press, at 100 slime an operation, sat exactly there and came out
        ///   9 / 9 / 9 / 9. It is now 2 / 3 / 5 / 9. One factor keeps four distinct tiers
        ///   down to a ceiling of 5, which is 199 items an operation.
        ///
        ///   IT TOOK A SECTION TO EXPLAIN. "Capacity scales to fit your stack size" is the
        ///   whole rule now. The old one needed fifths, a shave and a worked example before
        ///   a player could predict a single number, and the README carried all of it.
        ///
        /// WHAT THE CALLER ASKS AFTERWARDS, rather than being told through out-params: a
        /// tier was cut if it came back under what was wanted, and the machine as a whole is
        /// on a smaller scale if even its bottom tier came down. Both are a comparison
        /// against <paramref name="wanted"/>, which is why there is nothing to return but
        /// the ladder. The old scheme needed three out-params because it produced an
        /// intermediate ladder - a fifth, then that fifth shaved - and neither end of it
        /// answered "was this tier cut" on its own.
        ///
        /// THE CEILING WINS OVER THE FLOOR, because the ceiling is the game refusing to load
        /// the machine and the floor is only taste. Below a ceiling of 5 the two conflict and
        /// tiers start tying: a KNOWN INCOMPATIBILITY rather than something handled - see
        /// ARCHITECTURE.md - just as it was before, except that reaching it now takes a
        /// machine wanting 200 items an operation. Tying is still better than refusing to
        /// build the machine at all, because a machine this mod stops injecting is an Error
        /// Item in somebody's save.
        /// </remarks>
        /// <param name="wanted">The full ladder the definition asks for, cheapest tier
        /// first.</param>
        /// <param name="ceiling">The most any one tier may be, from <see cref="CeilingFor"/>.</param>
        public static int[] Ladder(int[] wanted, int ceiling)
        {
            if (wanted == null || wanted.Length == 0)
                return wanted;

            // The top tier is the reference the factor is taken against, so a definition
            // that declares a ladder running the other way gets no sensible answer here.
            // Nothing can: "scaled to fit" has no meaning without knowing which end is big.
            int top = wanted[wanted.Length - 1];
            double scale = top > 0 && ceiling < top
                ? (double)ceiling / top
                : 1d;

            var scaled = new int[wanted.Length];

            for (int i = 0; i < wanted.Length; i++)
            {
                // Never above what was asked for: this only ever scales down. A content
                // pack declaring a deliberately tiny ladder keeps it, so the floor is held
                // to the declared value as well as to the ceiling.
                int floor = Math.Min(SmallestBottomTier + i, wanted[i]);

                scaled[i] = Fit(Math.Max(Round(wanted[i] * scale), floor), ceiling);
            }

            return scaled;
        }

        /// <summary>
        /// The biggest capacity one constraint allows: floor(limit / per).
        /// </summary>
        /// <remarks>
        /// Arithmetic, where the data version needs two literal ladders and a config option
        /// to choose between them. A player running a 9,999 stack gets the full ladder
        /// without being asked, and a machine someone else adds is covered without them
        /// knowing this rule exists.
        ///
        /// int.MaxValue means "no ceiling" and is returned rather than computed, so no
        /// caller has to do the division in long to stop it wrapping.
        /// </remarks>
        public static int Ceiling(int limit, int perOperation)
        {
            if (limit == int.MaxValue || perOperation <= 0)
                return int.MaxValue;

            return Math.Max(1, limit / perOperation);
        }

        /// <summary>
        /// The ceiling for a machine, given both sides of one of its operations.
        /// </summary>
        /// <remarks>
        /// Whichever side binds first. Lives here rather than at the call site so the rule
        /// "take the smaller of the two" is in the file the validator compiles - the
        /// 2026-11-26 bug was one ceiling standing in for both, and a test of the ladder
        /// alone would not have caught it.
        /// </remarks>
        public static int CeilingFor(int loadLimit, int loadPerOperation, int outputLimit, int outputPerOperation)
        {
            return Math.Min(
                Ceiling(loadLimit, loadPerOperation),
                Ceiling(outputLimit, outputPerOperation));
        }

        /// <summary>One capacity, held to a ceiling, never below 1.</summary>
        public static int Fit(int requested, int ceiling)
        {
            return Math.Max(1, Math.Min(requested, ceiling));
        }

        /// <summary>
        /// Round half away from zero, matching ContentInjector.Round.
        /// </summary>
        /// <remarks>
        /// The same rounding as the recipes and prices built from these capacities, and as
        /// Content Patcher's own Round token, so a capacity and the cost of the machine that
        /// has it are never rounded two different ways.
        /// </remarks>
        private static int Round(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
