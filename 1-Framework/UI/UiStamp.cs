//-----------------------------------------------------------------------------
// UiStamp.cs
//
// The tilted, see-through rubber stamp. The plate (rounded double border, a rule
// and the first line, worn like real ink) is a high resolution white-on-transparent
// image the game ships; it is tinted here with the theme's colour. The second line
// is drawn in the empty band under the rule with a font, so it can be localised.
// Drawn inside an open SpriteBatch pass; nothing is allocated per frame.
//
// GameEdition.Label names the edition a build ships as (for example "WIFI/LAN" on
// the itch.io build). Null means a normal build: no stamp.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine
{
    /// <summary>Set once at start-up by the game's head project. Null for a normal build.</summary>
    public static class GameEdition
    {
        /// <summary>Names the edition, for example "WIFI/LAN". Null for a normal build, which shows no stamp.</summary>
        public static string Label { get; set; }
    }

    public static class UiStamp
    {
        // Where the localised line sits on the plate, as fractions of its height and width (see Tools/CardGlyphs/make_stamp.py).
        private const float CaptionCentreY = 0.77f;
        private const float CaptionMaxHeight = 0.19f;
        private const float CaptionMaxWidth = 0.70f;

        /// <param name="scale">Screen units per plate pixel, including any fall animation.</param>
        /// <param name="angle">Radians; negative leans up to the right.</param>
        public static void Draw(SpriteBatch sb, Texture2D plate, SpriteFont font, Vector2 centre, float angle, float scale,
            float alpha, string caption, Color colour)
        {
            sb.Draw(plate, centre, null, colour * alpha, angle, new Vector2(plate.Width / 2f, plate.Height / 2f),
                scale, SpriteEffects.None, 0f);

            if (font == null || string.IsNullOrEmpty(caption))
                return;

            Vector2 size = font.MeasureString(caption);
            float fit = Math.Min(plate.Height * CaptionMaxHeight / size.Y, plate.Width * CaptionMaxWidth / size.X);

            // the band's centre, in the plate's own (rotated) frame
            float offset = (CaptionCentreY - 0.5f) * plate.Height * scale;
            Vector2 band = centre + new Vector2(-(float)Math.Sin(angle), (float)Math.Cos(angle)) * offset;
            sb.DrawString(font, caption, band, colour * alpha, angle, size / 2f, fit * scale, SpriteEffects.None, 0f);
        }
    }
}
