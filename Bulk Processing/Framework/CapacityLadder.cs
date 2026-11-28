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
    /// wrong twice. Once by over-correcting - any trimming at all scaled the whole ladder,
    /// which dropped the heavy furnace to 2 / 5 / 10 / 20 at a 1,500 stack. Once by taking
    /// a single ceiling for both sides of an operation, which let the "No limit" setting
    /// build machines that could not be loaded at all.
    /// </remarks>
    internal static class CapacityLadder
    {
        /// <summary>
        /// How much of its top tier a ladder may lose and still just be shaved, as a
        /// percentage. Below this the whole ladder is scaled instead.
        /// </summary>
        /// <remarks>
        /// The one judgement call in here. At 90 a machine that wanted 100 and can have
        /// 99 keeps 99, while one that can only have 80 or 60 is scaled to 8 / 20 / 40 /
        /// 80 or 6 / 15 / 30 / 60 rather than left with an iridium tier barely better
        /// than its gold one.
        /// </remarks>
        public const int ShaveFloor = 90;

        /// <summary>
        /// The whole ladder, scaled down in fifths until it fits the ceiling.
        /// </summary>
        /// <remarks>
        /// Two cases, and they want different answers.
        ///
        /// A machine that wanted 100 and can have 99 should just take 99. The ladder is
        /// still the ladder, and scaling it to 8 / 20 / 40 / 80 would throw away a fifth
        /// of its capacity to tidy a number nobody minds. Three machines are in exactly
        /// that position at a vanilla stack.
        ///
        /// A machine that wanted 100 and can only have 60 is a different thing. Shaving
        /// leaves 10 / 25 / 50 / 60, where iridium costs far more than gold to do twenty
        /// per cent more work - the upgrade stops being worth buying. There the whole
        /// ladder is scaled instead, which keeps 1 : 2.5 : 5 : 10 so every tier is worth
        /// what it looks worth.
        ///
        /// The line between them is ShaveFloor: shave while the top tier keeps nearly all
        /// of what it asked for, scale once it does not. Ninety per cent is a judgement,
        /// not a derivation - but it is the only judgement here, and it is one number in
        /// one place rather than a ladder per machine.
        ///
        /// Fifths is not a taste: it is the complete set. For all of 10, 25, 50 and 100 to
        /// stay whole under a factor p/q in lowest terms, q must divide both 10 and 25, so
        /// q is 1 or 5. There is nothing between 8 / 20 / 40 / 80 and the full ladder to
        /// derive, which is also why 2 / 5 / 10 / 20 was the hand-picked fallback - it is
        /// simply one fifth.
        ///
        /// A ladder that does not divide into fifths - one a content pack might declare -
        /// falls through to trimming each tier, which is the old behaviour.
        /// </remarks>
        public static int[] Ladder(int[] wanted, int ceiling, out bool reduced, out bool trimmed)
        {
            reduced = false;
            trimmed = false;
            if (wanted == null || wanted.Length == 0)
                return wanted;

            int[] shaved = wanted.Select(want => Fit(want, ceiling)).ToArray();

            // Nothing lost at all: the ladder fits.
            if (shaved.SequenceEqual(wanted))
                return wanted;

            // A nick off the top, and the ladder still climbs properly. Keep the capacity.
            bool nearlyIntact = (long)shaved[shaved.Length - 1] * 100 >= (long)wanted[wanted.Length - 1] * ShaveFloor;
            if (nearlyIntact && StrictlyIncreasing(shaved))
            {
                trimmed = true;
                return shaved;
            }

            for (int fifths = 5; fifths >= 1; fifths--)
            {
                if (wanted.Any(want => want * fifths % 5 != 0))
                    continue;

                int[] scaled = wanted.Select(want => want * fifths / 5).ToArray();

                if (scaled.Any(value => value < 1))
                    continue;

                if (scaled.Max() > ceiling)
                    continue;

                if (!StrictlyIncreasing(scaled))
                    continue;

                reduced = fifths < 5;
                return scaled;
            }

            // No whole fifth fits, which needs a stack below 500 for the heavy furnace
            // and 400 for the wood chipper. Nothing in the base game reports that, but a
            // mod could lower the limit, so this is reachable - just not supported. It
            // returns a collapsed ladder, and that is a KNOWN INCOMPATIBILITY rather than
            // something handled: see ARCHITECTURE.md. Trimming each tier is still better than
            // refusing to build the machine at all.
            trimmed = true;
            return shaved;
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
