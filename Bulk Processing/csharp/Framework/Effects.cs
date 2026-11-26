using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley.GameData;
using StardewValley.GameData.Machines;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// The bubbles that mark a machine as a bulk one.
    /// </summary>
    /// <remarks>
    /// Added on top of whatever vanilla's entry already does, not instead of it, which is a
    /// deliberate difference from the Content Patcher version. That one writes a fresh
    /// machine entry and so has to restate the presentation, with the result that a bulk
    /// furnace loses the furnace's own fire. Cloning keeps it and adds to it.
    /// </remarks>
    internal static class Effects
    {
        /// <summary>The animation sheet and frame vanilla uses for rising bubbles.</summary>
        private const string Sheet = "TileSheets\\animations";

        public static void AddBubbles(MachineData machine, string modId, string color)
        {
            if (string.IsNullOrWhiteSpace(color))
                return;

            machine.LoadEffects ??= new List<MachineEffects>();
            machine.LoadEffects.Add(new MachineEffects
            {
                Id = modId + "_Load",
                Sounds = new List<MachineSoundData> { new MachineSoundData { Id = "Ship" } },
                ShakeDuration = 100,
                TemporarySprites = new List<TemporaryAnimatedSpriteDefinition>
                {
                    Bubbles(modId + "_Bubbles", color)
                }
            });

            machine.WorkingEffects ??= new List<MachineEffects>();
            machine.WorkingEffects.Add(new MachineEffects
            {
                Id = modId + "_Working",
                Interval = 100,
                TemporarySprites = new List<TemporaryAnimatedSpriteDefinition>
                {
                    Bubbles(modId + "_WorkingBubbles", color)
                }
            });

            machine.WobbleWhileWorking = true;
            if (machine.WorkingEffectChance <= 0f)
                machine.WorkingEffectChance = 0.33f;
        }

        private static TemporaryAnimatedSpriteDefinition Bubbles(string id, string color)
        {
            return new TemporaryAnimatedSpriteDefinition
            {
                Id = id,
                Texture = Sheet,
                SourceRect = new Rectangle(256, 1856, 64, 128),
                PositionOffset = new Vector2(0, -32),
                Interval = 80,
                Frames = 6,
                Loops = 999999,
                AlphaFade = 0.005f,
                Scale = 0.25f,
                Color = color
            };
        }
    }
}
