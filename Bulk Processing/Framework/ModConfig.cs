using System;
using System.Collections.Generic;

namespace BulkProcessing.Framework
{
    /// <summary>The settings, as a plain class SMAPI reads and writes as JSON.</summary>
    /// <remarks>
    /// Every per-machine and per-product setting is a dictionary rather than a field,
    /// because the machine list is data and a third party can add to it. The Content
    /// Patcher version has to declare each option in content.json by hand - 52 of them,
    /// including 11 art dropdowns that each had to be added when a machine was - which is
    /// also why a content pack could never contribute a machine to it: there would be no
    /// way to give that machine a toggle.
    ///
    /// A key missing from a dictionary means "default", so adding a machine never
    /// invalidates an existing config.json and removing one leaves a harmless orphan.
    /// </remarks>
    internal sealed class ModConfig
    {
        /*********
        ** Per machine
        *********/
        /// <summary>Whether each machine kind is added at all, keyed by definition id.</summary>
        public Dictionary<string, bool> EnabledMachines { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The art style each machine kind uses, keyed by definition id.</summary>
        /// <remarks>"Stock" means the game's own sprite, which is always available.</remarks>
        public Dictionary<string, string> ArtStyles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /*********
        ** Per aging product
        *********/
        /// <summary>Whether each cask product is aged, keyed by product id.</summary>
        public Dictionary<string, bool> AgedProducts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /*********
        ** Difficulty
        *********/
        /// <summary>Multiplies every crafting ingredient count.</summary>
        public float IngredientScale { get; set; } = 1f;

        /// <summary>Multiplies every shop price.</summary>
        public float PriceScale { get; set; } = 1f;

        /// <summary>Whether recipes ask for the tier's metal bars on top of the scaled
        /// vanilla ingredients.</summary>
        public bool RequireBars { get; set; } = true;

        /// <summary>
        /// How big a batch a machine may take, expressed as which stack size to obey.
        /// </summary>
        /// <remarks>
        /// In the Content Patcher pack this has to be a question put to the player, because
        /// a content pack cannot find out how big a stack is - the limit is not in the item
        /// data, it comes from Item.maximumStackSize() in code, and CP has no token that
        /// reads it. So the pack asks, and a player who has installed a stack-size mod and
        /// not noticed the option quietly loses items off the top of every batch.
        ///
        /// Here the default detects it, and the question only has to be answered by someone
        /// who wants to override the answer.
        ///
        /// This was called RespectStackLimit with values Auto / On / Off, which read as a
        /// yes-or-no when it is not one: "Always" sounds like "always obey the real stack
        /// size", and it meant the opposite - always assume 999 whatever the game says.
        /// Naming the values after what they DO removes the question.
        /// </remarks>
        public StackLimitMode BatchLimit { get; set; } = StackLimitMode.Detect;

        /*********
        ** Behaviour
        *********/
        /// <summary>A speed multiplier applied to every machine; 2 means twice as fast.</summary>
        public float ProcessingSpeed { get; set; } = 1f;

        /// <summary>
        /// Per-machine speed, as a multiplier ON TOP OF <see cref="ProcessingSpeed"/>.
        /// </summary>
        /// <remarks>
        /// A multiplier rather than an absolute figure, because a slider cannot express
        /// "not set". With absolutes, moving the overall speed would leave behind any
        /// machine whose own value happened to equal the old overall one, and there would
        /// be no way to tell a deliberate 1x from an untouched one. As a multiplier the
        /// default is unambiguously 1, the overall slider keeps working, and the two
        /// compose - overall 2 with a furnace at 0.5 is a furnace at vanilla speed while
        /// everything else is doubled.
        /// </remarks>
        public Dictionary<string, float> MachineSpeeds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Whether outputs inherit the quality of what went in.</summary>
        public bool PreserveQuality { get; set; } = true;

        /// <summary>Whether bulk casks are restricted the way vanilla restricts its own.</summary>
        /// <remarks>
        /// Anywhere by default, matching what the Content Patcher version does today, so
        /// nobody's outdoor casks stop working. VanillaRules is for players who want the
        /// cellar to mean something, and it is vanilla's actual test - a Cellar or any map
        /// setting CanCaskHere - so a mod that adds its own cask room is covered without
        /// this mod naming it.
        /// </remarks>
        public CaskLocationRule CaskLocations { get; set; } = CaskLocationRule.Anywhere;

        /*********
        ** Accessors
        *********/
        /// <summary>Whether a machine kind is switched on. Unknown keys default to on.</summary>
        public bool IsMachineEnabled(string id)
        {
            return !this.EnabledMachines.TryGetValue(id, out bool enabled) || enabled;
        }

        /// <summary>The art style chosen for a machine kind.</summary>
        public string ArtStyleFor(string id)
        {
            return this.ArtStyles.TryGetValue(id, out string style) && !string.IsNullOrWhiteSpace(style)
                ? style
                : "Stock";
        }

        /// <summary>The speed one machine kind runs at, overall setting included.</summary>
        public float SpeedFor(string id)
        {
            float own = id != null && this.MachineSpeeds.TryGetValue(id, out float scale) && scale > 0f
                ? scale
                : 1f;

            return this.ProcessingSpeed * own;
        }

        /// <summary>The per-machine multiplier alone, for the config menu to show.</summary>
        public float MachineSpeedFor(string id)
        {
            return id != null && this.MachineSpeeds.TryGetValue(id, out float scale) && scale > 0f
                ? scale
                : 1f;
        }

        /// <summary>Whether a cask product is aged, falling back to the product's own
        /// default rather than to a blanket yes.</summary>
        public bool IsProductEnabled(AgingProduct product)
        {
            if (product?.Id == null)
                return false;

            return this.AgedProducts.TryGetValue(product.Id, out bool enabled)
                ? enabled
                : product.EnabledByDefault;
        }
    }

    /// <summary>
    /// Which stack size a batch's OUTPUT has to fit inside.
    /// </summary>
    /// <remarks>
    /// None of these lift the limit on what a machine can be loaded with, which is the
    /// real stack size and is not a choice - the game refuses an input it cannot take from
    /// a single stack. See StackLimit.
    /// </remarks>
    internal enum StackLimitMode
    {
        /// <summary>Whatever the game reports, so a stack-size mod is picked up on its
        /// own.</summary>
        Detect,

        /// <summary>The vanilla 999, whatever the game reports. Applies to the loading side
        /// too, since a player picking this is saying not to trust the detected figure.
        /// </summary>
        Vanilla,

        /// <summary>No ceiling on the output. Machines run as much of the full ladder as
        /// they can be loaded with, and anything a batch produces past the real stack size
        /// is lost.</summary>
        Unlimited
    }
}
