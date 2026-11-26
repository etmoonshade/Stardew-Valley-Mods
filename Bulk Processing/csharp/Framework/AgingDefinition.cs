using System.Collections.Generic;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// A machine that ages things one quality step at a time, rather than converting one
    /// item into another.
    /// </summary>
    /// <remarks>
    /// The cask is the only machine in the pack whose rules are not a straight
    /// multiplication of vanilla's, which is why it gets a shape of its own. Vanilla
    /// expresses a cask product as a rule carrying an AgingMultiplier in CustomData and
    /// leaves the rest to Cask.OutputCask in code; the quality ladder lives in
    /// Cask.GetNextQuality and the timings in Cask.GetDaysForQuality.
    ///
    /// We cannot borrow that method - it returns null unless the machine is a Cask instance,
    /// and a Cask is only ever constructed by a hardcoded newobj inside
    /// Object.placementAction - so we supply our own. What we CAN borrow is the data, and
    /// InheritVanilla does exactly that.
    /// </remarks>
    internal sealed class AgingDefinition
    {
        /// <summary>
        /// Read vanilla's own cask products out of its Data/Machines entry instead of
        /// listing them here.
        /// </summary>
        /// <remarks>
        /// Vanilla's six rules carry an AgingMultiplier each - Cheese 4, Goat Cheese 4,
        /// Wine 1, Mead 2, Pale Ale 1.66, Beer 2 - and days per quality step is 14 divided
        /// by that. The Content Patcher version wrote the resulting six products out by
        /// hand, which meant a seventh in a game update would be missed. This reads them,
        /// so "everything stock handles" is a query rather than a list.
        /// </remarks>
        public bool InheritVanilla { get; set; } = true;

        /// <summary>Products this machine ages that vanilla's cask does not.</summary>
        /// <remarks>
        /// A content pack adds to this list by declaring a definition with the same Id and
        /// its own Products; the lists are concatenated. Three lines of JSON is the whole
        /// cost of a new cask product, which is the main thing a content pack is likely to
        /// want to do.
        /// </remarks>
        public List<AgingProduct> Products { get; set; }
    }

    /// <summary>One thing an aging machine accepts.</summary>
    internal sealed class AgingProduct
    {
        /// <summary>A short stable key, e.g. "Wine". The config toggle and the translation
        /// key are derived from it.</summary>
        public string Id { get; set; }

        /// <summary>The qualified item id accepted, e.g. "(O)348".</summary>
        public string Input { get; set; }

        /// <summary>A context tag accepted instead of a specific item, e.g.
        /// "tea_item". Used where a family of items should age alike.</summary>
        public string InputTag { get; set; }

        /// <summary>Days to climb ONE quality step at normal and silver. The last step, gold
        /// to iridium, takes twice as long - that is vanilla's shape, read off
        /// Cask.GetDaysForQuality, which returns 56 / 42 / 28 / 0 for the four qualities.</summary>
        public double DaysPerStep { get; set; }

        /// <summary>Whether this product is aged unless the player turns it off.</summary>
        /// <remarks>
        /// Aged Roe is the one that defaults off: it is the only product whose vanilla
        /// counterpart is already an aging product of a different machine, so turning it on
        /// is a balance decision rather than a convenience.
        /// </remarks>
        public bool EnabledByDefault { get; set; } = true;

        /// <summary>Human-readable source of the timing, kept next to the number.</summary>
        public string Notes { get; set; }
    }
}
