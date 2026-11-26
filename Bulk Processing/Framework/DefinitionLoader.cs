using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// Finds every machine definition, from this mod and from anyone else's content pack,
    /// and merges them.
    /// </summary>
    /// <remarks>
    /// This is the piece the Content Patcher version could not have. There, content.json
    /// had to name each include by hand - 67 Include entries, four per machine kind plus
    /// seven duplicates to express a second capacity ladder - because a content pack cannot
    /// enumerate a folder. Here the folder IS the list: drop a .json in machines/ and it
    /// loads.
    ///
    /// Two sources are read, in this order:
    ///
    ///   1. machines/*.json inside this mod
    ///   2. machines/*.json inside every content pack declaring
    ///      "ContentPackFor": { "UniqueID": "Epsilon.BulkProcessing" }
    ///
    /// Content packs are read in whatever order SMAPI hands them over, which follows their
    /// dependencies, so a pack that needs to come after another should say so in its
    /// manifest the normal way.
    /// </remarks>
    internal sealed class DefinitionLoader
    {
        /*********
        ** Fields
        *********/
        private readonly IModHelper Helper;
        private readonly IMonitor Monitor;

        /// <summary>The folder each source is searched for, relative to its own root.</summary>
        private const string Folder = "machines";

        /*********
        ** Public methods
        *********/
        public DefinitionLoader(IModHelper helper, IMonitor monitor)
        {
            this.Helper = helper;
            this.Monitor = monitor;
        }

        /// <summary>Load and merge every definition, in load order.</summary>
        /// <returns>Definitions keyed by id, in the order they were first seen.</returns>
        public Dictionary<string, MachineDefinition> Load()
        {
            var merged = new Dictionary<string, MachineDefinition>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();

            // Reported per source at the end rather than per machine as it happens. Fifteen
            // lines on every startup is noise, and worse, it was at TRACE - which meant
            // reading it needed SMAPI's verbose logging, and that is all-or-nothing per mod.
            bool first = true;

            foreach (var source in this.GetSources())
            {
                var added = new List<string>();
                var extended = new List<string>();

                foreach (MachineDefinition definition in this.ReadFolder(source))
                {
                    if (string.IsNullOrWhiteSpace(definition.Id))
                    {
                        this.Monitor.Log($"{source.Label}: skipped a definition with no Id.", LogLevel.Warn);
                        continue;
                    }

                    if (merged.TryGetValue(definition.Id, out MachineDefinition existing))
                    {
                        DefinitionMerger.Overlay(existing, definition);
                        extended.Add(definition.Id);
                    }
                    else
                    {
                        merged[definition.Id] = definition;
                        order.Add(definition.Id);
                        added.Add(definition.Id);
                    }
                }

                this.Report(source.Label, added, extended, isThisMod: first);
                first = false;
            }

            // Validation happens after merging, not per file, because a content pack is
            // allowed to supply a definition that is incomplete on its own - that is what
            // "extend the cask with one more product" looks like on disk.
            var valid = new Dictionary<string, MachineDefinition>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in order)
            {
                MachineDefinition definition = merged[id];
                string error = DefinitionValidator.Validate(definition);
                if (error != null)
                {
                    this.Monitor.Log($"Ignored machine '{id}': {error}", LogLevel.Error);
                    continue;
                }
                valid[id] = definition;
            }

            if (valid.Count != merged.Count)
                this.Monitor.Log($"{merged.Count - valid.Count} of {merged.Count} machines were ignored; see the errors above.", LogLevel.Warn);

            return valid;
        }

        /// <summary>Say in one line what a source contributed.</summary>
        /// <remarks>
        /// At DEBUG, so it appears without SMAPI's verbose logging being switched on. A
        /// player sending a log should not have to enable anything to show which machines
        /// loaded and where they came from, since that is the first question about a mod
        /// whose content is partly other people's.
        /// </remarks>
        private void Report(string label, List<string> added, List<string> extended, bool isThisMod)
        {
            if (added.Count == 0 && extended.Count == 0)
            {
                // Silent for a content pack with no machines folder, which is normal for a
                // pack that only ships artwork.
                return;
            }

            var parts = new List<string>();
            if (added.Count > 0)
                parts.Add($"{added.Count} machine{(added.Count == 1 ? "" : "s")}: {string.Join(", ", added)}");
            if (extended.Count > 0)
                parts.Add($"extended {string.Join(", ", extended)}");

            string summary = string.Join("; ", parts);

            this.Monitor.Log(
                isThisMod ? $"Loaded {summary}." : $"{label} added {summary}.",
                LogLevel.Debug);
        }

        /*********
        ** Private methods
        *********/
        /// <summary>This mod, then every content pack registered for it.</summary>
        /// <remarks>
        /// Each source carries its own reader, because a content pack's files are read
        /// through the pack rather than through this mod's helper - Helper.Data resolves
        /// relative paths against OUR folder, so using it for a pack would silently read
        /// the wrong file or none at all.
        /// </remarks>
        private IEnumerable<DefinitionSource> GetSources()
        {
            yield return new DefinitionSource(
                this.Helper.DirectoryPath,
                "Bulk Processing",
                relativePath => this.Helper.Data.ReadJsonFile<DefinitionFile>(relativePath),
                this.Helper.Translation);

            foreach (IContentPack pack in this.Helper.ContentPacks.GetOwned())
            {
                IContentPack captured = pack;
                yield return new DefinitionSource(
                    captured.DirectoryPath,
                    $"{captured.Manifest.Name} {captured.Manifest.Version}",
                    relativePath => captured.ReadJsonFile<DefinitionFile>(relativePath),
                    captured.Translation);
            }
        }

        /// <summary>Read every .json in one source's machines folder.</summary>
        private IEnumerable<MachineDefinition> ReadFolder(DefinitionSource source)
        {
            string folder = Path.Combine(source.DirectoryPath, Folder);
            if (!Directory.Exists(folder))
                yield break;

            foreach (string path in Directory.EnumerateFiles(folder, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                DefinitionFile file;
                try
                {
                    file = source.Read(Path.Combine(Folder, Path.GetFileName(path)));
                }
                catch (Exception ex)
                {
                    // One unreadable file must not take the rest of the pack down with it.
                    this.Monitor.Log($"{source.Label}: could not read '{Path.GetFileName(path)}': {ex.Message}", LogLevel.Error);
                    continue;
                }

                if (file?.Machines == null)
                {
                    this.Monitor.Log($"{source.Label}: '{Path.GetFileName(path)}' has no Machines array.", LogLevel.Warn);
                    continue;
                }

                foreach (MachineDefinition definition in file.Machines)
                {
                    if (definition == null)
                        continue;

                    definition.Translations = source.Translations;
                    definition.SourceLabel = source.Label;
                    yield return definition;
                }
            }
        }

        /*********
        ** Nested types
        *********/
        /// <summary>One folder definitions are read from.</summary>
        private readonly struct DefinitionSource
        {
            public readonly string DirectoryPath;
            public readonly string Label;
            public readonly Func<string, DefinitionFile> Read;
            public readonly ITranslationHelper Translations;

            public DefinitionSource(string directoryPath, string label, Func<string, DefinitionFile> read, ITranslationHelper translations)
            {
                this.DirectoryPath = directoryPath;
                this.Label = label;
                this.Read = read;
                this.Translations = translations;
            }
        }

        /// <summary>The shape of one file in the machines folder.</summary>
        internal sealed class DefinitionFile
        {
            /// <summary>A format number, so a later breaking change can be detected rather
            /// than guessed at.</summary>
            public string Format { get; set; }

            public List<MachineDefinition> Machines { get; set; }
        }
    }
}
