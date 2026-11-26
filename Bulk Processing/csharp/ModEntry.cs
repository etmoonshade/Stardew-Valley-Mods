using System.Collections.Generic;
using BulkProcessing.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace BulkProcessing
{
    /// <summary>The mod entry point.</summary>
    public sealed class ModEntry : Mod
    {
        /*********
        ** Fields
        *********/
        private ModConfig Config;
        private Dictionary<string, MachineDefinition> Definitions;
        private MachineRegistry Registry;
        private ContentInjector Injector;
        private ArtStyles Art;
        private Text Strings;

        /*********
        ** Public methods
        *********/
        public override void Entry(IModHelper helper)
        {
            this.Config = helper.ReadConfig<ModConfig>();

            // The game calls the aging output method by name out of Data/Machines, so it
            // has no way to reach this instance. Hand the settings over once.
            AgingOutput.Config = this.Config;

            this.Art = new ArtStyles(helper, this.Monitor);
            this.Strings = new Text(helper.Translation);
            this.Definitions = new DefinitionLoader(helper, this.Monitor).Load();

            this.Registry = new MachineRegistry(
                this.ModManifest.UniqueID,
                () => this.Config,
                () => this.Definitions);

            this.Injector = new ContentInjector(
                this.ModManifest.UniqueID,
                () => this.Config,
                this.Registry,
                this.Art,
                this.Strings,
                this.Monitor);

            helper.Events.Content.AssetRequested += (_, e) => this.Injector.OnAssetRequested(e);
            helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        }

        /// <summary>Expose the definitions to other C# mods.</summary>
        /// <remarks>
        /// A mod that wants to add a machine can do it with a JSON file in a content pack
        /// and never touch this, which is the intended route. The API is for the cases a
        /// file cannot cover: reading what is loaded, and adding a machine whose shape is
        /// computed rather than written down.
        /// </remarks>
        public override object GetApi()
        {
            return new BulkProcessingApi(this.Definitions, () => this.Registry.Invalidate());
        }

        /*********
        ** Private methods
        *********/
        private void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            new ConfigMenu(
                this.Helper,
                this.ModManifest,
                this.Monitor,
                () => this.Config,
                () => this.Definitions,
                this.Art,
                this.Strings,
                this.Reset,
                this.Save)
                .Register();
        }

        /// <summary>Apply a config change without a restart.</summary>
        private void Save()
        {
            this.Helper.WriteConfig(this.Config);
            AgingOutput.Config = this.Config;

            // The machine list depends on the settings - capacity on the stack limit,
            // which rules exist on the per-product toggles - so it is thrown away and the
            // assets it fed are reloaded.
            this.Registry.Invalidate();
            foreach (string name in this.Injector.AssetNames())
                this.Helper.GameContent.InvalidateCache(name);

            foreach (BulkMachine machine in this.Registry.Machines())
                this.Helper.GameContent.InvalidateCache(machine.TextureAssetName);
        }

        private void Reset()
        {
            this.Config = new ModConfig();
            AgingOutput.Config = this.Config;
        }
    }
}
