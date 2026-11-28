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
    /// Options and Cask Products are clickable sub-pages rather than headers in one scroll.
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
        private const string PageMachineOptions = "machineOptions";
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
        /// <remarks>
        /// Called once, from GameLaunched. If it is ever called twice, every page and
        /// every option below appears twice, so keep it that way.
        ///
        /// ABOUT THE DOUBLED "Mod Options" BUTTON. On 2026-11-26 the vanilla Options page
        /// was seen with two of GMCM's own "Mod Options" buttons stacked on each other,
        /// while this mod was installed. It has not reproduced since, on that build or on
        /// the one before it, and there are no steps that bring it back.
        ///
        /// The known cause is a mod stashing and replacing GameMenu, which makes GMCM
        /// insert its button a second time. This mod should not be able to do that:
        ///
        ///   - it contains no menu code at all. No activeClickableMenu, no GameMenu, no
        ///     IClickableMenu, no MenuChanged handler, no Harmony. Three SMAPI events
        ///     and the api.Register below.
        ///   - the one moment it does anything unusual with a menu open is Rebuild, which
        ///     fires about sixty InvalidateCache calls from inside GMCM's Save callback.
        ///     SMAPI's CoreAssetPropagator contains the word "menu" zero times, so
        ///     propagating an invalidated asset cannot construct or replace one.
        ///
        /// That is as far as reading the code goes, and it is not a proof. A bug that
        /// cannot be reproduced in any context cannot be ruled out 100%, and "we looked
        /// and found no mechanism" is a weaker statement than it sounds. If it turns up
        /// again, the first thing worth knowing is whether it survives removing this mod.
        /// </remarks>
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
            this.BuildMachineOptionsPage(api);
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

            api.AddPageLink(this.Manifest, PageMachines, () => this.Line("config.page.machines", "Machine Toggles"),
                () => this.Line("config.page.machines.tooltip", "Which machines this mod adds."));

            api.AddPageLink(this.Manifest, PageAppearance, () => this.Line("config.page.appearance", "Appearance"),
                () => this.Line("config.page.appearance.tooltip", "The artwork each machine uses."));

            api.AddPageLink(this.Manifest, PageDifficulty, () => this.Line("config.page.difficulty", "Difficulty"),
                () => this.Line("config.page.difficulty.tooltip", "Costs, prices and batch sizes."));

            api.AddPageLink(this.Manifest, PageMachineOptions, () => this.Line("config.page.machineOptions", "Machine Options"),
                () => this.Line("config.page.machineOptions.tooltip", "How fast machines work, what quality they return, and where casks work."));

            if (this.AgingDefinitions().Any())
            {
                api.AddPageLink(this.Manifest, PageProducts, () => this.Line("config.page.products", "Cask Products"),
                    () => this.Line("config.page.products.tooltip", "What a bulk cask will age."));
            }
        }

        private void BuildMachinesPage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageMachines, () => this.Line("config.page.machines", "Machine Toggles"));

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
                    () => this.Strings.BaseMachineName(captured),
                    () => captured.SourceLabel == null
                        ? null
                        : this.Line(
                            "config.machine.from",
                            new { source = captured.SourceLabel },
                            $"From {captured.SourceLabel}"));
            }
        }

        private void BuildAppearancePage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageAppearance, () => this.Line("config.page.appearance", "Appearance"));

            // Only machines that actually have a choice. A dropdown holding one value is
            // not a setting, and fourteen of them with three worth opening is worse than
            // saying nothing: it invites clicking through all of them to find out which.
            //
            // "A choice" includes a machine set to a style that is no longer installed,
            // which is why this counts OptionsFor rather than StylesFor. Removing an art
            // pack used to strand the setting: the machine quietly wore Stock, and the row
            // that would have let the player say so had vanished with the pack, because
            // one installed style is not more than one. The config outlived the artwork
            // and there was no way back.
            List<MachineDefinition> choosable = this.Definitions()
                .Where(definition => this.OptionsFor(definition).Length > 1)
                .ToList();

            if (choosable.Count == 0)
            {
                api.AddParagraph(this.Manifest, () => this.Line(
                    "config.appearance.noneInstalled",
                    "No alternative artwork is installed, so there is nothing to choose. Art packs add folders under assets, and any machine they cover will appear here."));
                return;
            }

            api.AddParagraph(this.Manifest, () => this.Line(
                "config.appearance.intro",
                "Stock is this pack's own artwork. Other entries are folders under assets, here or in any art pack you have installed. Machines with only one option are left out, except where the style you chose is no longer installed - those stay so you can change them back."));

            foreach (MachineDefinition definition in choosable)
            {
                MachineDefinition captured = definition;
                string[] installed = this.StylesFor(captured);

                api.AddTextOption(
                    this.Manifest,
                    () => this.GetConfig().ArtStyleFor(captured.Id),
                    value => this.GetConfig().ArtStyles[captured.Id] = value,
                    () => this.Strings.BaseMachineName(captured),
                    null,
                    this.OptionsFor(captured),
                    value => installed.Contains(value, StringComparer.OrdinalIgnoreCase)
                        ? value
                        : this.Strings.NotInstalled(value));
            }
        }

        /// <summary>
        /// The styles to offer for one machine: those installed, plus the one it is set to
        /// if that has gone away.
        /// </summary>
        /// <remarks>
        /// The stale value is offered rather than erased. Writing Stock into the config
        /// the moment a style goes missing would self-heal the menu and throw the player's
        /// choice away with it - and the commonest reason a folder is missing for one
        /// startup is that an art pack is being updated. Showing it, marked, lets them
        /// change it if they meant to and costs them nothing if they did not.
        ///
        /// Read at page-build time, which is once, at GameLaunched. That matches
        /// ArtStyles, which scans the folders in its own constructor: neither notices a
        /// folder appearing or vanishing mid-session, and both agree about it.
        /// </remarks>
        private string[] OptionsFor(MachineDefinition definition)
        {
            string[] installed = this.StylesFor(definition);
            string chosen = this.GetConfig().ArtStyleFor(definition.Id);

            if (installed.Contains(chosen, StringComparer.OrdinalIgnoreCase))
                return installed;

            return installed.Append(chosen).ToArray();
        }

        /// <summary>The art styles offered for one machine, default first.</summary>
        private string[] StylesFor(MachineDefinition definition)
        {
            string spriteName = definition.SpriteName ?? definition.Name ?? definition.Id;
            return this.Art.NamesFor(spriteName).ToArray();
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
                () => this.GetConfig().BatchLimit.ToString(),
                value => this.GetConfig().BatchLimit = Parse(value, StackLimitMode.Detect),
                () => this.Line("config.BatchLimit.name", "Batch size limit"),
                () => this.Line("config.BatchLimit.description", "Anything a batch produces beyond one stack is lost, so capacity is trimmed to fit whichever limit you pick. This governs the output only: a load is always held to one stack, because the game will not accept more than that in one go."),
                Enum.GetNames(typeof(StackLimitMode)),
                value => this.Line("config.BatchLimit.values." + value.ToLowerInvariant(), value));

            // The live figure, so "Detect" is not a promise the player has to take on
            // trust. It is also the fastest way to tell whether a stack-size mod is being
            // picked up at all.
            api.AddParagraph(this.Manifest, this.DetectedStackNote);
        }

        private void BuildMachineOptionsPage(IGenericModConfigMenuApi api)
        {
            api.AddPage(this.Manifest, PageMachineOptions, () => this.Line("config.page.machineOptions", "Machine Options"));

            api.AddNumberOption(
                this.Manifest,
                () => this.GetConfig().ProcessingSpeed,
                value => this.GetConfig().ProcessingSpeed = value,
                () => this.Line("config.ProcessingSpeed.name", "All machines"),
                () => this.Line("config.ProcessingSpeed.description", "2 means twice as fast. Every machine, the dehydrator included - at 16 that one is ready in about an hour instead of next morning."),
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
            api.AddSectionTitle(this.Manifest, () => this.Line("config.speed.perMachine", "Per Machine"));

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
                    () => this.Strings.BaseMachineName(captured),
                    () => this.EffectiveSpeedNote(captured.Id),
                    MinSpeed, MaxSpeed, SpeedStep);
            }
        }

        /// <summary>What a machine's two multipliers actually come to, for its tooltip.</summary>
        private string EffectiveSpeedNote(string id)
        {
            float effective = this.GetConfig().SpeedFor(id);
            string shown = effective.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);

            return this.Line(
                "config.speed.effective",
                new { speed = shown },
                $"Currently {shown}x overall.");
        }

        private void BuildProductsPage(IGenericModConfigMenuApi api)
        {
            List<MachineDefinition> aging = this.AgingDefinitions().ToList();
            if (!aging.Any())
                return;

            api.AddPage(this.Manifest, PageProducts, () => this.Line("config.page.products", "Cask Products"));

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
                        () => this.ProductDaysNote(owner, captured));
                }
            }
        }

        /// <summary>What one quality step actually costs a player, for a product's tooltip.</summary>
        /// <remarks>
        /// Routed through the same AgingOutput.MinutesForStep the machine itself uses rather
        /// than dividing by the speed here. The two numbers cannot then drift: the tooltip
        /// is reading the machine's own arithmetic, ten-minute clock rounding included,
        /// instead of a second copy of it that someone would have to remember to update.
        /// SpeedFor is the same combined multiplier ContentInjector writes into the rule, so
        /// the figure shown is the figure the rule was built with.
        ///
        /// Normal quality is passed because that is the step the string describes. The
        /// gold-to-iridium step is twice it, which the string says in words - and the
        /// doubling happens before the speed division, so saying it in words stays true at
        /// every setting.
        ///
        /// Where two aging machines offer the same product the page shows it once, and this
        /// reads the first one's speed: the same machine whose rule that one toggle controls.
        /// </remarks>
        private string ProductDaysNote(MachineDefinition owner, AgingProduct product)
        {
            float speed = this.GetConfig().SpeedFor(owner.Id);
            double days = AgingOutput.MinutesForStep(product.DaysPerStep, 0, speed) / 1440d;
            string shown = FormatDays(days);

            return this.Line(
                "config.product.days",
                new { days = shown },
                $"{shown} days per quality step, doubled for the last one.");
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

        /// <summary>
        /// The stack size the game reports, as a line the player can read.
        /// </summary>
        /// <remarks>
        /// The number goes in as a TOKEN rather than being baked into the English
        /// fallback. Baking it in would mean a translator adding this key silently
        /// replaced the live figure with a fixed sentence - the same trap the art
        /// availability line had.
        /// </remarks>
        private string DetectedStackNote()
        {
            int size = StackLimit.Detect();

            return this.Line(
                "config.difficulty.stackNote",
                new { size },
                $"The game currently reports a maximum stack of {size}.");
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

        /// <summary>A translated line with live values in it, or the English fallback.</summary>
        /// <remarks>
        /// Every live value goes in as a TOKEN. Baking one into the English fallback and
        /// leaving the key tokenless means a translator who adds that key silently replaces
        /// a live figure with a fixed sentence - their text would read "4 days per quality
        /// step" forever, whatever the definition says. Three lines had that shape before
        /// this overload existed: the pack a machine came from, a product's days per step,
        /// and a machine's effective speed.
        /// </remarks>
        private string Line(string key, object tokens, string fallback)
        {
            Translation translation = this.Helper.Translation.Get(key, tokens);
            return translation.HasValue() ? translation.ToString() : fallback;
        }

        /// <summary>A product's days-per-step as a number, for the tooltip to put in a sentence.</summary>
        /// <remarks>
        /// The NUMBER only. The sentence around it is a translation, so this must not
        /// contain one - see the token note on <see cref="Line(string, object, string)"/>.
        /// </remarks>
        private static string FormatDays(double days)
        {
            return days.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);
        }

        private static TEnum Parse<TEnum>(string value, TEnum fallback) where TEnum : struct
        {
            return Enum.TryParse(value, ignoreCase: true, out TEnum parsed) ? parsed : fallback;
        }
    }
}
