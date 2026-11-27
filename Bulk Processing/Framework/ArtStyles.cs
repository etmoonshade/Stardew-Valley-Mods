using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// The art styles available for a machine, discovered from the folders on disk.
    /// </summary>
    /// <remarks>
    /// A style is a folder under assets/, holding PNGs named "&lt;Tier&gt; &lt;Machine&gt;.png"
    /// - "Copper Wood Chipper.png". Nothing lists them, so adding a style is adding a
    /// folder, and a style only offers the machines it actually has sprites for.
    ///
    /// Content packs are scanned too, so somebody else's retexture appears in the dropdown
    /// without this mod knowing it exists. The Content Patcher version cannot do either
    /// half of that: its art dropdowns are hand-written ConfigSchema entries with the valid
    /// values typed out, and its sprites are 14 Load patches each naming one path, guarded
    /// by a HasFile condition.
    /// </remarks>
    internal sealed class ArtStyles
    {
        /*********
        ** Fields
        *********/
        /// <summary>The style used when the config names none. It is an ordinary folder,
        /// holding this pack's own artwork.</summary>
        public const string Default = "Stock";

        /// <summary>Each style, and the sources offering art for it, in load order.</summary>
        private readonly Dictionary<string, List<ArtSource>> Styles =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly IMonitor Monitor;

        /*********
        ** Public methods
        *********/
        public ArtStyles(IModHelper helper, IMonitor monitor)
        {
            this.Monitor = monitor;

            this.Scan(new ArtSource(helper.DirectoryPath, "Bulk Processing", helper.ModContent));

            foreach (IContentPack pack in helper.ContentPacks.GetOwned())
                this.Scan(new ArtSource(pack.DirectoryPath, pack.Manifest.Name, pack.ModContent));
        }

        /// <summary>Every style that has at least one sprite for this machine.</summary>
        /// <remarks>
        /// Filtered per machine rather than being one shared set, so the menu never offers
        /// a style that has nothing for the machine in front of the player. A machine with
        /// no alternatives comes back with just the default, and the config menu uses that
        /// as its cue to leave the machine out of the appearance page altogether.
        /// </remarks>
        public IReadOnlyList<string> NamesFor(string spriteName)
        {
            var names = new List<string>();

            foreach (string style in this.Styles.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
            {
                if (Tiers.All.Any(tier => this.FindBase(style, tier, spriteName) != null))
                    names.Add(style);
            }

            if (!names.Contains(Default, StringComparer.OrdinalIgnoreCase))
                names.Insert(0, Default);

            return names;
        }

        /// <summary>Whether there is any sprite for this machine at this tier.</summary>
        /// <remarks>Answers for the style that will actually be used, after falling back.</remarks>
        public bool Has(string style, Tier tier, string spriteName)
        {
            return this.ResolveStyle(style, tier, spriteName) != null;
        }

        /// <summary>Whether a second animation frame exists, in the style that will be used.</summary>
        /// <remarks>
        /// Asked so a MISSING second frame can be reported. <see cref="Load"/> repeats the
        /// first frame when there is none, which is right for a machine that never draws
        /// index 1 and silently wrong for one that does: the machine then looks identical
        /// working and idle. Deleting a "(working)" file used to produce exactly that with
        /// nothing in the log, which is how it was found.
        /// </remarks>
        public bool HasSecondFrame(string style, Tier tier, string spriteName)
        {
            string resolved = this.ResolveStyle(style, tier, spriteName);
            return resolved != null && this.FindSecond(resolved, tier, spriteName) != null;
        }

        /// <summary>
        /// The style a machine will actually be drawn in: the one asked for, or the
        /// default, or none.
        /// </summary>
        /// <remarks>
        /// The fallback to the default style matters because the config outlives the
        /// artwork. Only machines with alternatives get a dropdown, so a player who picks
        /// a style and later removes that art pack has a setting they can no longer see or
        /// change - and without this they would silently get the game's own sprite rather
        /// than this pack's. Falling back one step means removing an art pack returns the
        /// machine to Stock, which is what anyone would expect.
        /// </remarks>
        private string ResolveStyle(string style, Tier tier, string spriteName)
        {
            if (this.FindBase(style, tier, spriteName) != null)
                return style;

            if (!string.Equals(style, Default, StringComparison.OrdinalIgnoreCase)
                && this.FindBase(Default, tier, spriteName) != null)
            {
                return Default;
            }

            return null;
        }

        /// <summary>
        /// The two-frame texture for one machine at one tier, or null if the style has no
        /// sprite for it.
        /// </summary>
        /// <remarks>
        /// The game draws index 1 while a machine works or once it is ready, so the texture
        /// has to be two frames tall whether or not the style drew a second one. Where
        /// there is no "(working)" or "(ready)" file the first frame is repeated, which is
        /// what the data version achieves with a third EditImage patch and a negated
        /// HasFile condition.
        /// </remarks>
        public Texture2D Load(string style, Tier tier, string spriteName)
        {
            // Resolved once, so both frames come from the SAME style. Looking them up
            // independently would let a fallback mix one style's idle frame with another's
            // working frame.
            string resolved = this.ResolveStyle(style, tier, spriteName);
            if (resolved == null)
                return null;

            Located baseFrame = this.FindBase(resolved, tier, spriteName);
            if (baseFrame == null)
                return null;

            // Falling back used to be silent, which made a half-covered art pack look
            // like a working one: the player gets a sprite, just not the one they chose.
            // Anything that reads as missing art should say so.
            if (!string.Equals(resolved, style, StringComparison.OrdinalIgnoreCase))
            {
                this.Monitor.LogOnce(
                    $"The '{style}' art style has nothing for {tier.Key} {spriteName}, so it is wearing {resolved} instead. "
                    + $"Expected assets/{style}/{SpriteNaming.BaseFile(tier.Key, spriteName)}.",
                    LogLevel.Warn);
            }

            try
            {
                Texture2D first = baseFrame.Source.Content.Load<Texture2D>(baseFrame.RelativePath);
                Located secondFrame = this.FindSecond(resolved, tier, spriteName);
                Texture2D second = secondFrame != null
                    ? secondFrame.Source.Content.Load<Texture2D>(secondFrame.RelativePath)
                    : first;

                // Stack left-aligns a narrower frame rather than stretching it, so a
                // mismatch is visible but not obviously a file problem. Name the file.
                if (secondFrame != null && (second.Width != first.Width || second.Height != first.Height))
                {
                    this.Monitor.LogOnce(
                        $"'{secondFrame.RelativePath}' is {second.Width}x{second.Height} but the frame above it is "
                        + $"{first.Width}x{first.Height}. The smaller one is left-aligned and the rest left transparent "
                        + "rather than stretched, so the machine will look wrong in one half.",
                        LogLevel.Warn);
                }

                return Stack(first, second);
            }
            catch (Exception ex)
            {
                this.Monitor.Log($"Could not load '{baseFrame.RelativePath}' from {baseFrame.Source.Label}: {ex.Message}", LogLevel.Error);
                return null;
            }
        }

        /*********
        ** Private methods
        *********/
        /// <summary>Put the second frame below the first, as one texture.</summary>
        private static Texture2D Stack(Texture2D first, Texture2D second)
        {
            int width = Math.Max(first.Width, second.Width);
            int height = first.Height + second.Height;

            var combined = new Texture2D(first.GraphicsDevice, width, height);

            CopyInto(combined, first, 0, width);
            CopyInto(combined, second, first.Height, width);

            return combined;
        }

        private static void CopyInto(Texture2D target, Texture2D source, int top, int width)
        {
            var pixels = new Microsoft.Xna.Framework.Color[source.Width * source.Height];
            source.GetData(pixels);

            // A narrower frame is left-aligned and the rest stays transparent, rather than
            // being stretched. Nothing in the pack is narrower; this is so that a content
            // pack's odd-sized sprite fails visibly in one place instead of distorting.
            for (int row = 0; row < source.Height; row++)
            {
                var line = new Microsoft.Xna.Framework.Color[source.Width];
                Array.Copy(pixels, row * source.Width, line, 0, source.Width);

                target.SetData(
                    0,
                    new Microsoft.Xna.Framework.Rectangle(0, top + row, source.Width, 1),
                    line,
                    0,
                    source.Width);
            }
        }

        /// <summary>Record every style folder one source offers.</summary>
        private void Scan(ArtSource source)
        {
            string root = Path.Combine(source.DirectoryPath, "assets");
            if (!Directory.Exists(root))
                return;

            foreach (string folder in Directory.EnumerateDirectories(root))
            {
                string style = Path.GetFileName(folder);
                if (string.IsNullOrWhiteSpace(style))
                    continue;

                if (!this.Styles.TryGetValue(style, out List<ArtSource> sources))
                    this.Styles[style] = sources = new List<ArtSource>();

                sources.Add(source);
            }
        }

        private Located FindBase(string style, Tier tier, string spriteName)
        {
            return this.Find(style, SpriteNaming.BaseFile(tier.Key, spriteName));
        }

        private Located FindSecond(string style, Tier tier, string spriteName)
        {
            foreach (string file in SpriteNaming.SecondFrameFiles(tier.Key, spriteName))
            {
                Located found = this.Find(style, file);
                if (found != null)
                    return found;
            }

            return null;
        }

        /// <summary>
        /// Find the first source offering a file in this style.
        /// </summary>
        /// <remarks>
        /// First wins, and this mod is scanned first, so a content pack adds styles rather
        /// than overriding the ones shipped here. That is the conservative choice: a pack
        /// that wants to replace a sprite can name its style something else and the player
        /// picks it, which is visible, where a silent override is not.
        /// </remarks>
        private Located Find(string style, string fileName)
        {
            if (string.IsNullOrWhiteSpace(style) || !this.Styles.TryGetValue(style, out List<ArtSource> sources))
                return null;

            foreach (ArtSource source in sources)
            {
                string relative = Path.Combine("assets", style, fileName);
                if (File.Exists(Path.Combine(source.DirectoryPath, relative)))
                    return new Located(source, relative);
            }

            return null;
        }

        /*********
        ** Nested types
        *********/
        /// <summary>One folder art is read from.</summary>
        private sealed class ArtSource
        {
            public string DirectoryPath { get; }
            public string Label { get; }
            public IModContentHelper Content { get; }

            public ArtSource(string directoryPath, string label, IModContentHelper content)
            {
                this.DirectoryPath = directoryPath;
                this.Label = label;
                this.Content = content;
            }
        }

        /// <summary>A sprite that was found, and where.</summary>
        private sealed class Located
        {
            public ArtSource Source { get; }
            public string RelativePath { get; }

            public Located(ArtSource source, string relativePath)
            {
                this.Source = source;
                this.RelativePath = relativePath;
            }
        }
    }
}
