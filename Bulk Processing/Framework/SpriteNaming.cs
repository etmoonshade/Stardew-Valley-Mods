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
