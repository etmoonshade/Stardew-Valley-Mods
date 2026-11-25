using System;
using System.Collections.Generic;
using StardewValley;

namespace BulkProcessing
{
    /// <summary>The settings, as a plain class SMAPI reads and writes as JSON.</summary>
    internal sealed class Config
    {
        public bool EnableCask { get; set; } = true;
        public float AgingSpeed { get; set; } = 1f;
        public bool PreserveQuality { get; set; } = true;

        /// <summary>
        /// Keep every load and output inside one inventory stack.
        /// </summary>
        /// <remarks>
        /// In the Content Patcher pack this has to be a question put to the player,
        /// because a content pack cannot find out how big a stack is - the limit is not
        /// in the item data, it comes from Item.maximumStackSize() in code, and CP has no
        /// token that reads it. So the pack asks, and a player who has installed a
        /// stack-size mod and not noticed the option quietly loses items.
        ///
        /// Here the default is Auto and the question only has to be asked when someone
        /// wants to override the answer. This is the concrete thing C# buys that the
        /// data version cannot have.
        /// </remarks>
        public StackLimitMode RespectStackLimit { get; set; } = StackLimitMode.Auto;

        /// <summary>
        /// Whether bulk casks are restricted the way vanilla restricts its own.
        /// </summary>
        /// <remarks>
        /// Anywhere by default, matching what the Content Patcher version does today, so
        /// nobody's outdoor casks stop working. VanillaRules is for players who want the
        /// cellar to mean something - and it is vanilla's actual test, a Cellar or any
        /// map setting CanCaskHere, so a mod that adds its own cask room is covered
        /// without this pack naming it.
        ///
        /// Only possible as a toggle because we do not use vanilla's output method; see
        /// CaskLocations for why patching our way into it would cost two Harmony patches
        /// and still give the wrong behaviour.
        /// </remarks>
        public CaskLocationRule CaskLocations { get; set; } = CaskLocationRule.Anywhere;

        /// <summary>Per-product cask toggles, keyed by item id.</summary>
        public Dictionary<string, bool> AgeProducts { get; set; } = new();

        public bool AgeProduct(string itemId) =>
            !AgeProducts.TryGetValue(itemId, out bool on) || on;

        /// <summary>
        /// The biggest stack the game will hold, asked of the game rather than assumed.
        /// </summary>
        /// <remarks>
        /// UNVERIFIED. maximumStackSize() is the method a stack-size mod patches, so
        /// reading it here should return the raised limit - but that depends on the other
        /// mod having patched it before this runs, and I have not tested it. If it turns
        /// out to be unreliable the fallback is the same explicit toggle the CP pack has,
        /// which is why StackLimitMode keeps On and Off alongside Auto.
        /// </remarks>
        public static int DetectedStackLimit()
        {
            try
            {
                Item probe = ItemRegistry.Create("(O)424", allowNull: true);
                int limit = probe?.maximumStackSize() ?? 999;
                return limit > 0 ? limit : 999;
            }
            catch
            {
                return 999;
            }
        }

        public int StackLimit() => RespectStackLimit switch
        {
            StackLimitMode.On => 999,
            StackLimitMode.Off => int.MaxValue,
            _ => DetectedStackLimit(),
        };

        /// <summary>
        /// The capacity of one tier, trimmed so neither side of the machine can exceed a
        /// stack.
        /// </summary>
        /// <remarks>
        /// The data version expresses this as seven duplicated Include entries, one pair
        /// per affected tier, because a token can swap a value but not pick a number.
        /// Here it is arithmetic, and it adapts to whatever the limit turns out to be
        /// instead of choosing between two hardcoded ladders. A player with a 9,999 stack
        /// gets the full 10 / 25 / 50 / 100 without being asked.
        /// </remarks>
        public int CapacityFor(string kind, Tier tier)
        {
            int limit = StackLimit();
            int perOperation = BiggestPerOperation(kind);
            if (perOperation <= 0)
                return tier.Capacity;

            int ceiling = limit / perOperation;
            return Math.Max(1, Math.Min(tier.Capacity, ceiling));
        }

        /// <summary>
        /// The largest number of items one operation of a machine moves, on either side.
        /// </summary>
        /// <remarks>
        /// In a full build this would be computed by walking the vanilla rules - the
        /// largest RequiredCount, MaxStack and AdditionalConsumedItems count - rather
        /// than listed. That is the same derivation tools/overflow.py does at build time
        /// today, which is itself a sign of where this logic belongs.
        /// </remarks>
        private static int BiggestPerOperation(string kind) => kind switch
        {
            "Cask" => 1,
            "WoodChipper" => 20,
            "HeavyFurnace" => 25,
            "MayonnaiseMachine" => 10,
            "BaitMaker" => 10,
            "CharcoalKiln" => 10,
            "Furnace" => 5,
            "Dehydrator" => 5,
            "Keg" => 5,
            "CheesePress" => 2,
            _ => 1,
        };
    }

    internal enum StackLimitMode
    {
        Auto,
        On,
        Off,
    }
}
