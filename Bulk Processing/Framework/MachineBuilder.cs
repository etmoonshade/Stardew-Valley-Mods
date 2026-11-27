using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using StardewModdingAPI;
using StardewValley.GameData;
using StardewValley.GameData.Machines;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Turns one vanilla machine into one bulk machine, by reading its rules and
    /// multiplying every count.
    /// </summary>
    /// <remarks>
    /// This replaces the entire generate-then-verify loop the Content Patcher version
    /// needs. There, a Python script transcribed vanilla's rules into JSON with the counts
    /// multiplied out, and a second script re-read the result and compared it back to
    /// vanilla field by field, because a transcription can go wrong. Here the rules ARE
    /// vanilla's, cloned at runtime from whatever Data/Machines currently says, so a game
    /// update that retunes the furnace is picked up without anyone noticing it happened -
    /// and so is another mod's edit, as long as it ran first.
    ///
    /// The one thing this cannot scale is a rule that calls into C# through OutputMethod,
    /// since the called method decides the output stack itself. One of the fourteen is
    /// built entirely out of those - all six of the vanilla cask's rules call
    /// Cask.OutputCask - and that is exactly why the cask never reaches this class and
    /// has its own builder. Of the rules that DO arrive here, none calls into C#. A
    /// mod-added one could, and the symptom would be a full batch handing back one
    /// operation's worth.
    /// </remarks>
    internal static class MachineBuilder
    {
        /*********
        ** Public methods
        *********/
        /// <summary>Build the bulk version of a machine at one tier.</summary>
        /// <param name="vanilla">The machine being scaled, as Data/Machines currently has it.</param>
        /// <param name="modId">This mod's unique id, used to namespace rule ids.</param>
        /// <param name="capacity">Items per operation, already trimmed to fit a stack.</param>
        /// <param name="preserveQuality">Whether outputs inherit the input's quality.</param>
        /// <param name="speed">A player-facing multiplier; 2 means twice as fast.</param>
        /// <param name="machineName">The machine's name, for the one thing worth logging.</param>
        /// <param name="monitor">Where that goes. May be null.</param>
        /// <remarks>
        /// HasInput and HasOutput are deliberately NOT forced here. They were, on the
        /// grounds that Automate's generic handler needs the machine_input context tag;
        /// both halves of that were wrong. The game sets those tags from the OutputRules
        /// field and these two only FORCE them, which is why all fourteen vanilla bases
        /// leave both false. And Automate's AutomationFactory takes any object with a
        /// Data/Machines entry - neither it nor DataBasedObjectMachine reads either field.
        /// Every machine built here has rules, so the tags arrive on their own.
        /// </remarks>
        public static MachineData Build(MachineData vanilla, string modId, int capacity, bool preserveQuality, float speed, string machineName, IMonitor monitor)
        {
            MachineData machine = Clone(vanilla);

            ScaleAdditionalConsumedItems(machine, capacity);
            ApplySpeed(machine, modId, speed);

            if (machine.OutputRules != null)
            {
                foreach (MachineOutputRule rule in machine.OutputRules)
                {
                    // Before ScaleRule, so the rule still has vanilla's id to name, and
                    // under the same condition that does the removing - see ScaleOutput.
                    if (preserveQuality)
                        ReportDroppedRolls(rule, machineName, monitor);

                    ScaleRule(rule, modId, capacity, preserveQuality);
                }
            }

            return machine;
        }

        /// <summary>
        /// The largest number of items one operation has to be HANDED to run: the input
        /// count, or the fuel count if that is somehow larger.
        /// </summary>
        /// <remarks>
        /// Measured from vanilla's unscaled rules. This is the hard one: the input has to
        /// arrive in a single stack, so floor(stack size / this) is the biggest capacity a
        /// tier can have and still be loadable at all. See StackLimit for the game code
        /// that decides it.
        ///
        /// In the data version this was four hand-trimmed capacity ladders, worked out by
        /// running a Python script over the expanded pack and copying the answers into
        /// content.json as literals. Deriving it means a machine someone else adds is
        /// covered without them knowing the rule exists.
        /// </remarks>
        public static int LoadPerOperation(MachineData vanilla)
        {
            int most = 1;

            if (vanilla.AdditionalConsumedItems != null)
            {
                foreach (MachineItemAdditionalConsumedItems extra in vanilla.AdditionalConsumedItems)
                    most = Math.Max(most, Math.Max(1, extra.RequiredCount));
            }

            if (vanilla.OutputRules != null)
            {
                foreach (MachineOutputRule rule in vanilla.OutputRules)
                {
                    if (rule.Triggers == null)
                        continue;

                    foreach (MachineOutputTriggerRule trigger in rule.Triggers)
                        most = Math.Max(most, Math.Max(1, trigger.RequiredCount));
                }
            }

            return most;
        }

        /// <summary>
        /// The largest number of items one operation PRODUCES.
        /// </summary>
        /// <remarks>
        /// The soft one: surplus above a stack is silently lost rather than refused, so
        /// the player is allowed to lift this ceiling and accept the loss.
        /// </remarks>
        public static int OutputPerOperation(MachineData vanilla)
        {
            int most = 1;

            if (vanilla.OutputRules != null)
            {
                foreach (MachineOutputRule rule in vanilla.OutputRules)
                {
                    if (rule.OutputItem == null)
                        continue;

                    foreach (MachineItemOutput output in rule.OutputItem)
                    {
                        most = Math.Max(most, Math.Max(1, output.MinStack));
                        most = Math.Max(most, Math.Max(1, output.MaxStack));
                    }
                }
            }

            return most;
        }

        /// <summary>A deep copy, so editing ours never reaches vanilla's entry.</summary>
        /// <remarks>
        /// Through JSON because MachineData is a plain data class with no Clone of its own,
        /// and a hand-written copy would silently miss a field the next game version adds -
        /// which is the class of bug this whole approach exists to avoid.
        /// </remarks>
        public static MachineData Clone(MachineData source)
        {
            return JsonConvert.DeserializeObject<MachineData>(JsonConvert.SerializeObject(source));
        }

        /*********
        ** Private methods
        *********/
        private static void ScaleAdditionalConsumedItems(MachineData machine, int capacity)
        {
            if (machine.AdditionalConsumedItems == null)
                return;

            // Vanilla charges the furnace one coal per operation here rather than on the
            // rule, so ten bars should cost ten coal.
            foreach (MachineItemAdditionalConsumedItems extra in machine.AdditionalConsumedItems)
                extra.RequiredCount = Math.Max(1, extra.RequiredCount) * capacity;
        }

        /// <summary>Add the player-facing speed setting as a ready-time modifier.</summary>
        /// <remarks>
        /// A modifier rather than a rewritten MinutesUntilReady, so the untouched figure
        /// stays visible in the data.
        ///
        /// This reaches the dehydrator too, which the comment here used to deny. A rule
        /// with DaysUntilReady is not exempt: Object.OutputMachine turns the day count
        /// into minutes - (minutes from now until 2:00am) + 400 - and then runs THAT
        /// through ApplyQuantityModifiers with these modifiers, in the same line either
        /// kind of rule arrives at. So a dehydrator at speed 16 is ready in an hour rather
        /// than next morning. Measured in game on 2026-11-26 and left as it is: a player
        /// who moves the slider means the dehydrator too.
        /// </remarks>
        private static void ApplySpeed(MachineData machine, string modId, float speed)
        {
            if (speed <= 0f || Math.Abs(speed - 1f) < 0.0001f)
                return;

            machine.ReadyTimeModifierMode = QuantityModifier.QuantityModifierMode.Stack;
            machine.ReadyTimeModifiers ??= new List<QuantityModifier>();
            machine.ReadyTimeModifiers.Add(new QuantityModifier
            {
                Id = modId + "_ProcessingSpeed",
                Modification = QuantityModifier.ModificationType.Multiply,
                Amount = 1f / speed
            });
        }

        private static void ScaleRule(MachineOutputRule rule, string modId, int capacity, bool preserveQuality)
        {
            bool large = IsLargeRule(rule.Id);
            bool size = IsSizeRule(rule.Id);

            if (rule.Triggers != null)
            {
                foreach (MachineOutputTriggerRule trigger in rule.Triggers)
                    trigger.RequiredCount = Math.Max(1, trigger.RequiredCount) * capacity;
            }

            if (rule.OutputItem != null)
            {
                foreach (MachineItemOutput output in rule.OutputItem)
                    ScaleOutput(output, capacity, preserveQuality, large, size);
            }

            rule.Id = modId + "_" + StripDefault(rule.Id);
        }

        private static void ScaleOutput(MachineItemOutput output, int capacity, bool preserveQuality, bool large, bool size)
        {
            int low = output.MinStack > 0 ? output.MinStack : 1;
            int high = output.MaxStack;

            // A large-version rule stops handing back one gold item and starts handing back
            // two at the input's own quality: "large" becomes quantity, and quality is left
            // to mean what it means on every other rule. The golden egg needs no doubling -
            // vanilla already gives three, which is its quantity written down.
            if (large && preserveQuality)
            {
                low *= 2;
                if (high > 0)
                    high *= 2;
            }

            output.MinStack = low * capacity;
            if (high > 0)
                output.MaxStack = high * capacity;

            // Flat output quality is vanilla's way of rewarding a premium input. Where the
            // reward has become quantity instead, the flat quality goes.
            bool flatQuality = output.Quality > 0 && !(size && preserveQuality);

            // A flat quality SUPPRESSES ours. Setting both would leave the game to choose
            // between an inherited quality and a fixed one, and nothing documents which
            // wins. Vanilla's own CopyQuality stays as it is, so turning the setting off
            // can never take away behaviour the base game already has.
            if (!output.CopyQuality && !flatQuality)
                output.CopyQuality = preserveQuality;

            if (!flatQuality)
                output.Quality = -1;

            // The loom's double-stack roll, kept only when quality is not being passed
            // through. Its chances per quality step work out to the same multipliers the
            // quality tiers give, so passing quality through instead is value-neutral and
            // drops the all-or-nothing roll a bulk batch would otherwise make.
            //
            // Written for every rule rather than for the loom by name, because naming it
            // would only move the brittleness: a rule id can be renamed. Across all
            // fourteen vanilla bases the loom's is the only output with a StackModifiers
            // at all, so today this is a one-machine change written generally. If a game
            // update gives another machine a roll, this takes it away too - which is why
            // ReportDroppedRolls says so in the log rather than letting it happen quietly.
            if (preserveQuality)
                output.StackModifiers = null;
        }

        /// <summary>Say in the log that a vanilla stack roll is about to be removed.</summary>
        /// <remarks>
        /// One line per machine and rule, so the expected one is visible and an unexpected
        /// one is a second line rather than silence. As of 1.6.15 exactly one should ever
        /// appear, naming the Loom - see TESTING.
        /// </remarks>
        private static void ReportDroppedRolls(MachineOutputRule rule, string machineName, IMonitor monitor)
        {
            if (monitor == null || rule.OutputItem == null)
                return;

            foreach (MachineItemOutput output in rule.OutputItem)
            {
                if (output.StackModifiers == null || output.StackModifiers.Count == 0)
                    continue;

                monitor.LogOnce(
                    $"{machineName}: dropping the stack roll on rule '{rule.Id}' because quality pass-through replaces it. "
                    + "Expected on the Loom and nowhere else; anywhere else means the game added a roll this mod has not considered.",
                    LogLevel.Debug);
            }
        }

        /// <summary>Whether a rule is vanilla's large-variant pairing, named as such.</summary>
        private static bool IsLargeRule(string ruleId)
        {
            return ruleId != null && ruleId.StartsWith("Default_Large", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Whether a rule's flat quality is really a reward for a bigger input.</summary>
        /// <remarks>
        /// Vanilla hands back a fixed gold item for a large egg, a large milk or a golden
        /// egg. Under quality pass-through a fixed quality would fight the input's own, so
        /// the reward is expressed as quantity and the flat quality goes. Three sizes, one
        /// idea.
        /// </remarks>
        private static bool IsSizeRule(string ruleId)
        {
            return IsLargeRule(ruleId)
                   || string.Equals(ruleId, "Default_GoldenEgg", StringComparison.OrdinalIgnoreCase);
        }

        private static string StripDefault(string ruleId)
        {
            if (string.IsNullOrEmpty(ruleId))
                return "Default";

            return ruleId.StartsWith("Default_", StringComparison.Ordinal)
                ? ruleId.Substring("Default_".Length)
                : ruleId;
        }
    }
}
