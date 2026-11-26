using StardewValley;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// How big a stack the game will actually hold, and which of the two ceilings on a
    /// batch the player is allowed to lift.
    /// </summary>
    /// <remarks>
    /// There are TWO constraints here, and only one of them is a trade-off.
    ///
    /// The OUTPUT side loses items. Settled in game on 2026-11-25: the game clamps an
    /// output slot to the stack limit and the surplus is gone, by hand and through Automate
    /// alike. A 1,000-item output on a vanilla 999 stack is one item lost, every batch,
    /// silently. A player may reasonably choose to accept that, which is what the
    /// "No limit" setting is for.
    ///
    /// The LOADING side cannot be chosen. The game takes the whole input count from the
    /// ONE stack being put in, so a batch asking for more than a stack holds can never be
    /// started at all - the machine just refuses the item. From StardewValley.dll 1.6.15,
    /// MachineDataUtility.CanApplyOutput:
    ///
    ///     callvirt MachineOutputTriggerRule::get_RequiredCount
    ///     callvirt Item::get_Stack
    ///     ble.s    <accept>        // RequiredCount greater than Stack falls through to
    ///                              // the "invalid count" path
    ///
    /// Reported in game on 2026-11-26: an iridium heavy furnace built under "No limit"
    /// wants 2,500 ore in one go and cannot be fed, by hand or by Automate, however much
    /// ore is in the chest. Automate makes it obvious because it offers one stack at a
    /// time, but the ceiling is the game's and applies to hand-feeding just the same.
    ///
    /// So the loading side is capped at the real stack size in EVERY mode, and the setting
    /// governs the output side only. The Content Patcher version had this right by accident:
    /// it hardcoded the heavy furnace's smaller ladder unconditionally. Deriving the ladder
    /// is what made it conditional, and wrong.
    ///
    /// Fuel (AdditionalConsumedItems) is counted across the whole inventory rather than one
    /// stack - MachineDataUtility.HasAdditionalRequirements calls IInventory.CountId - so by
    /// hand it is not subject to this at all. It is counted on the loading side anyway,
    /// because Automate's own feeding is per-stack and because the biggest fuel count in the
    /// base game is 3 per operation, so including it changes no number today.
    ///
    /// The arithmetic that turns these limits into a capacity ladder is in
    /// <see cref="CapacityLadder"/>, which has no game dependency so the validator can test
    /// it.
    /// </remarks>
    internal static class StackLimit
    {
        /// <summary>The vanilla limit, used as the fallback and by the Vanilla setting.</summary>
        public const int VanillaSize = 999;

        /// <summary>
        /// Ask the game how big a stack is.
        /// </summary>
        /// <remarks>
        /// Confirmed in game on 2026-11-25: with a stack-size mod installed this returns
        /// the raised figure, and the capacities built from it were right.
        ///
        /// It is still a race. The other mod raises the limit with a Harmony patch during
        /// its own startup and the game can load Data/Machines first, so this is asked
        /// again at GameLaunched and SaveLoaded - see MachineRegistry.StackLimitHasChanged.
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

        /// <summary>
        /// The limit on a machine's OUTPUT, given the player's setting. Surplus above this
        /// is lost, so this is the one the player is allowed to lift.
        /// </summary>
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
        /// The limit on what a machine can be LOADED with, which is never lifted.
        /// </summary>
        /// <remarks>
        /// The real stack size, because the input has to arrive in a single stack - except
        /// under "Clamp to 999", where the player is telling us not to trust the detected
        /// figure, and the loading side has to be as cautious as the output side.
        /// </remarks>
        public static int LoadLimit(ModConfig config)
        {
            return config.BatchLimit == StackLimitMode.Vanilla
                ? VanillaSize
                : Detect();
        }
    }
}
