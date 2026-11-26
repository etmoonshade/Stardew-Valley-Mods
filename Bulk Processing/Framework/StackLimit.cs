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
        private const int ShaveFloor = 90;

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
        public static int[] Ladder(int[] wanted, int largestPerOperation, int limit, out bool reduced, out bool trimmed)
        {
            reduced = false;
            trimmed = false;
            if (wanted == null || wanted.Length == 0)
                return wanted;

            int per = Math.Max(1, largestPerOperation);

            int[] shaved = wanted.Select(want => Clamp(want, per, limit)).ToArray();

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

                // long, because the Unlimited setting is int.MaxValue and the product
                // would otherwise wrap round to something that looks like it fits.
                if ((long)scaled.Max() * per > limit)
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
            // something handled: see the README. Trimming each tier is still better than
            // refusing to build the machine at all.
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
