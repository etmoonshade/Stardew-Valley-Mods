using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewValley.GameData.Machines;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Builds the Generic Mod Config Menu, with the submenus the data version could not
    /// have.
    /// </summary>
    /// <remarks>
    /// Two things are different in kind here, not just in polish.
    ///
    /// The first is the page structure: Machine Toggles, Appearance, Difficulty, Machine
    /// Speed and Cask Products are clickable sub-pages rather than headers in one scroll.
    /// Content Patcher's GMCM bridge has no AddPage, so a content pack cannot do this at
    /// all.
    ///
    /// The second is that the options are GENERATED from the loaded definitions. The data
    /// version declares all 52 of its options in content.json by hand, which is why adding
    /// a machine means adding an enable toggle and an art dropdown and a translation for
    /// each - and why a third party could never contribute a machine to it, since their
    /// machine could not have a toggle. Here a machine that showed up in a content pack
    /// gets its toggle and its art dropdown because the menu is drawn from whatever
    /// loaded.
    /// </remarks>
    internal sealed class ConfigMenu
    {
        /*********
        ** Fields
        *********/
        private readonly IModHelper Helper;
        private readonly IManifest Manifest;
        private readonly IMonitor Monitor;
        private readonly Func<ModConfig> GetConfig;
        private readonly Func<Dictionary<string, MachineDefinition>> GetDefinitions;
        private readonly ArtStyles Art;
        private readonly Text Strings;
        private readonly Action Reset;
        private readonly Action Save;

        private const string PageMachines = "machines";
        private const string PageAppearance = "appearance";
        private const string PageDifficulty = "difficulty";
        private const string PageSpeed = "speed";
        private const string PageProducts = "products";

        /// <summary>The speed slider's range. The top end is deliberately generous: these
        /// are bulk machines and somebody running a stack-size mod is already past what
        /// the base game expects.</summary>
        private const float MinSpeed = 0.25f;
        private const float MaxSpeed = 16f;
        private const float SpeedStep = 0.25f;

        /*********
        ** Public methods
        *********/
        public ConfigMenu(
            IModHelper helper,
            IManifest manifest,
            IMonitor monitor,
            Func<ModConfig> getConfig,
            Func<Dictionary<string, MachineDefinition>> getDefinitions,
            ArtStyles art,
            Text strings,
            Action reset,
            Action save)
        {
            this.Helper = helper;
            this.Manifest = manifest;
            this.Monitor = monitor;
            this.GetConfig = getConfig;
            this.GetDefinitions = getDefinitions;
            this.Art = art;
            this.Strings = strings;
            this.Reset = reset;
            this.Save = save;
        }

        /// <summary>Build the menu, if Generic Mod Config Menu is installed.</summary>
        public void Register()
        {
            IGenericModConfigMenuApi api = this.Helper.ModRegistry
                .GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");

            if (api == null)
            {
                this.Monitor.Log("Generic Mod Config Menu is not installed; settings can still be edited in config.json.", LogLevel.Trace);
                return;
            }

            api.Register(this.Manifest, this.Reset, this.Save);

            this.BuildLanding(api);
            this.BuildMachinesPage(api);
            this.BuildAppearancePage(api);
            this.BuildDifficultyPage(api);
            this.BuildSpeedPage(api);
            this.BuildProductsPage(api);
        }

        /*********
        ** Private methods
        *********/
        private void BuildLanding(IGenericModConfigMenuApi api)
        {
            api.AddParagraph(this.Manifest, () => this.Line(
                "config.intro",
                "Bulk versions of fourteen machines, in four tiers each. Everything below can be changed mid-save."));

            api.AddPageLink(this.Manifest, PageMachines, () => this.Line("config.page.machines", "Machine toggles"),
                () => this.Line("config.page.machines.tooltip", "Which machines this mod adds."));

            api.AddPageLink(this.Manifest, PageAppearance, () => this.Line("config.page.appearance", "Appearance"),
                () => this.Line("config.page.appearance.tooltip", "The artwork each machine uses."));

            api.AddPageLink(this.Manifest, PageDifficulty, () => this.Line("config.page.difficulty", "Difficulty"),
                () => this.Line("config.page.difficulty.tooltip", "Costs, prices and batch sizes."));

            api.AddPageLink(this.Manifest, PageSpeed, () => this.Line("config.page.speed", "Machine speed"),
                () => this.Line("config.page.speed.tooltip", "How fast machines work, and what quality they return."));

            if (this.AgingDefinitions().Any())
            {
                api.AddPageLink(this.Manifest, PageProducts, () => this.Line("config.page.products", "Cask products"),
                    () => this.Line("config.page.products.tooltip", "What a bulk cask will age."));
            }
        }

        private void BuildMachinesPage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageMachines, () => this.Line("config.page.machines", "Machine toggles"));

            api.AddParagraph(this.Manifest, () => this.Line(
                "config.machines.intro",
                "Turning a machine off removes it from shops and recipes. Any already placed stays where it is, so switch one off only if you have none out."));

            foreach (MachineDefinition definition in this.Definitions())
            {
                MachineDefinition captured = definition;
                api.AddBoolOption(
                    this.Manifest,
                    () => this.GetConfig().IsMachineEnabled(captured.Id),
                    value => this.GetConfig().EnabledMachines[captured.Id] = value,
                    () => captured.Name ?? captured.Id,
                    () => captured.SourceLabel == null ? null : this.Line("config.machine.from", "From " + captured.SourceLabel));
            }
        }

        private void BuildAppearancePage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageAppearance, () => this.Line("config.page.appearance", "Appearance"));

            api.AddParagraph(this.Manifest, () => this.Line(
                "config.appearance.intro",
                "Stock is this pack's own artwork. Other entries are folders under assets, here or in any art pack you have installed, so a style only appears for the machines it has art for."));

            // Computed from what is on disk, not written down. A hardcoded list of which
            // machines have alternatives is the same mistake as the heavy furnace tooltip:
            // right when written, silently wrong the moment somebody adds a PNG.
            api.AddParagraph(this.Manifest, this.AlternateArtNote);

            foreach (MachineDefinition definition in this.Definitions())
            {
                MachineDefinition captured = definition;
                string machineName = captured.Name ?? captured.Id;
                string[] styles = this.Art.NamesFor(captured.SpriteName ?? machineName).ToArray();

                // A machine with no art anywhere still gets its dropdown, holding only
                // Stock. Showing it greys nothing out and makes the list complete, which
                // is what was asked for.
                api.AddTextOption(
                    this.Manifest,
                    () => this.GetConfig().ArtStyleFor(captured.Id),
                    value => this.GetConfig().ArtStyles[captured.Id] = value,
                    () => machineName,
                    () => styles.Length > 1
                        ? null
                        : this.Line("config.appearance.stockOnly", "No alternative art is installed for this machine."),
                    styles);
            }
        }

        private void BuildDifficultyPage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageDifficulty, () => this.Line("config.page.difficulty", "Difficulty"));

            api.AddNumberOption(
                this.Manifest,
                () => this.GetConfig().IngredientScale,
                value => this.GetConfig().IngredientScale = value,
                () => this.Line("config.IngredientScale.name", "Crafting cost"),
                () => this.Line("config.IngredientScale.description", "Multiplies every ingredient count. 0.5 is half price."),
                0.25f, 4f, 0.25f);

            api.AddNumberOption(
                this.Manifest,
                () => this.GetConfig().PriceScale,
                value => this.GetConfig().PriceScale = value,
                () => this.Line("config.PriceScale.name", "Shop price"),
                () => this.Line("config.PriceScale.description", "Multiplies what the shops charge."),
                0.25f, 4f, 0.25f);

            api.AddBoolOption(
                this.Manifest,
                () => this.GetConfig().RequireBars,
                value => this.GetConfig().RequireBars = value,
                () => this.Line("config.RequireBars.name", "Recipes need metal bars"),
                () => this.Line("config.RequireBars.description", "Each tier asks for half its capacity in its own metal. Turning this off drops the bars from the recipe and from the price."));

            api.AddTextOption(
                this.Manifest,
                () => this.GetConfig().RespectStackLimit.ToString(),
                value => this.GetConfig().RespectStackLimit = Parse(value, StackLimitMode.Auto),
                () => this.Line("config.RespectStackLimit.name", "Keep batches inside one stack"),
                () => this.Line("config.RespectStackLimit.description", "Auto asks the game how big a stack is, so a stack-size mod is picked up on its own. A batch bigger than a stack loses the surplus."),
                Enum.GetNames(typeof(StackLimitMode)),
                value => this.Line("config.RespectStackLimit.values." + value.ToLowerInvariant(), value));

            api.AddParagraph(this.Manifest, () => this.Line(
                "config.difficulty.stackNote",
                "Detected stack size: " + StackLimit.Detect() + "."));
        }

        private void BuildSpeedPage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageSpeed, () => this.Line("config.page.speed", "Machine speed"));

            api.AddNumberOption(
                this.Manifest,
                () => this.GetConfig().ProcessingSpeed,
                value => this.GetConfig().ProcessingSpeed = value,
                () => this.Line("config.ProcessingSpeed.name", "All machines"),
                () => this.Line("config.ProcessingSpeed.description", "2 means twice as fast. The dehydrator is unaffected, because it finishes next morning however much is in it."),
                MinSpeed, MaxSpeed, SpeedStep);

            api.AddBoolOption(
                this.Manifest,
                () => this.GetConfig().PreserveQuality,
                value => this.GetConfig().PreserveQuality = value,
                () => this.Line("config.PreserveQuality.name", "Keep input quality"),
                () => this.Line("config.PreserveQuality.description", "Outputs come out at the quality that went in. With this off, machines behave exactly as vanilla's do."));

            api.AddTextOption(
                this.Manifest,
                () => this.GetConfig().CaskLocations.ToString(),
                value => this.GetConfig().CaskLocations = Parse(value, CaskLocationRule.Anywhere),
                () => this.Line("config.CaskLocations.name", "Where casks work"),
                () => this.Line("config.CaskLocations.description", "Anywhere, or the cellar and any room a mod marks as a cask room - which is what vanilla allows."),
                Enum.GetNames(typeof(CaskLocationRule)),
                value => this.Line("config.CaskLocations.values." + value.ToLowerInvariant(), value));

            // Per-machine speed, as a multiplier on the overall figure above rather than
            // an absolute one. A slider cannot express "not set", so an absolute would
            // leave a machine behind when the overall speed moved and there would be no
            // telling a deliberate 1x from an untouched one.
            api.AddSectionTitle(this.Manifest, () => this.Line("config.speed.perMachine", "Per machine"));

            api.AddParagraph(this.Manifest, () => this.Line(
                "config.speed.perMachine.intro",
                "These multiply the figure above, so 1 means no change. An overall speed of 2 with a furnace at 0.5 leaves the furnace at vanilla speed while everything else is doubled."));

            foreach (MachineDefinition definition in this.Definitions())
            {
                MachineDefinition captured = definition;
                api.AddNumberOption(
                    this.Manifest,
                    () => this.GetConfig().MachineSpeedFor(captured.Id),
                    value => this.GetConfig().MachineSpeeds[captured.Id] = value,
                    () => captured.Name ?? captured.Id,
                    () => this.EffectiveSpeedNote(captured.Id),
                    MinSpeed, MaxSpeed, SpeedStep);
            }
        }

        /// <summary>What a machine's two multipliers actually come to, for its tooltip.</summary>
        private string EffectiveSpeedNote(string id)
        {
            float effective = this.GetConfig().SpeedFor(id);
            string shown = effective.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);
            return $"Currently {shown}x overall.";
        }

        private void BuildProductsPage(IGenericModConfigMenuApi api)
        {
            List<MachineDefinition> aging = this.AgingDefinitions().ToList();
            if (!aging.Any())
                return;

            api.AddPage(this.Manifest, PageProducts, () => this.Line("config.page.products", "Cask products"));

            api.AddParagraph(this.Manifest, () => this.Line(
                "config.products.intro",
                "Each product climbs one quality step at a time. The six the game's own cask handles are read from its data rather than listed here, so a new one in a game update appears on its own."));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (MachineDefinition definition in aging)
            {
                MachineData vanilla = this.VanillaFor(definition);

                foreach (AgingProduct product in AgingBuilder.GetProducts(vanilla, definition))
                {
                    if (!seen.Add(product.Id))
                        continue;

                    AgingProduct captured = product;
                    MachineDefinition owner = definition;

                    api.AddBoolOption(
                        this.Manifest,
                        () => this.GetConfig().IsProductEnabled(captured),
                        value => this.GetConfig().AgedProducts[captured.Id] = value,
                        () => this.Strings.ProductName(owner, captured),
                        () => this.Line(
                            "config.product.days",
                            FormatDays(captured.DaysPerStep)));
                }
            }
        }

        /// <summary>
        /// Which machines actually have artwork beyond the default, named in one line.
        /// </summary>
        /// <remarks>
        /// So that nobody clicks through fourteen dropdowns to discover that three of them
        /// have anything in. Derived from the folders, so adding art updates this and
        /// nothing has to be remembered.
        /// </remarks>
        private string AlternateArtNote()
        {
            List<MachineDefinition> all = this.Definitions().ToList();
            var withArt = new List<string>();

            foreach (MachineDefinition definition in all)
            {
                string spriteName = definition.SpriteName ?? definition.Name ?? definition.Id;
                if (this.Art.NamesFor(spriteName).Count > 1)
                    withArt.Add(definition.Name ?? definition.Id);
            }

            if (withArt.Count == 0)
                return this.Line("config.appearance.noneInstalled", "No alternative artwork is installed, so every machine below offers only Stock.");

            if (withArt.Count == all.Count)
                return this.Line("config.appearance.allInstalled", "Alternative artwork is installed for every machine.");

            // The list goes in as a TOKEN, not baked into the fallback string. Putting it
            // in the fallback would mean a translator adding this key silently replaced
            // the computed list with a fixed sentence - the exact staleness this is here
            // to avoid, reintroduced through the translation file.
            string joined = string.Join(", ", withArt);
            return this.Line(
                "config.appearance.someInstalled",
                $"Alternative artwork currently exists only for: {joined}.",
                new { machines = joined });
        }

        /// <summary>Vanilla's entry for a definition's base machine, or null.</summary>
        private MachineData VanillaFor(MachineDefinition definition)
        {
            try
            {
                var machines = StardewValley.Game1.content.Load<Dictionary<string, MachineData>>("Data/Machines");
                return machines.TryGetValue(definition.DeriveFrom, out MachineData data) ? data : null;
            }
            catch
            {
                return null;
            }
        }

        private IEnumerable<MachineDefinition> Definitions()
        {
            return this.GetDefinitions().Values.OrderBy(d => d.Name ?? d.Id, StringComparer.OrdinalIgnoreCase);
        }

        private IEnumerable<MachineDefinition> AgingDefinitions()
        {
            return this.Definitions().Where(d => d.Aging != null);
        }

        /// <summary>A translated line, or the English fallback when the key is missing.</summary>
        /// <remarks>
        /// A fallback on every single string, so a half-finished translation shows English
        /// rather than a bare key - which is what a player sees as a broken mod.
        /// </remarks>
        private string Line(string key, string fallback)
        {
            Translation translation = this.Helper.Translation.Get(key);
            return translation.HasValue() ? translation.ToString() : fallback;
        }

        /// <summary>A translated line with tokens, or the English fallback.</summary>
        private string Line(string key, string fallback, object tokens)
        {
            Translation translation = this.Helper.Translation.Get(key, tokens);
            return translation.HasValue() ? translation.ToString() : fallback;
        }

        private static string FormatDays(double days)
        {
            string rounded = days.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);
            return $"{rounded} days per quality step, doubled for the last one.";
        }

        private static TEnum Parse<TEnum>(string value, TEnum fallback) where TEnum : struct
        {
            return Enum.TryParse(value, ignoreCase: true, out TEnum parsed) ? parsed : fallback;
        }
    }
}
