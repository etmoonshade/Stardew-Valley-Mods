using System;
using System.Linq;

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
    /// setting build machines that could not be loaded at all. Once by offering the shave to
    /// the full ladder only, which cost the heavy furnace half its capacity to save a single
    /// ore - see <see cref="Ladder"/>.
    /// </remarks>
    internal static class CapacityLadder
    {
        /// <summary>
        /// How much of a candidate ladder's top tier may be lost to the ceiling before that
        /// ladder is given up on, as a percentage. Below this, the next one down is tried.
        /// </summary>
        /// <remarks>
        /// The one judgement call in here, and it has a reading: since a ladder's gold tier
        /// is half its iridium one, a floor of 90 is the promise that an iridium machine is
        /// always at least 1.8 times its gold tier. Lower and the top of the ladder stops
        /// being worth the money. The number is where "worth buying" was put, not something
        /// derived.
        /// </remarks>
        public const int ShaveFloor = 90;

        /// <summary>
        /// The largest ladder that fits the ceiling: scaled down in fifths where it has to
        /// be, shaved at the top where that is all it needs.
        /// </summary>
        /// <remarks>
        /// Each candidate is offered the ceiling in turn, largest first, and the first one
        /// that survives nearly intact is the answer. Two ways to survive.
        ///
        /// WHOLE: it fits as it stands, and is returned unchanged.
        ///
        /// SHAVED: only the top tier is over the ceiling, and it still keeps ShaveFloor per
        /// cent of what it asked for. A ladder that wanted 100 and can have 99 should take
        /// 99 - dropping to the next one down would throw away a fifth of the machine to
        /// tidy a number nobody minds. Three machines are in exactly that position at a
        /// vanilla stack.
        ///
        /// Anything worse is given up on, because shaving it that far leaves an iridium tier
        /// that costs much more than gold to do a little more work. The next fifth down is
        /// tried instead, which keeps 1 : 2.5 : 5 : 10 so every tier is worth what it looks
        /// worth.
        ///
        /// THE SHAVE IS OFFERED AT EVERY FIFTH, not just the full ladder, and that is the
        /// 2026-11-28 correction. The heavy furnace is the whole reason for it: at a 999
        /// stack its ceiling is 39 operations, so 4 / 10 / 20 / 40 misses a whole fit by one
        /// ore, and demanding a whole fit sent it down another entire fifth to 2 / 5 / 10 /
        /// 20 - halving the machine to save that one ore. It now comes out 4 / 10 / 20 / 39.
        /// Nothing else moves, which is worth knowing rather than assuming: the wood
        /// chipper's ceiling is 49, and 49 is 82 per cent of the 60 the next ladder up wants,
        /// so that one is refused there and 4 / 10 / 20 / 40 still fits whole.
        ///
        /// Fifths is not a taste: it is the complete set. For all of 10, 25, 50 and 100 to
        /// stay whole under a factor p/q in lowest terms, q must divide both 10 and 25, so q
        /// is 1 or 5. There is nothing between 8 / 20 / 40 / 80 and the full ladder to
        /// derive, which is also why 2 / 5 / 10 / 20 was the hand-picked fallback once - it
        /// is simply one fifth.
        ///
        /// On the standard ladder the whole thing collapses to arithmetic. Acceptance needs
        /// the ceiling to be at least 18 units of a fifth, which is already past that
        /// ladder's gold tier at 10, so only the top tier is ever shaved and a shaved ladder
        /// always climbs. The answer is the largest f in 1 to 5 with 18f at or under the
        /// ceiling, giving 2f / 5f / 10f / min(20f, ceiling).
        ///
        /// A ladder that does not divide into fifths - one a content pack might declare -
        /// has only itself to offer, and falls through to trimming every tier.
        /// </remarks>
        /// <param name="wanted">The full ladder the definition asks for.</param>
        /// <param name="ceiling">The most any one tier may be, from <see cref="CeilingFor"/>.</param>
        /// <param name="reduced">Whether a smaller ladder was taken than the one asked for.</param>
        /// <param name="trimmed">Whether the ladder taken had its top tier shaved to fit.</param>
        /// <param name="unshaved">The ladder that was taken, BEFORE shaving. This is what a
        /// per-tier "the limit cut this one" test has to compare against: on a reduced ladder
        /// every tier is below the full one without the ceiling having touched it.</param>
        public static int[] Ladder(int[] wanted, int ceiling, out bool reduced, out bool trimmed, out int[] unshaved)
        {
            reduced = false;
            trimmed = false;
            unshaved = wanted;
            if (wanted == null || wanted.Length == 0)
                return wanted;

            for (int fifths = 5; fifths >= 1; fifths--)
            {
                if (wanted.Any(want => want * fifths % 5 != 0))
                    continue;

                int[] scaled = wanted.Select(want => want * fifths / 5).ToArray();

                if (scaled.Any(value => value < 1) || !StrictlyIncreasing(scaled))
                    continue;

                int[] shaved = scaled.Select(value => Fit(value, ceiling)).ToArray();

                // Whole.
                if (shaved.SequenceEqual(scaled))
                {
                    reduced = fifths < 5;
                    unshaved = scaled;
                    return scaled;
                }

                // Shaved, if the top tier keeps nearly all of what this ladder asked for and
                // what is left still climbs.
                bool nearlyIntact = (long)shaved[shaved.Length - 1] * 100 >= (long)scaled[scaled.Length - 1] * ShaveFloor;
                if (nearlyIntact && StrictlyIncreasing(shaved))
                {
                    reduced = fifths < 5;
                    trimmed = true;
                    unshaved = scaled;
                    return shaved;
                }
            }

            // Not even one fifth survives, which needs a stack below 450 for the heavy
            // furnace and 360 for the wood chipper. Nothing in the base game reports that,
            // but a mod could lower the limit, so this is reachable - just not supported. It
            // returns a collapsed ladder, and that is a KNOWN INCOMPATIBILITY rather than
            // something handled: see ARCHITECTURE.md. Trimming each tier is still better
            // than refusing to build the machine at all.
            trimmed = true;
            return wanted.Select(want => Fit(want, ceiling)).ToArray();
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

        private static bool StrictlyIncreasing(int[] values)
        {
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] <= values[i - 1])
                    return false;
            }

            return true;
        }
    }
}
