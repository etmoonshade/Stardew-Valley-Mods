using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Puts the machines into the game's data assets.
    /// </summary>
    /// <remarks>
    /// This is the whole of what the Content Patcher version spends 110 EditData patches
    /// and 24 sprite patches on, spread across fourteen include files and a 1,571-line
    /// content.json that lists each of them four times over.
    ///
    /// Everything is an Edit rather than a Load, so our entries land in the same asset
    /// vanilla's are in and are present the moment anything reads it. That is what keeps
    /// Automate working, since Automate 1.6+ drives every machine through Data/Machines.
    /// </remarks>
    internal sealed class ContentInjector
    {
        /*********
        ** Fields
        *********/
        private readonly string ModId;
        private readonly Func<ModConfig> GetConfig;
        private readonly MachineRegistry Registry;
        private readonly ArtStyles Art;
        private readonly Text Text;
        private readonly IMonitor Monitor;

        /// <summary>Shop prices are this multiple of the recipe's material value.</summary>
        private const int PriceFromMaterials = 10;

        /// <summary>A recipe costs this fraction of the machine's shop price.</summary>
        private const int RecipePriceDivisor = 50;

        /*********
        ** Public methods
        *********/
        public ContentInjector(string modId, Func<ModConfig> getConfig, MachineRegistry registry, ArtStyles art, Text text, IMonitor monitor)
        {
            this.ModId = modId;
            this.GetConfig = getConfig;
            this.Registry = registry;
            this.Art = art;
            this.Text = text;
            this.Monitor = monitor;
        }

        /// <summary>Handle one asset the game is loading.</summary>
        /// <remarks>
        /// Data/Machines is edited LATE; the other three are not. The difference is that
        /// Data/Machines is the only asset this mod READS while editing it. A bulk machine
        /// is a copy of whatever that asset says about the machine it derives from, so
        /// anything another mod adds there has to already be in the dictionary by the time
        /// the copy is taken - otherwise we inherit a machine nobody is playing with.
        ///
        /// That was not a theoretical worry. With the edit at the default priority, a log
        /// with Stardew Valley Expanded installed shows Content Patcher invalidating
        /// Data/Machines, then "Bulk Processing edited Data/Machines" and only afterwards
        /// "Content Patcher edited Data/Machines (for the 'Stardew Valley Expanded'
        /// content pack)". SVE adds a Goose Egg rule to the Mayonnaise Machine; we copied
        /// the machine before that rule existed, so a goose egg in a bulk mayonnaise
        /// machine fell through to the generic egg rule and came out as ordinary
        /// mayonnaise. Late puts us after every default-priority editor, Content Patcher
        /// included. A mod that explicitly asks for a priority later than Late still beats
        /// us, which is correct: that is a mod deliberately claiming the last word.
        ///
        /// The other three only ADD this mod's own keys and read nothing back, so running
        /// late would buy nothing and cost something: it would put our write on top of any
        /// other mod's edit to one of our entries, where the default lets theirs land on
        /// top of ours. Being overridable is the better default for data we generate.
        /// </remarks>
        public void OnAssetRequested(AssetRequestedEventArgs e)
        {
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Machines"))
                e.Edit(asset => this.EditMachines(asset.AsDictionary<string, MachineData>().Data), AssetEditPriority.Late);

            else if (e.NameWithoutLocale.IsEquivalentTo("Data/BigCraftables"))
                e.Edit(asset => this.EditBigCraftables(asset.AsDictionary<string, BigCraftableData>().Data));

            else if (e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
                e.Edit(asset => this.EditRecipes(asset.AsDictionary<string, string>().Data));

            else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
                e.Edit(asset => this.EditShops(asset.AsDictionary<string, ShopData>().Data));

            else if (e.NameWithoutLocale.StartsWith($"Mods/{this.ModId}/"))
                this.LoadSprite(e);
        }

        /// <summary>Every asset this mod writes to, for invalidating after a config change.</summary>
        public IEnumerable<string> AssetNames()
        {
            yield return "Data/Machines";
            yield return "Data/BigCraftables";
            yield return "Data/CraftingRecipes";
            yield return "Data/Shops";
        }

        /*********
        ** Data/Machines
        *********/
        private void EditMachines(IDictionary<string, MachineData> machines)
        {
            ModConfig config = this.GetConfig();

            // Built from the dictionary in hand, not by loading Data/Machines again, which
            // from inside this edit would be a re-entrant load of the asset being edited.
            foreach (BulkMachine machine in this.Registry.Build(machines))
            {
                if (!machines.TryGetValue(machine.Definition.DeriveFrom, out MachineData vanilla))
                    continue;

                MachineData built = machine.Definition.Aging != null
                    ? AgingBuilder.Build(
                        vanilla,
                        machine.Definition,
                        this.ModId,
                        machine.Capacity,
                        config.SpeedFor(machine.Definition.Id),
                        product => config.IsProductEnabled(product),
                        this.Text.NeedsCount(machine.Capacity))
                    : MachineBuilder.Build(
                        vanilla,
                        this.ModId,
                        machine.Capacity,
                        config.PreserveQuality,
                        config.SpeedFor(machine.Definition.Id),
                        // The kind, not the tier, so the log says it once rather than
                        // four times over.
                        machine.Definition.Name ?? machine.Definition.Id,
                        this.Monitor);

                this.ApplyMessages(built, machine);
                this.WarnMissingSecondFrame(machine, vanilla, config.ArtStyleFor(machine.Definition.Id));

                machines[machine.MachineKey] = built;
            }
        }

        /// <summary>
        /// Say so when a machine the game animates has no second frame to animate with.
        /// </summary>
        /// <remarks>
        /// ArtStyles.Load repeats the first frame when a style has no "(working)" or
        /// "(ready)" file, which is correct for the nine machines that never draw index 1
        /// and silently wrong for the five that do: the machine then looks the same busy
        /// as idle, and nothing says why.
        ///
        /// Whether the game draws index 1 is not this mod's decision - it is
        /// ShowNextIndexWhileWorking and ShowNextIndexWhenReady on the machine being
        /// scaled, which the clone brings along - so the two are asked together here
        /// rather than a list of five machines being kept by hand.
        ///
        /// Silent when there is NO art at all: that is a louder fault and EditBigCraftables
        /// already reports it, including the path it wanted.
        /// </remarks>
        private void WarnMissingSecondFrame(BulkMachine machine, MachineData vanilla, string style)
        {
            if (!vanilla.ShowNextIndexWhileWorking && !vanilla.ShowNextIndexWhenReady)
                return;

            if (!this.Art.Has(style, machine.Tier, machine.SpriteName)
                || this.Art.HasSecondFrame(style, machine.Tier, machine.SpriteName))
            {
                return;
            }

            string when = vanilla.ShowNextIndexWhenReady ? "ready" : "working";
            this.Monitor.LogOnce(
                $"{machine.InternalName} has no second animation frame, so it will look the same {when} as idle. "
                + $"Expected assets/<style>/{machine.Tier.Key} {machine.SpriteName} ({when}).png beside the sprite it did find. "
                + $"The game draws the second frame for this machine because {machine.Definition.DeriveFrom} does.",
                LogLevel.Error);
        }

        /// <summary>Replace vanilla's "needs one" messages with the bulk counts.</summary>
        private void ApplyMessages(MachineData machine, BulkMachine built)
        {
            if (machine.OutputRules != null)
            {
                foreach (MachineOutputRule rule in machine.OutputRules)
                {
                    int needed = rule.Triggers?.FirstOrDefault()?.RequiredCount ?? built.Capacity;
                    rule.InvalidCountMessage = this.Text.NeedsCount(needed);
                }
            }

            if (machine.AdditionalConsumedItems != null)
            {
                foreach (MachineItemAdditionalConsumedItems extra in machine.AdditionalConsumedItems)
                    extra.InvalidCountMessage = this.Text.NeedsFuel(extra.RequiredCount);
            }
        }

        /*********
        ** Data/BigCraftables
        *********/
        private void EditBigCraftables(IDictionary<string, BigCraftableData> items)
        {
            ModConfig config = this.GetConfig();

            foreach (BulkMachine machine in this.Registry.Machines())
            {
                string style = config.ArtStyleFor(machine.Definition.Id);
                bool hasArt = this.Art.Has(style, machine.Tier, machine.SpriteName);

                // Vanilla's own entry for the machine being scaled up, out of the
                // dictionary being edited rather than out of the item registry. This
                // editor IS the Data/BigCraftables load, so the registry cannot answer
                // yet - see Text.BaseMachineName. Used for the name, and below for the
                // sprite when this pack's own artwork is missing.
                //
                // Its DisplayName goes into the name UNRESOLVED, tokens and all, and the
                // game resolves the composed string per draw. Resolving it here is what
                // made every item name English in every language: see TESTING.md item 120.
                items.TryGetValue(Unqualify(machine.Definition.DeriveFrom), out BigCraftableData source);

                var data = new BigCraftableData
                {
                    Name = machine.ItemId,
                    DisplayName = this.Text.MachineName(machine.Definition, machine.Tier, source?.DisplayName),
                    Description = this.Text.MachineDescription(machine),
                    Price = 1,
                    Fragility = 0,
                    CanBePlacedIndoors = true,
                    CanBePlacedOutdoors = true,
                    IsLamp = false
                };

                if (hasArt)
                {
                    data.Texture = machine.TextureAssetName;
                    data.SpriteIndex = 0;
                }
                else
                {
                    // Reaching here is a packaging fault, not a configuration one. The
                    // chosen style falls back to Stock, and Stock is this pack's own
                    // artwork, so every machine shipped should have art at every tier -
                    // no art means a file is missing or a SpriteName does not match the
                    // filenames. Say so loudly.
                    this.Monitor.LogOnce(
                        $"No artwork for {machine.InternalName}. Expected assets/{ArtStyles.Default}/{machine.Tier.Key} {machine.SpriteName}.png. "
                        + $"It will wear the game's own {machine.Definition.DeriveFrom} sprite instead.",
                        LogLevel.Error);

                    // Still given a working sprite rather than left blank: an Error Item
                    // in somebody's save is a far worse outcome than the wrong picture,
                    // and the log line is what gets this fixed.
                    if (source != null)
                    {
                        data.Texture = source.Texture;
                        data.SpriteIndex = source.SpriteIndex;
                    }
                }

                items[machine.ItemId] = data;
            }
        }

        /*********
        ** Data/CraftingRecipes
        *********/
        private void EditRecipes(IDictionary<string, string> recipes)
        {
            foreach (BulkMachine machine in this.Registry.Machines())
            {
                if (machine.Definition.Recipe == null || machine.Definition.Recipe.Count == 0)
                    continue;

                Dictionary<string, int> ingredients = this.Ingredients(machine);
                if (ingredients.Count == 0)
                    continue;

                string parts = string.Join(" ", ingredients.Select(pair => $"{Unqualify(pair.Key)} {pair.Value}"));

                // THE LAST FIELD IS LEFT EMPTY ON PURPOSE. The game calls it
                // tokenizableDisplayName, and CraftingRecipe's constructor - read with
                // tools/ilpeek - branches on it: blank takes the produced item's
                // ParsedItemData.DisplayName, non-blank goes through TokenParser.ParseText.
                //
                // Blank is the better half of that branch. The recipe then cannot disagree
                // with the item, because there is one name instead of two copies that can
                // drift, and it follows the language for free. Writing a name here is what
                // made the crafting menu English in French alongside the item itself, the
                // other half of TESTING.md item 120.
                recipes[machine.ItemId] = $"{parts}/Home/{machine.ItemId}/true/none/";
            }
        }

        /// <summary>
        /// The scaled ingredient list for one machine, tier bars included.
        /// </summary>
        /// <remarks>
        /// A dictionary, so a tier bar that is already a vanilla ingredient is added to
        /// rather than repeated. That matters for the keg, whose vanilla recipe already
        /// has a copper and an iron bar: a crafting recipe cannot name the same ingredient
        /// twice, and the data version has to fold those two tiers together by hand.
        /// </remarks>
        private Dictionary<string, int> Ingredients(BulkMachine machine)
        {
            ModConfig config = this.GetConfig();
            var ingredients = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (KeyValuePair<string, int> pair in machine.Definition.Recipe)
            {
                int count = Round(pair.Value * machine.Capacity * config.IngredientScale);
                if (count > 0)
                    ingredients[pair.Key] = ingredients.GetValueOrDefault(pair.Key) + count;
            }

            if (config.RequireBars)
            {
                int bars = Round(machine.Capacity * machine.Tier.BarsPerCapacity * config.IngredientScale);
                if (bars > 0)
                    ingredients[machine.Tier.BarItemId] = ingredients.GetValueOrDefault(machine.Tier.BarItemId) + bars;
            }

            return ingredients;
        }

        /*********
        ** Data/Shops
        *********/
        private void EditShops(IDictionary<string, ShopData> shops)
        {
            ModConfig config = this.GetConfig();
            Dictionary<string, ObjectData> objects = this.LoadObjectData();

            // Counted and reported at the end. A silent pass here was the one thing that
            // made "nothing is in the shop" hard to tell apart from "the gate is doing its
            // job" - and the gate doing its job is the normal case, since every machine is
            // conditioned on the player already knowing the vanilla recipe.
            int items = 0;
            int recipes = 0;
            var missingShops = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (BulkMachine machine in this.Registry.Machines())
            {
                VendorDefinition vendor = machine.Definition.Vendor;
                if (vendor?.Shop == null)
                    continue;

                if (!shops.TryGetValue(vendor.Shop, out ShopData shop))
                {
                    // A definition naming a shop this install does not have. Worth a
                    // warning rather than a shrug: it is unreachable stock, and the only
                    // symptom otherwise is an empty shop.
                    missingShops.Add($"{vendor.Shop} (wanted by {machine.Definition.Id})");
                    continue;
                }

                shop.Items ??= new List<ShopItemData>();

                int price = this.ShopPrice(machine, objects, config);

                shop.Items.Add(new ShopItemData
                {
                    Id = machine.ItemId + "_Item",
                    ItemId = "(BC)" + machine.ItemId,
                    Condition = vendor.Condition,
                    Price = price,
                    ApplyProfitMargins = false
                });
                items++;

                if (vendor.SellsRecipe && machine.Definition.Recipe != null && machine.Definition.Recipe.Count > 0)
                {
                    shop.Items.Add(new ShopItemData
                    {
                        Id = machine.ItemId + "_Recipe",
                        ItemId = "(BC)" + machine.ItemId,
                        IsRecipe = true,
                        Condition = vendor.Condition,
                        Price = Math.Max(1, price / RecipePriceDivisor),
                        ApplyProfitMargins = false
                    });
                    recipes++;
                }
            }

            if (missingShops.Count > 0)
            {
                this.Monitor.LogOnce(
                    "These shops do not exist in this install, so the machines wanting them cannot be bought: "
                    + string.Join("; ", missingShops.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)) + ".",
                    LogLevel.Warn);
            }

            this.Monitor.LogOnce(
                $"Stocked {items} machines and {recipes} recipes across the shops. Each is gated on the player "
                + "already knowing the ordinary version's recipe, so an empty shop is expected until then.",
                LogLevel.Debug);
        }

        /// <summary>
        /// What a machine costs in a shop.
        /// </summary>
        /// <remarks>
        /// Ten times the gold value of its own recipe, so a machine that is twice the work
        /// to craft is twice the price without anyone deciding that separately. A machine
        /// with no recipe has no material value to derive from and uses its declared flat
        /// price times capacity instead - the wood chipper is the only one, and 1,000g is
        /// vanilla's own price for it.
        /// </remarks>
        private int ShopPrice(BulkMachine machine, Dictionary<string, ObjectData> objects, ModConfig config)
        {
            if (machine.Definition.Recipe == null || machine.Definition.Recipe.Count == 0)
            {
                int flat = machine.Definition.FlatPrice ?? 100;
                return Math.Max(1, Round(flat * machine.Capacity * config.PriceScale));
            }

            int materials = 0;
            foreach (KeyValuePair<string, int> pair in this.Ingredients(machine))
                materials += pair.Value * UnitPrice(objects, pair.Key);

            return Math.Max(1, Round(materials * PriceFromMaterials * config.PriceScale));
        }

        private Dictionary<string, ObjectData> LoadObjectData()
        {
            try
            {
                return Game1.content.Load<Dictionary<string, ObjectData>>("Data/Objects");
            }
            catch (Exception ex)
            {
                this.Monitor.LogOnce($"Could not read Data/Objects for shop pricing, falling back to zero-value materials: {ex.Message}", LogLevel.Warn);
                return new Dictionary<string, ObjectData>();
            }
        }

        private static int UnitPrice(Dictionary<string, ObjectData> objects, string itemId)
        {
            return objects.TryGetValue(Unqualify(itemId), out ObjectData data)
                ? Math.Max(0, data.Price)
                : 0;
        }

        /*********
        ** Sprites
        *********/
        private void LoadSprite(AssetRequestedEventArgs e)
        {
            ModConfig config = this.GetConfig();

            foreach (BulkMachine machine in this.Registry.Machines())
            {
                if (!e.NameWithoutLocale.IsEquivalentTo(machine.TextureAssetName))
                    continue;

                string style = config.ArtStyleFor(machine.Definition.Id);

                if (!this.Art.Has(style, machine.Tier, machine.SpriteName))
                    return;

                BulkMachine captured = machine;
                e.LoadFrom(
                    () => (object)this.Art.Load(style, captured.Tier, captured.SpriteName),
                    AssetLoadPriority.Medium);
                return;
            }
        }

        /*********
        ** Shared
        *********/
        /// <summary>Strip a "(O)" prefix, which crafting recipes and Data/Objects keys do
        /// not carry.</summary>
        private static string Unqualify(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return itemId;

            int close = itemId.IndexOf(')');
            return itemId.StartsWith("(", StringComparison.Ordinal) && close > 0
                ? itemId.Substring(close + 1)
                : itemId;
        }

        /// <summary>Round half away from zero, matching Content Patcher's Round token, so
        /// prices and counts come out the same as the data version's.</summary>
        private static int Round(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
