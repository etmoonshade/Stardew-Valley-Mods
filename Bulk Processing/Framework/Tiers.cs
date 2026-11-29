using System;
using System.Collections.Generic;
using System.Linq;

namespace BulkProcessing.Framework
{
    /// <summary>One of the four metal tiers every machine comes in.</summary>
    internal sealed class Tier
    {
        /// <summary>The key used in ids, config and filenames, e.g. "Copper".</summary>
        public string Key { get; }

        /// <summary>The default capacity at this tier, before a definition overrides it and
        /// before the stack limit trims it.</summary>
        public int DefaultCapacity { get; }

        /// <summary>The bar this tier is made of, as a qualified item id.</summary>
        public string BarItemId { get; }

        /// <summary>How many bars the recipe asks for, per unit of capacity.</summary>
        public double BarsPerCapacity { get; }

        public Tier(string key, int defaultCapacity, string barItemId, double barsPerCapacity)
        {
            this.Key = key;
            this.DefaultCapacity = defaultCapacity;
            this.BarItemId = barItemId;
            this.BarsPerCapacity = barsPerCapacity;
        }
    }

    /// <summary>The tier ladder, which is the same for every machine.</summary>
    /// <remarks>
    /// Capacity here is the DEFAULT; a definition may override it per tier, and the stack
    /// limit may scale it down further. NOTHING IN THIS PACK OVERRIDES IT. The heavy furnace
    /// did once, because vanilla's is already a 5x machine, until the stack limit learned to
    /// derive that - and derived it better. The field stays for content packs.
    ///
    /// Every tier is marked by needing half its capacity in its own metal bar - 5 copper
    /// at the copper tier, 50 iridium at the iridium one. Expressing that as a ratio rather
    /// than as four numbers means an overridden ladder gets a sensible bar cost for free
    /// instead of needing its own table.
    ///
    /// The keg is the case that made this worth doing. Vanilla's keg recipe already
    /// contains a copper bar and an iron bar, and a crafting recipe cannot carry the same
    /// ingredient twice, so the Content Patcher version has to fold the tier bar into the
    /// existing count by hand for two of the four tiers and explain it in a comment. Here
    /// the ingredients are a dictionary and the fold is addition.
    /// </remarks>
    internal static class Tiers
    {
        public static readonly Tier Copper = new Tier("Copper", 10, "(O)334", 0.5);
        public static readonly Tier Iron = new Tier("Iron", 25, "(O)335", 0.5);
        public static readonly Tier Gold = new Tier("Gold", 50, "(O)336", 0.5);
        public static readonly Tier Iridium = new Tier("Iridium", 100, "(O)337", 0.5);

        /// <summary>Every tier, cheapest first.</summary>
        public static readonly IReadOnlyList<Tier> All = new[] { Copper, Iron, Gold, Iridium };

        public static bool IsKnown(string key)
        {
            return All.Any(tier => string.Equals(tier.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Read one tier out of a declared ladder, falling back if it is absent.</summary>
        public static int CapacityFrom(Dictionary<string, int> ladder, Tier tier, int fallback)
        {
            return ladder != null && ladder.TryGetValue(tier.Key, out int declared) && declared > 0
                ? declared
                : fallback;
        }

        /// <summary>The capacity a definition asks for at one tier, before the stack limit
        /// is applied.</summary>
        public static int RequestedCapacity(MachineDefinition definition, Tier tier)
        {
            if (definition.Capacity != null
                && definition.Capacity.TryGetValue(tier.Key, out int declared)
                && declared > 0)
            {
                return declared;
            }

            return tier.DefaultCapacity;
        }

        /// <summary>The item id of a machine at one tier, e.g.
        /// "Epsilon.BulkProcessing_CopperFurnace".</summary>
        /// <remarks>
        /// This spelling is load-bearing from the first public release, not before. It is
        /// what a placed machine stores in a save, so changing it after anyone has built
        /// one turns every one of them into an Error Item.
        ///
        /// It happens to match what the Content Patcher build produced, which makes the
        /// two interchangeable over one save - but that is a convenience for testing, not
        /// a constraint. That build was never released, so nothing outside this machine
        /// has these ids in a save yet.
        /// </remarks>
        public static string ItemId(string modId, MachineDefinition definition, Tier tier)
        {
            return $"{modId}_{tier.Key}{definition.Id}";
        }
    }
}
