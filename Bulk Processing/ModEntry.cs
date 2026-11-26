using System.Collections.Generic;
using BulkProcessing.Framework;
using Newtonsoft.Json;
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

        /// <summary>The settings as they were when the machines were last built, serialised
        /// so a no-op save can be recognised without tracking each option.</summary>
        private string AppliedConfig;

        /*********
        ** Public methods
        *********/
        public override void Entry(IModHelper helper)
        {
            this.Config = helper.ReadConfig<ModConfig>();
            this.AppliedConfig = JsonConvert.SerializeObject(this.Config);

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

            // Both are re-checks of the stack size, not duplicates. GameLaunched is the
            // first moment every mod's Entry has run, so a stack-size mod's Harmony patch
            // is certainly in place; SaveLoaded catches one that takes its limit from a
            // per-save setting instead.
            helper.Events.GameLoop.SaveLoaded += (_, _) => this.RecheckStackLimit();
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

            this.RecheckStackLimit();
        }

        /// <summary>
        /// Rebuild if the stack size is not what the capacities were built against.
        /// </summary>
        /// <remarks>
        /// The game can load Data/Machines before every mod has finished starting, so the
        /// first build can happen while a stack-size mod has not yet raised the limit. The
        /// symptom is a trimmed iridium machine sitting under a setting that correctly
        /// reports 9999 - the capacities were right for what the game said at the time,
        /// and the two never met again.
        ///
        /// Cheap when nothing changed, which is the normal case, because the comparison
        /// does not build anything.
        /// </remarks>
        private void RecheckStackLimit()
        {
            if (!this.Registry.StackLimitHasChanged(out int now))
                return;

            this.Monitor.Log(
                $"Stack size is {now}, not {this.Registry.BuiltWithLoadLimit} as it was when the machines were built. Rebuilding capacities.",
                LogLevel.Debug);

            this.Rebuild();
        }

        /// <summary>Apply a config change without a restart.</summary>
        /// <remarks>
        /// Generic Mod Config Menu calls this whenever the player saves, whether anything
        /// was changed or not, and a rebuild is about sixty cache invalidations. So a Save
        /// and Close with nothing touched used to redo all of it for nothing.
        ///
        /// The first log showed two full passes a second apart, which I read as GMCM
        /// saving once per page. That was wrong - the player had clicked Save and Close
        /// twice. The narrower claim is the one that holds: saving without changing
        /// anything should not rebuild, and now it does not.
        /// </remarks>
        private void Save()
        {
            string snapshot = JsonConvert.SerializeObject(this.Config);
            if (snapshot == this.AppliedConfig)
                return;

            this.AppliedConfig = snapshot;
            this.Helper.WriteConfig(this.Config);
            AgingOutput.Config = this.Config;

            this.Rebuild();
            this.Monitor.Log("Settings changed; machines rebuilt.", LogLevel.Debug);
        }

        /// <summary>Throw the machine list away and reload everything built from it.</summary>
        /// <remarks>
        /// The list depends on things that can change mid-session - capacity on the stack
        /// limit, which rules exist on the per-product toggles - so there is no way to
        /// patch it in place.
        /// </remarks>
        private void Rebuild()
        {
            this.Registry.Invalidate();

            foreach (string name in this.Injector.AssetNames())
                this.Helper.GameContent.InvalidateCache(name);

            foreach (BulkMachine machine in this.Registry.Machines())
                this.Helper.GameContent.InvalidateCache(machine.TextureAssetName);
        }

        /// <summary>Put every setting back to its default.</summary>
        /// <remarks>
        /// The snapshot is NOT updated here. GMCM calls Reset and then Save, so leaving
        /// the snapshot as the old settings is what makes that Save see a change and
        /// rebuild. Updating it here would make Reset silently do nothing.
        /// </remarks>
        private void Reset()
        {
            this.Config = new ModConfig();
            AgingOutput.Config = this.Config;
        }
    }
}
