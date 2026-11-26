using StardewValley;
using StardewValley.Locations;
using Object = StardewValley.Object;

namespace BulkProcessing.Framework
{
    /// <summary>Where a bulk cask is allowed to work.</summary>
    internal enum CaskLocationRule
    {
        /// <summary>Anywhere, as this pack's Content Patcher version behaves today.</summary>
        Anywhere,

        /// <summary>
        /// Exactly where vanilla allows a cask: a cellar, or any location whose map sets
        /// the CanCaskHere property.
        /// </summary>
        VanillaRules,
    }

    /// <summary>
    /// The cellar restriction, as an option rather than as something to work around.
    /// </summary>
    /// <remarks>
    /// The obvious way to get the restriction lifted would be to use vanilla's cask and
    /// Harmony-patch IsValidCaskLocation. Two findings from tools/ilpeek say not to:
    ///
    ///   1. Cask.OutputCask returns null unless the machine is a Cask instance, and a
    ///      Cask is only ever constructed by a hardcoded "newobj Cask::.ctor" inside
    ///      Object.placementAction - a 3,600-instruction method. Making our machines
    ///      Casks therefore needs a patch of its own, on top of the location one.
    ///
    ///   2. Even with both patches, OutputCask produces vanilla's result at vanilla's
    ///      rate for a single item. A bulk machine wants capacity items at a scaled
    ///      time, so we would immediately be fighting the behaviour we patched our way
    ///      into inheriting.
    ///
    /// Our own output method has no location restriction to remove, so the restriction
    /// becomes something we ADD when asked, in five lines and with no patching at all.
    /// Nothing to conflict with another mod, and it works on all four tiers.
    ///
    /// The VanillaRules branch is copied from Cask.IsValidCaskLocation as read off the IL,
    /// not from documentation: a Cellar, or HasMapPropertyWithValue("CanCaskHere"). That
    /// property is the game's own hook for "casks work here", so a mod that adds a cask
    /// room should be picked up without this pack knowing anything about it - SVE's
    /// winery being the case worth testing. UNVERIFIED: SVE is not installed here, so
    /// whether its winery sets that property is an assumption, and if it does not, the
    /// fix is to add its location name to this check.
    /// </remarks>
    internal static class CaskLocations
    {
        public static bool Allows(Object machine, CaskLocationRule rule)
        {
            if (rule == CaskLocationRule.Anywhere)
                return true;

            GameLocation location = machine?.Location;
            if (location == null)
                return false;

            return location is Cellar
                   || location.HasMapPropertyWithValue("CanCaskHere");
        }

        /// <summary>
        /// Tell the player why nothing happened, borrowing vanilla's own string.
        /// </summary>
        /// <remarks>
        /// Suppressed while probing and while a machine is being loaded automatically,
        /// which is what vanilla does - otherwise Automate would paint the screen red
        /// once per machine per tick.
        /// </remarks>
        public static void Explain(bool probe)
        {
            if (probe || Object.autoLoadFrom != null)
                return;

            Game1.showRedMessageUsingLoadString("Strings\\Objects:CaskNoCellar");
        }
    }
}
