using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.GameData.Machines;

namespace BulkProcessing.Framework
{
    /// <summary>One machine at one tier: everything the asset edits need to know.</summary>
    internal sealed class BulkMachine
    {
        /// <summary>The definition this came from.</summary>
        public MachineDefinition Definition { get; }

        /// <summary>Which of the four tiers.</summary>
        public Tier Tier { get; }

        /// <summary>Items per operation, after the stack limit has trimmed it.</summary>
        public int Capacity { get; }

        /// <summary>Whether the stack limit cut this tier below the capacity its definition
        /// asked for.</summary>
        public bool WasTrimmed { get; }

        /// <summary>Whether the whole machine was scaled down to fit the stack limit, rather
        /// than just having its top tier cut. True when even the bottom tier came down.</summary>
        public bool OnReducedLadder { get; set; }

        /// <summary>The unqualified item id, e.g. "Epsilon.BulkProcessing_CopperFurnace".</summary>
        public string ItemId { get; }

        /// <summary>The Data/Machines key, e.g. "(BC)Epsilon.BulkProcessing_CopperFurnace".</summary>
        public string MachineKey => "(BC)" + this.ItemId;

        /// <summary>The texture asset this machine's sprite is loaded into, when it has
        /// one.</summary>
        public string TextureAssetName { get; }

        /// <summary>The English name, e.g. "Copper Wood Chipper".</summary>
        public string InternalName { get; }

        /// <summary>The name this machine's sprite files are filed under.</summary>
        public string SpriteName { get; }

        /// <summary>What one operation of this machine moves, for the tooltip.</summary>
        /// <remarks>
        /// Measured from vanilla's first output rule rather than declared. A tooltip that
        /// restates numbers by hand is a tooltip that goes stale, which is exactly how the
        /// heavy furnace came to claim it smelted a fifth of what it smelted - and to say
        /// nothing at all about the coal it burns.
        /// </remarks>
        public MachineOperation Operation { get; set; }

        public BulkMachine(MachineDefinition definition, Tier tier, int capacity, bool wasTrimmed, string modId)
        {
            this.Definition = definition;
            this.Tier = tier;
            this.Capacity = capacity;
            this.WasTrimmed = wasTrimmed;
            this.ItemId = Tiers.ItemId(modId, definition, tier);
            this.TextureAssetName = $"Mods/{modId}/{definition.Id}_{tier.Key}";
            this.InternalName = $"{tier.Key} {definition.Name ?? definition.Id}";
            this.SpriteName = SpriteNaming.NameFor(definition);
        }
    }

    /// <summary>What one operation of a machine consumes and produces.</summary>
    internal sealed class MachineOperation
    {
        /// <summary>Items taken from the input slot.</summary>
        public int Input { get; set; }

        /// <summary>Extra items the machine burns, typically coal. Zero if none.</summary>
        public int Fuel { get; set; }

        /// <summary>Smallest and largest output stack. Equal when there is no roll.</summary>
        public int OutputMin { get; set; }

        public int OutputMax { get; set; }

        /// <summary>The output as a player reads it: "100" or "100 to 120".</summary>
        public string OutputRange =>
            this.OutputMax > this.OutputMin
                ? $"{this.OutputMin} to {this.OutputMax}"
                : this.OutputMin.ToString();
    }

    /// <summary>
    /// Works out the full set of machines to add, given the definitions and the settings.
    /// </summary>
    /// <remarks>
    /// Rebuilt whenever the config changes, which is what lets a setting like the capacity
    /// ladder or the stack limit take effect without the player restarting - and is also
    /// why none of this is baked into files on disk.
    /// </remarks>
    internal sealed class MachineRegistry
    {
        /*********
        ** Fields
        *********/
        private readonly string ModId;
        private readonly Func<ModConfig> GetConfig;
        private readonly Func<Dictionary<string, MachineDefinition>> GetDefinitions;

        private List<BulkMachine> Built;

        /// <summary>The stack size the built capacities were computed from, or null if
        /// nothing has been built yet.</summary>
        /// <remarks>
        /// Kept so the answer can be checked again later. Detecting a stack-size mod's
        /// raised limit is a race: that mod raises it with a Harmony patch during its own
        /// startup, and the game can load Data/Machines before every mod has finished
        /// doing that - in which case the capacities get built against the vanilla 999
        /// while the setting goes on reporting the real figure, and the two silently
        /// disagree for the rest of the session.
        ///
        /// It is the LOADING limit that is kept, not the output one, because that is the
        /// one that follows the detected size in both modes that read it. Under "No limit"
        /// the output limit is int.MaxValue and never changes, so watching it would miss a
        /// stack-size mod landing late - and the loading side is clamped in that mode too.
        /// </remarks>
        public int? BuiltWithLoadLimit { get; private set; }

        /*********
        ** Public methods
        *********/
        public MachineRegistry(string modId, Func<ModConfig> getConfig, Func<Dictionary<string, MachineDefinition>> getDefinitions)
        {
            this.ModId = modId;
            this.GetConfig = getConfig;
            this.GetDefinitions = getDefinitions;
        }

        /// <summary>
        /// The built list if there is one, or null - never builds.
        /// </summary>
        /// <remarks>
        /// For looking at what the capacities were before a rebuild. Machines() would build
        /// them to answer, which is the opposite of what a before-and-after wants.
        /// </remarks>
        public IReadOnlyList<BulkMachine> Peek()
        {
            return this.Built;
        }

        /// <summary>Throw away the built list, so the next read recomputes it.</summary>
        public void Invalidate()
        {
            this.Built = null;
            this.BuiltWithLoadLimit = null;
        }

        /// <summary>Whether the stack size now differs from the one the capacities were
        /// built against.</summary>
        /// <remarks>Deliberately does not build: asking must not have a side effect.</remarks>
        public bool StackLimitHasChanged(out int now)
        {
            now = StackLimit.LoadLimit(this.GetConfig());
            return this.BuiltWithLoadLimit != null && this.BuiltWithLoadLimit != now;
        }

        /// <summary>
        /// Every machine to add, building the list if it has not been built yet.
        /// </summary>
        /// <remarks>
        /// This loads Data/Machines to measure vanilla's rules, so it must NOT be called
        /// from inside an edit of Data/Machines - that is a re-entrant load. The
        /// Data/Machines handler calls <see cref="Build"/> with the dictionary it was
        /// already handed instead.
        ///
        /// Recomputes rather than returning a cached list, for the same reason Build does.
        /// Caching here left a hole the Build fix did not close: the other three assets
        /// are edited through this method, and if one of them reloaded before
        /// Data/Machines did after another mod's invalidation, it would have been built
        /// from capacities measured before that mod's edits. The content manager caches
        /// the asset itself, so the load below is a dictionary lookup after the first.
        /// </remarks>
        public IReadOnlyList<BulkMachine> Machines()
        {
            return this.Built = this.Compute(Game1.content.Load<Dictionary<string, MachineData>>("Data/Machines"));
        }

        /// <summary>Build the list from a Data/Machines dictionary already in hand.</summary>
        /// <remarks>
        /// Recomputes every time rather than returning a cached list, because this is the
        /// one call site that is handed the real asset. The capacities are measured from
        /// the vanilla rules - see MachineBuilder.LoadPerOperation - and those rules are
        /// not settled the first time Data/Machines is loaded: that happens before Content
        /// Patcher has even registered its patches, so the first measurement can be of a
        /// machine no player will ever see. Caching it would freeze that first answer and
        /// leave the reload unable to correct it.
        ///
        /// Cheap: fourteen definitions, a pass over each one's rules, no allocation worth
        /// counting, and Data/Machines is loaded a handful of times in a session.
        /// </remarks>
        public IReadOnlyList<BulkMachine> Build(IDictionary<string, MachineData> source)
        {
            return this.Built = this.Compute(source);
        }

        /*********
        ** Private methods
        *********/
        private List<BulkMachine> Compute(IDictionary<string, MachineData> source)
        {
            ModConfig config = this.GetConfig();

            // Two limits, because the two sides of an operation are not the same kind of
            // problem: a batch that produces too much loses the surplus, while a batch
            // that asks for too much cannot be loaded at all. See StackLimit.
            int outputLimit = StackLimit.Current(config);
            int loadLimit = StackLimit.LoadLimit(config);
            this.BuiltWithLoadLimit = loadLimit;
            var built = new List<BulkMachine>();

            foreach (MachineDefinition definition in this.GetDefinitions().Values)
            {
                if (!config.IsMachineEnabled(definition.Id))
                    continue;

                if (!source.TryGetValue(definition.DeriveFrom, out MachineData vanilla) || vanilla == null)
                {
                    // Not an error worth shouting about on its own line per tier: a
                    // definition pointing at a machine this install does not have is what
                    // a content pack for an unmet dependency looks like.
                    continue;
                }

                // An aging machine's operation is capacity items in and capacity items out,
                // one for one, so the stack it has to fit in is the capacity itself.
                int loadPer = definition.Aging != null ? 1 : MachineBuilder.LoadPerOperation(vanilla);
                int outputPer = definition.Aging != null ? 1 : MachineBuilder.OutputPerOperation(vanilla);

                int ceiling = CapacityLadder.CeilingFor(loadLimit, loadPer, outputLimit, outputPer);

                // Scaled by one factor to fit the ceiling, floored so every tier still
                // climbs. See CapacityLadder.Ladder.
                int[] wanted = Tiers.All.Select(tier => Tiers.RequestedCapacity(definition, tier)).ToArray();
                int[] ladder = CapacityLadder.Ladder(wanted, ceiling);

                // One factor for every tier means both questions a tooltip asks are a
                // comparison against what was wanted, and the BOTTOM tier is what tells
                // them apart. A machine held to 99 by its own output has a full copper tier
                // and a cut iridium one, so it is trimmed; a machine whose copper came down
                // too is on a smaller scale throughout.
                bool scaledDown = ladder[0] < wanted[0];

                for (int i = 0; i < Tiers.All.Count; i++)
                {
                    int capacity = ladder[i];

                    built.Add(new BulkMachine(definition, Tiers.All[i], capacity, capacity < wanted[i], this.ModId)
                    {
                        Operation = Measure(vanilla, capacity),
                        OnReducedLadder = scaledDown
                    });
                }
            }

            return built;
        }

        /// <summary>
        /// What one operation moves, read off vanilla's first output rule and scaled.
        /// </summary>
        /// <remarks>
        /// The first rule is the representative one on every machine here - copper ore for
        /// the furnaces, wood for the kiln. A machine whose first rule is not
        /// representative simply should not use these in its description.
        /// </remarks>
        private static MachineOperation Measure(MachineData vanilla, int capacity)
        {
            var op = new MachineOperation { Input = capacity, OutputMin = capacity, OutputMax = capacity };

            MachineOutputRule rule = vanilla.OutputRules?.FirstOrDefault();
            MachineOutputTriggerRule trigger = rule?.Triggers?.FirstOrDefault();
            MachineItemOutput output = rule?.OutputItem?.FirstOrDefault();

            if (trigger != null)
                op.Input = Math.Max(1, trigger.RequiredCount) * capacity;

            if (output != null)
            {
                op.OutputMin = Math.Max(1, output.MinStack) * capacity;
                op.OutputMax = Math.Max(op.OutputMin, Math.Max(1, output.MaxStack) * capacity);
            }

            if (vanilla.AdditionalConsumedItems != null && vanilla.AdditionalConsumedItems.Count > 0)
                op.Fuel = Math.Max(1, vanilla.AdditionalConsumedItems[0].RequiredCount) * capacity;

            return op;
        }
    }
}
