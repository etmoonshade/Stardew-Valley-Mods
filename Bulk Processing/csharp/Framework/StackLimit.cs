using System;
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
