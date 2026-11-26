using System;
using System.Linq;
using StardewValley;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// How big a stack the game will actually hold, and the capacity that fits in one.
    /// </summary>
    /// <remarks>
    /// Settled in game on 2026-11-25: the game CLAMPS an output slot to the stack limit and
    /// the surplus is lost, by hand and through Automate alike. A 1,000-item output on a
    /// vanilla 999 stack is one item gone, every batch, silently.
    ///
    /// The Content Patcher version answers this with a question to the player and two
    /// hardcoded capacity ladders, selected by seven duplicated Include entries. It has to:
    /// the limit comes from Item.maximumStackSize() in code, not from item data, and CP has
    /// no token that can read a method.
    /// </remarks>
    internal static class StackLimit
    {
        /// <summary>The vanilla limit, used as the fallback and by the Vanilla setting.</summary>
        public const int VanillaSize = 999;

        /// <summary>
        /// Ask the game how big a stack is.
        /// </summary>
        /// <remarks>
        /// UNVERIFIED. maximumStackSize() is the method a stack-size mod patches, so reading
        /// it here should return the raised limit - but that depends on the other mod having
        /// patched it before this runs, and it has not been tested. This is the single
        /// clearest thing the C# version buys, and also the first thing to test.
        ///
        /// If it turns out unreliable the fallback is the explicit toggle the Content
        /// Patcher version already has, which is why StackLimitMode keeps On and Off
        /// alongside Auto.
        /// </remarks>
        public static int Detect()
        {
            try
            {
                // Cheese: an ordinary stackable object, chosen because it exists in every
                // install and has no special stacking behaviour of its own.
                Item probe = ItemRegistry.Create("(O)424", allowNull: true);
                int limit = probe?.maximumStackSize() ?? VanillaSize;
                return limit > 0 ? limit : VanillaSize;
            }
            catch
            {
                return VanillaSize;
            }
        }

        /// <summary>The limit in force, given the player's setting.</summary>
        public static int Current(ModConfig config)
        {
            switch (config.BatchLimit)
            {
                case StackLimitMode.Vanilla:
                    return VanillaSize;
                case StackLimitMode.Unlimited:
                    return int.MaxValue;
                default:
                    return Detect();
            }
        }

        /// <summary>
        /// The whole ladder, scaled down in fifths until it fits the stack limit.
        /// </summary>
        /// <remarks>
        /// Two cases, and they want different answers.
        ///
        /// A machine that wanted 100 and can have 99 should just take 99 - the ladder is
        /// still the ladder, and scaling it to 8 / 20 / 40 / 80 would throw away a fifth
        /// of its capacity to tidy a number nobody minds. Three machines are in exactly
        /// that position at a vanilla stack.
        ///
        /// A machine whose shaved ladder COLLAPSES is different. The heavy furnace at a
        /// 999 stack can have 39 per tier, so gold and iridium both land on 39: two tiers
        /// that cost different money and do identical work. There the whole ladder is
        /// scaled instead, which keeps 1 : 2.5 : 5 : 10 so a tier is worth what it looks
        /// worth.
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
        public static int[] Ladder(int[] wanted, int largestPerOperation, int limit, out bool reduced, out bool trimmed)
        {
            reduced = false;
            trimmed = false;
            if (wanted == null || wanted.Length == 0)
                return wanted;

            int per = Math.Max(1, largestPerOperation);

            // Shaving the top tier is the cheap answer and usually the right one: a
            // machine that wanted 100 and got 99 is still the ladder everyone expects.
            // Scaling is reserved for the case where shaving does real damage.
            int[] shaved = wanted.Select(want => Clamp(want, per, limit)).ToArray();
            if (StrictlyIncreasing(shaved))
            {
                trimmed = !shaved.SequenceEqual(wanted);
                return shaved;
            }

            for (int fifths = 5; fifths >= 1; fifths--)
            {
                if (wanted.Any(want => want * fifths % 5 != 0))
                    continue;

                int[] scaled = wanted.Select(want => want * fifths / 5).ToArray();

                if (scaled.Any(value => value < 1))
                    continue;

                // long, because the Unlimited setting is int.MaxValue and the product
                // would otherwise wrap round to something that looks like it fits.
                if ((long)scaled.Max() * per > limit)
                    continue;

                if (!StrictlyIncreasing(scaled))
                    continue;

                reduced = fifths < 5;
                return scaled;
            }

            // No whole fifth fits. Trim each tier instead and accept whatever shape that
            // leaves - it is better than refusing to build the machine.
            return wanted.Select(want => Clamp(want, per, limit)).ToArray();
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

        /// <summary>
        /// The capacity a tier can carry without any stack overflowing.
        /// </summary>
        /// <remarks>
        /// Arithmetic, where the data version needs two literal ladders and a config option
        /// to choose between them. A player running a 9,999 stack gets the full ladder
        /// without being asked, and a machine someone else adds is covered without them
        /// knowing this rule exists.
        /// </remarks>
        public static int Clamp(int requested, int largestPerOperation, int limit)
        {
            if (limit == int.MaxValue || largestPerOperation <= 0)
                return Math.Max(1, requested);

            int ceiling = limit / largestPerOperation;
            return Math.Max(1, Math.Min(requested, ceiling));
        }
    }
}
