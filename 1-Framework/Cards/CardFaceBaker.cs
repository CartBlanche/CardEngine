//-----------------------------------------------------------------------------
// CardFaceBaker.cs
//
// Draws a card face from its glyphs into an ordinary Texture2D. Baking once at
// load time means everything that already draws a face texture (deal, flip,
// shuffle animations) keeps working unchanged, and a face costs one sprite per
// draw, not three. Main thread only: it uses the GraphicsDevice.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine
{
    public static class CardFaceBaker
    {
        /// <summary>
        /// Draws one face. The caller owns (and must dispose) the returned texture.
        /// The size should match the card back so flips and scaling treat both sides alike.
        /// </summary>
        public static Texture2D Bake(GraphicsDevice device, SpriteBatch batch, CardGlyphSet glyphs,
            CardSuit suit, CardValue value, int width, int height, CardFaceLayout layout, CardFaceStyle style)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            if (glyphs == null) throw new ArgumentNullException(nameof(glyphs));

            Texture2D rank = glyphs.GetRank(value);
            Texture2D suitGlyph = glyphs.GetSuit(suit);
            if (rank == null || suitGlyph == null)
                throw new ArgumentException("Only the standard suits and ranks A to K can be composed; jokers keep their own texture.");

            Color ink = suit == CardSuit.Heart || suit == CardSuit.Diamond ? style.RedInk : style.BlackInk;

            RenderTargetBinding[] previous = device.GetRenderTargets();
            using (var target = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None))
            {
                device.SetRenderTarget(target);
                device.Clear(Color.Transparent);

                batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null);
                batch.Draw(glyphs.Front, new Rectangle(0, 0, width, height), style.Paper);
                batch.Draw(rank, layout.RankRect(width, height, rank.Width, rank.Height), ink);
                batch.Draw(suitGlyph, layout.SuitRect(width, height), ink);
                batch.End();

                if (previous.Length == 0) device.SetRenderTarget(null);
                else device.SetRenderTargets(previous);

                // Copy out to a plain texture: a render target's contents can be lost, a texture we own is simpler to reason about.
                var pixels = new Color[width * height];
                target.GetData(pixels);
                var result = new Texture2D(device, width, height);
                result.SetData(pixels);
                return result;
            }
        }
    }
}
