using System.Collections.Generic;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// How a sprite file is named: "&lt;Tier&gt; &lt;Machine&gt;.png", and the second frame
    /// beside it.
    /// </summary>
    /// <remarks>
    /// Its own file, with no reference to SMAPI or the game, so tools/validate can compile
    /// it rather than keep a second copy of the same rule. The suffix list was about to be
    /// written out twice - once here and once in the validator - which is exactly the drift
    /// that has already been found three times in this repo.
    ///
    /// Two spellings for the second frame because a machine can show it while WORKING or
    /// once it is READY, and both are the same thing to the game: index 1 of a two-frame
    /// texture. The files are named for what they mean.
    /// </remarks>
    internal static class SpriteNaming
    {
        /// <summary>Suffixes for the second animation frame, in the order they are tried.</summary>
        public static readonly string[] SecondFrameSuffixes = { " (working)", " (ready)" };

        /// <summary>The name a machine's sprites are filed under.</summary>
        /// <remarks>
        /// Normally the machine's own <see cref="MachineDefinition.Name"/>, which is the
        /// whole rule an art pack author needs: thirteen of the fourteen always matched it
        /// and the fourteenth stopped being an exception on 2026-11-28.
        ///
        /// Here rather than written out at each call site, which is what it was until the
        /// preserves jar's override was dropped. Three copies of "SpriteName ?? Name ?? Id"
        /// agreed only by luck, and with nothing in this pack setting SpriteName any more,
        /// a copy that quietly lost its first term would have passed every check. The
        /// fall-through to <see cref="MachineDefinition.Id"/> is for a content pack that
        /// names neither.
        ///
        /// A BLANK falls through, where the three copies used plain ?? and only a null
        /// did. That matches DefinitionMerger.Pick, which has always read "" as unset, so
        /// a pack writing "SpriteName": "" got a field the merger ignored and a filename
        /// of "Copper .png" - disagreeing with itself about the same empty string.
        /// </remarks>
        public static string NameFor(MachineDefinition definition)
        {
            if (definition == null)
                return null;

            if (!string.IsNullOrWhiteSpace(definition.SpriteName))
                return definition.SpriteName;

            return !string.IsNullOrWhiteSpace(definition.Name)
                ? definition.Name
                : definition.Id;
        }

        /// <summary>The first frame's filename, with no folder.</summary>
        public static string BaseFile(string tierKey, string spriteName)
        {
            return tierKey + " " + spriteName + ".png";
        }

        /// <summary>Every filename that would serve as the second frame, most-preferred first.</summary>
        public static IEnumerable<string> SecondFrameFiles(string tierKey, string spriteName)
        {
            foreach (string suffix in SecondFrameSuffixes)
                yield return tierKey + " " + spriteName + suffix + ".png";
        }
    }
}
