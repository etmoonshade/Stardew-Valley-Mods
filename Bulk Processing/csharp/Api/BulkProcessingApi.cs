using System;
using System.Collections.Generic;
using System.Linq;
using BulkProcessing.Framework;

namespace BulkProcessing
{
    /// <summary>What another C# mod can do with this one.</summary>
    /// <remarks>
    /// Deliberately small. The intended way to add a machine or a cask product is a JSON
    /// file in a content pack, which needs no code and no dependency on this assembly.
    /// This covers the two cases a file cannot: asking what is loaded, and registering
    /// something whose shape is computed at runtime.
    /// </remarks>
    public interface IBulkProcessingApi
    {
        /// <summary>The ids of every machine kind currently loaded.</summary>
        IEnumerable<string> GetMachineIds();

        /// <summary>The ids of every product a given machine will age.</summary>
        IEnumerable<string> GetAgingProductIds(string machineId);

        /// <summary>
        /// Add a product to an aging machine.
        /// </summary>
        /// <param name="machineId">The machine to extend, e.g. "Cask".</param>
        /// <param name="productId">A short stable key; the config toggle hangs off it.</param>
        /// <param name="inputItemId">The qualified item id accepted, e.g. "(O)348".</param>
        /// <param name="daysPerStep">Days to climb one quality step. The last step doubles.</param>
        /// <returns>Whether it was added; false if the machine is unknown or the id is taken.</returns>
        /// <remarks>Call during your Entry, before the first save loads.</remarks>
        bool AddAgingProduct(string machineId, string productId, string inputItemId, double daysPerStep);
    }

    /// <inheritdoc />
    /// <remarks>
    /// PUBLIC, and it has to be. SMAPI builds its proxy from the instance's own type, not
    /// from the interface it implements, so an internal class here means every other mod
    /// gets nothing - with a warning on startup and no other symptom:
    ///
    ///   "Bulk Processing provides an API instance with a non-public type. This isn't
    ///    currently supported, so the API won't be available to other mods."
    ///
    /// The constructor stays internal, because its parameters are internal types and a
    /// public signature cannot name those. That also keeps the class un-constructable
    /// from outside, which is what we want: there should only ever be the one instance
    /// ModEntry hands over.
    /// </remarks>
    public sealed class BulkProcessingApi : IBulkProcessingApi
    {
        private readonly Dictionary<string, MachineDefinition> Definitions;
        private readonly Action Invalidate;

        internal BulkProcessingApi(Dictionary<string, MachineDefinition> definitions, Action invalidate)
        {
            this.Definitions = definitions;
            this.Invalidate = invalidate;
        }

        public IEnumerable<string> GetMachineIds()
        {
            return this.Definitions.Keys.ToArray();
        }

        public IEnumerable<string> GetAgingProductIds(string machineId)
        {
            if (machineId == null || !this.Definitions.TryGetValue(machineId, out MachineDefinition definition))
                return Array.Empty<string>();

            return definition.Aging?.Products?.Select(product => product.Id).ToArray()
                   ?? Array.Empty<string>();
        }

        public bool AddAgingProduct(string machineId, string productId, string inputItemId, double daysPerStep)
        {
            if (string.IsNullOrWhiteSpace(machineId)
                || string.IsNullOrWhiteSpace(productId)
                || string.IsNullOrWhiteSpace(inputItemId)
                || daysPerStep <= 0)
            {
                return false;
            }

            if (!this.Definitions.TryGetValue(machineId, out MachineDefinition definition) || definition.Aging == null)
                return false;

            definition.Aging.Products ??= new List<AgingProduct>();
            if (definition.Aging.Products.Any(p => string.Equals(p.Id, productId, StringComparison.OrdinalIgnoreCase)))
                return false;

            definition.Aging.Products.Add(new AgingProduct
            {
                Id = productId,
                Input = inputItemId,
                DaysPerStep = daysPerStep,
                EnabledByDefault = true,
                Notes = "Added through the API."
            });

            this.Invalidate();
            return true;
        }
    }
}
