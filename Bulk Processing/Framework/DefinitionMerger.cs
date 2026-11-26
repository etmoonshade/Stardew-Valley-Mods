using System;
using System.Collections.Generic;
using System.Linq;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Combines two definitions sharing an id, so a content pack can extend a machine
    /// rather than replace it.
    /// </summary>
    /// <remarks>
    /// One rule, applied to every field, so it can be explained in a sentence: a value that
    /// is present replaces, a collection is added to. That means a pack adding a cask
    /// product writes only the product, a pack retuning the capacity ladder writes only the
    /// ladder, and neither has to restate anything it does not care about.
    ///
    /// The deliberate omission is removal. There is no "RemoveProducts", because a player
    /// who wants a product off has a config toggle for it, and a pack that disagrees with
    /// a default should say so in its own terms rather than by deleting someone else's
    /// entry. If that turns out to be needed it is easy to add; taking it away later is not.
    /// </remarks>
    internal static class DefinitionMerger
    {
        /// <summary>Apply <paramref name="incoming"/> on top of <paramref name="target"/>.</summary>
        public static void Overlay(MachineDefinition target, MachineDefinition incoming)
        {
            if (target == null || incoming == null)
                return;

            // Replaced when present.
            target.Name = Pick(incoming.Name, target.Name);
            target.DeriveFrom = Pick(incoming.DeriveFrom, target.DeriveFrom);
            target.SpriteName = Pick(incoming.SpriteName, target.SpriteName);
            target.Notes = Pick(incoming.Notes, target.Notes);
            target.Vendor = incoming.Vendor ?? target.Vendor;
            target.FlatPrice = incoming.FlatPrice ?? target.FlatPrice;

            target.BubbleColor = Pick(incoming.BubbleColor, target.BubbleColor);

            // Merged per key: a pack retuning one tier leaves the others alone.
            target.Capacity = MergeMap(target.Capacity, incoming.Capacity);
            target.CapacityWhenClamped = MergeMap(target.CapacityWhenClamped, incoming.CapacityWhenClamped);
            target.Recipe = MergeMap(target.Recipe, incoming.Recipe);
            target.DescriptionTokens = MergeMap(target.DescriptionTokens, incoming.DescriptionTokens);

            OverlayAging(target, incoming);
        }

        /*********
        ** Private methods
        *********/
        private static void OverlayAging(MachineDefinition target, MachineDefinition incoming)
        {
            if (incoming.Aging == null)
                return;

            if (target.Aging == null)
            {
                target.Aging = incoming.Aging;
                return;
            }

            // InheritVanilla is a bool and so cannot say "unset". A pack that wants it off
            // has to be the one defining the machine; an extending pack cannot switch it,
            // which is the safer way round - a third party should not be able to delete
            // the six products everyone expects.
            target.Aging.Products = AppendProducts(target.Aging.Products, incoming.Aging.Products);
        }

        private static string Pick(string incoming, string current)
        {
            return string.IsNullOrWhiteSpace(incoming) ? current : incoming;
        }

        private static Dictionary<string, TValue> MergeMap<TValue>(Dictionary<string, TValue> current, Dictionary<string, TValue> incoming)
        {
            if (incoming == null)
                return current;
            if (current == null)
                return incoming;

            var merged = new Dictionary<string, TValue>(current, StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, TValue> pair in incoming)
                merged[pair.Key] = pair.Value;
            return merged;
        }

        /// <summary>Append products, with a later entry of the same id replacing an earlier
        /// one in place so load order stays predictable.</summary>
        private static List<AgingProduct> AppendProducts(List<AgingProduct> current, List<AgingProduct> incoming)
        {
            if (incoming == null)
                return current;

            var merged = new List<AgingProduct>(current ?? new List<AgingProduct>());
            foreach (AgingProduct product in incoming)
            {
                if (product?.Id == null)
                    continue;

                int at = merged.FindIndex(p => string.Equals(p.Id, product.Id, StringComparison.OrdinalIgnoreCase));
                if (at >= 0)
                    merged[at] = product;
                else
                    merged.Add(product);
            }
            return merged;
        }
    }

    /// <summary>Rejects a definition that cannot produce a working machine.</summary>
    /// <remarks>
    /// This runs after merging, and a failure drops that one machine with a log line rather
    /// than throwing. A bad third-party pack should cost its own machine, not everyone's.
    /// </remarks>
    internal static class DefinitionValidator
    {
        /// <summary>The problem with a definition, or null if there is none.</summary>
        public static string Validate(MachineDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(definition.Id))
                return "no Id.";

            if (string.IsNullOrWhiteSpace(definition.DeriveFrom))
                return "no DeriveFrom, so there is no vanilla machine to scale.";

            foreach (Dictionary<string, int> ladder in new[] { definition.Capacity, definition.CapacityWhenClamped })
            {
                if (ladder == null)
                    continue;

                foreach (KeyValuePair<string, int> pair in ladder)
                {
                    if (!Tiers.IsKnown(pair.Key))
                        return $"capacity names an unknown tier '{pair.Key}'.";
                    if (pair.Value < 1)
                        return $"capacity for {pair.Key} is {pair.Value}, which cannot be less than 1.";
                }
            }

            if (definition.Recipe != null && definition.Recipe.Any(pair => pair.Value < 1))
                return "a recipe ingredient asks for less than one item per unit of capacity.";

            if (definition.Aging?.Products != null)
            {
                foreach (AgingProduct product in definition.Aging.Products)
                {
                    if (string.IsNullOrWhiteSpace(product?.Id))
                        return "an aging product has no Id.";
                    if (string.IsNullOrWhiteSpace(product.Input) && string.IsNullOrWhiteSpace(product.InputTag))
                        return $"aging product '{product.Id}' has neither Input nor InputTag.";
                    if (product.DaysPerStep <= 0)
                        return $"aging product '{product.Id}' has DaysPerStep {product.DaysPerStep}.";
                }
            }

            return null;
        }
    }
}
