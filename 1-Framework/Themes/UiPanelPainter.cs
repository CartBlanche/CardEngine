//-----------------------------------------------------------------------------
// UiPanelPainter.cs
//
// Flat themed widgets for menu screens, all drawn from the current theme's
// palette with the same rounded 9-slice texture as UiButtonPainter: framed
// panels, heading bars, pills, avatar discs and fitted text. Nothing is
// allocated per call, and nothing here is used by a game that does not call it.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine
{
    public static class UiPanelPainter
    {
        /// <summary>Corner radius of panels and rows, in pixels at 1280 wide.</summary>
        public const int PanelCorner = 10;

        /// <summary>A framed panel: PanelBorder ring around a PanelFill body, over a BarFill underlay so it reads on any backdrop.</summary>
        public static void DrawPanel(SpriteBatch sb, Rectangle r, int corner, float alpha = 1f)
        {
            UiPalette p = UiThemeCatalog.Current.Palette;
            UiButtonPainter.FillRounded(sb, r, corner, p.BarFill * (0.25f * alpha));
            UiButtonPainter.FillRounded(sb, r, corner, p.PanelFill * alpha);
            UiButtonPainter.DrawOutline(sb, r, corner, p.PanelBorder * alpha);
        }

        /// <summary>A row card inside a panel: a quieter panel, optionally lit with a soft Highlight glow when selected.</summary>
        public static void DrawRow(SpriteBatch sb, Rectangle r, int corner, bool glow, float alpha = 1f)
        {
            UiPalette p = UiThemeCatalog.Current.Palette;
            if (glow)
            {
                for (int i = 3; i >= 1; i--)
                {
                    int g = i * 3;
                    Rectangle halo = new Rectangle(r.X - g, r.Y - g, r.Width + g * 2, r.Height + g * 2);
                    UiButtonPainter.FillRounded(sb, halo, corner + g, p.Highlight * (0.10f * alpha));
                }
                UiButtonPainter.FillRounded(sb, r, corner, p.BarFill * alpha);
                UiButtonPainter.FillRounded(sb, r, corner, p.PanelFill * alpha);
                UiButtonPainter.DrawOutline(sb, r, corner, p.Highlight * alpha);
                UiButtonPainter.DrawOutline(sb, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Math.Max(2, corner - 1), p.Highlight * alpha);
            }
            else
            {
                UiButtonPainter.FillRounded(sb, r, corner, p.BarFill * (0.3f * alpha));
                UiButtonPainter.FillRounded(sb, r, corner, p.PanelFill * alpha);
                UiButtonPainter.DrawOutline(sb, r, corner, p.PanelBorder * alpha);
            }
        }

        /// <summary>A full-width bar (heading or button bar) with a one-pixel Highlight edge on the side facing the content.</summary>
        public static void DrawBar(SpriteBatch sb, Rectangle r, bool edgeOnBottom)
        {
            UiPalette p = UiThemeCatalog.Current.Palette;
            UiButtonPainter.FillRounded(sb, r, 0, p.BarFill);
            int y = edgeOnBottom ? r.Bottom - 1 : r.Y;
            UiButtonPainter.FillRounded(sb, new Rectangle(r.X, y, r.Width, 1), 0, p.Highlight * 0.4f);
        }

        /// <summary>A flat disc, e.g. a player avatar.</summary>
        public static void DrawDisc(SpriteBatch sb, Rectangle r, Color color)
            => UiButtonPainter.FillRounded(sb, r, r.Width / 2, color);

        /// <summary>A ring: a disc of <paramref name="ring"/> with a smaller disc of <paramref name="hole"/> inside.</summary>
        public static void DrawRing(SpriteBatch sb, Rectangle r, int thickness, Color ring, Color hole)
        {
            UiButtonPainter.FillRounded(sb, r, r.Width / 2, ring);
            Rectangle inner = new Rectangle(r.X + thickness, r.Y + thickness, r.Width - thickness * 2, r.Height - thickness * 2);
            UiButtonPainter.FillRounded(sb, inner, inner.Width / 2, hole);
        }

        /// <summary>A rounded one-line badge with a label. Returns its width so callers can lay pills out in a row.</summary>
        public static int DrawPill(SpriteBatch sb, SpriteFont font, string text, int x, int centreY, int height, float scale, Color fill, Color label)
        {
            Vector2 size = font.MeasureString(text) * scale;
            int w = (int)size.X + height;
            Rectangle r = new Rectangle(x, centreY - height / 2, w, height);
            UiButtonPainter.FillRounded(sb, r, height / 2, fill);
            sb.DrawString(font, text, new Vector2(r.X + (w - size.X) / 2f, r.Y + (height - size.Y) / 2f), label,
                0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            return w;
        }

        /// <summary>Width of <paramref name="text"/> at <paramref name="scale"/>.</summary>
        public static float Measure(SpriteFont font, string text, float scale) => font.MeasureString(text).X * scale;

        /// <summary>Draws text at <paramref name="pos"/>, shrinking it to fit <paramref name="maxWidth"/> (0 means no limit).</summary>
        public static void DrawText(SpriteBatch sb, SpriteFont font, string text, Vector2 pos, Color color, float scale, float maxWidth = 0f)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (maxWidth > 0f)
            {
                float w = font.MeasureString(text).X * scale;
                if (w > maxWidth) scale *= maxWidth / w;
            }
            sb.DrawString(font, text, pos, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        /// <summary>Text right-aligned so it ends at <paramref name="right"/>; vertically centred on <paramref name="centreY"/>.</summary>
        public static void DrawTextRight(SpriteBatch sb, SpriteFont font, string text, float right, float centreY, Color color, float scale)
        {
            if (string.IsNullOrEmpty(text)) return;
            Vector2 size = font.MeasureString(text) * scale;
            sb.DrawString(font, text, new Vector2(right - size.X, centreY - size.Y / 2f), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        /// <summary>Text vertically centred on <paramref name="centreY"/>, shrunk to <paramref name="maxWidth"/> if given.</summary>
        public static void DrawTextMiddle(SpriteBatch sb, SpriteFont font, string text, float x, float centreY, Color color, float scale, float maxWidth = 0f)
        {
            if (string.IsNullOrEmpty(text)) return;
            Vector2 size = font.MeasureString(text) * scale;
            if (maxWidth > 0f && size.X > maxWidth) { scale *= maxWidth / size.X; size *= maxWidth / size.X; }
            sb.DrawString(font, text, new Vector2(x, centreY - size.Y / 2f), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }
}
