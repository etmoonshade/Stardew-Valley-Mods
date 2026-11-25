using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Machines;

namespace BulkProcessing
{
    /// <summary>
    /// The whole mod entry point, for the cask portion.
    /// </summary>
    /// <remarks>
    /// Worth comparing against what content.json has to say to achieve the same thing:
    /// four Include entries per machine kind, each carrying a dozen LocalTokens, plus a
    /// 982-line include behind them. The asset hook below is the entire plumbing.
    ///
    /// What is NOT sketched here, and would be real work in a full build:
    ///   - Data/BigCraftables entries, crafting recipes and shop stock, which the data
    ///     version also generates and which are about as much code again
    ///   - the sprite loading, currently 56 Load patches plus 20 EditImage patches
    ///   - the GMCM registration, which is where the submenus that started this would go
    ///   - save migration, since the item ids would have to stay byte-identical with the
    ///     CP pack's or everyone's placed machines turn into Error Items
    /// </remarks>
    public sealed class ModEntry : Mod
    {
        private Config Config;

        public override void Entry(IModHelper helper)
        {
            this.Config = helper.ReadConfig<Config>();

            // The game calls the output method by name out of Data/Machines, so it has
            // no way to reach this instance. Hand the settings over once.
            CaskOutput.Config = this.Config;

            helper.Events.Content.AssetRequested += this.OnAssetRequested;
        }

        private void OnAssetRequested(object sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo("Data/Machines"))
                return;

            // Edit, not Load: our entries go into the same asset vanilla's are in, so
            // they are present the moment anything reads it. That is what keeps Automate
            // happy, and it is the one thing the Extra Machine Configs route cannot
            // promise.
            e.Edit(asset =>
            {
                var machines = asset.AsDictionary<string, MachineData>().Data;
                CaskMachines.Apply(machines, this.Config);
            });
        }
    }
}
