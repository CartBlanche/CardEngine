//-----------------------------------------------------------------------------
// CardFaceLayout.cs
//
// Where the rank and the suit sit on a composed card face. Fractions of the
// card, so the same layout works at any texture size. Pure arithmetic with no
// graphics device, so it is unit tested.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;

namespace CardEngine
{
    /// <summary>
    /// A big rank in the top-left corner and one large suit centred below it, the layout used by
    /// Royal Flush Rush. All values are fractions of the card (0 to 1).
    /// </summary>
    /// <param name="RankX">Left edge of the rank, from the card's left.</param>
    /// <param name="RankY">Top edge of the rank frame, from the card's top.</param>
    /// <param name="RankHeight">Height of the rank frame (cap height plus room for descenders such as the tail of a Q), from the card's height. Rank glyphs share one baseline, so every rank is drawn at this height.</param>
    /// <param name="SuitCenterX">Horizontal centre of the suit.</param>
    /// <param name="SuitCenterY">Vertical centre of the suit.</param>
    /// <param name="SuitWidth">Width and height of the (square) suit box, from the card's width.</param>
    public readonly record struct CardFaceLayout(
        float RankX, float RankY, float RankHeight,
        float SuitCenterX, float SuitCenterY, float SuitWidth)
    {
        /// <summary>The layout the default glyph set was drawn for.</summary>
        public static CardFaceLayout Default { get; } = new CardFaceLayout(0.09f, 0.045f, 0.285f, 0.5f, 0.64f, 0.62f);

        /// <summary>The rectangle for a rank glyph of the given pixel size; the width follows the glyph's aspect ratio.</summary>
        public Rectangle RankRect(int cardWidth, int cardHeight, int glyphWidth, int glyphHeight)
        {
            if (glyphHeight <= 0) throw new ArgumentOutOfRangeException(nameof(glyphHeight));
            int height = (int)MathF.Round(cardHeight * RankHeight);
            int width = (int)MathF.Round(glyphWidth * height / (float)glyphHeight);
            return new Rectangle(
                (int)MathF.Round(cardWidth * RankX),
                (int)MathF.Round(cardHeight * RankY),
                width, height);
        }

        /// <summary>The square rectangle for the suit glyph.</summary>
        public Rectangle SuitRect(int cardWidth, int cardHeight)
        {
            int size = (int)MathF.Round(cardWidth * SuitWidth);
            return new Rectangle(
                (int)MathF.Round(cardWidth * SuitCenterX - size / 2f),
                (int)MathF.Round(cardHeight * SuitCenterY - size / 2f),
                size, size);
        }
    }

    /// <summary>The colours a composed face is drawn with. The glyph textures are white, so a theme recolours them without new art.</summary>
    public readonly record struct CardFaceStyle(Color Paper, Color RedInk, Color BlackInk)
    {
        public static CardFaceStyle Default { get; } = new CardFaceStyle(
            Paper: Color.White,
            RedInk: new Color(0xC4, 0x16, 0x3D),
            BlackInk: new Color(0x14, 0x16, 0x1F));
    }
}
