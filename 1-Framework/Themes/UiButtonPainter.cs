//-----------------------------------------------------------------------------
// UiButtonPainter.cs
//
// Draws the flat rounded buttons of the non-Classic UI themes from the theme's
// palette: Accent fill, a darker border, AccentText label, a Highlight outline
// on hover. Classic keeps the original bitmap buttons, so IsThemed is false and
// callers draw what they always drew.
//
// One 33x33 white circle texture is generated once per device and drawn as a
// 9-slice, so there is no per-frame allocation and no content to ship.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine
{
    /// <summary>How prominent a themed button is.</summary>
    public enum UiButtonStyle
    {
        /// <summary>Accent fill with AccentText label: the main actions.</summary>
        Primary,
        /// <summary>Translucent panel fill with a Highlight outline and label: quiet controls such as Close.</summary>
        Ghost
    }

    /// <summary>Which palette colour fills a Primary button. Accent is the default; the others tell actions apart (Hit, Stand).</summary>
    public enum UiButtonTone
    {
        Accent,
        Good,
        Bad,
        Highlight,
        /// <summary>The palette's Info colour (Double).</summary>
        Info,
        /// <summary>The palette's Warn colour (Split).</summary>
        Warn
    }

    public static class UiButtonPainter
    {
        private const int Corner = 16;
        private const int TextureSize = Corner * 2 + 1;

        private static Texture2D slice;
        private static Texture2D outline;
        private static readonly Rectangle[] src = BuildSource();

        /// <summary>The theme's button label font (set by the screen manager), or null to use the font the caller passes.</summary>
        public static SpriteFont LabelFont { get; set; }

        /// <summary>True when the current theme draws its own buttons instead of the bitmaps.</summary>
        public static bool IsThemed => !ReferenceEquals(UiThemeCatalog.Current, UiTheme.Classic);

        /// <summary>Button fill: the accent, darker while pressed.</summary>
        public static Color FillColor(in UiPalette palette, bool pressed) =>
            pressed ? Darken(palette.Accent, 0.78f) : palette.Accent;

        /// <summary>Button border: a darker accent.</summary>
        public static Color BorderColor(in UiPalette palette) => Darken(palette.Accent, 0.72f);

        /// <summary>The palette colour a button of this tone is filled with.</summary>
        public static Color ToneColor(in UiPalette palette, UiButtonTone tone) => tone switch
        {
            UiButtonTone.Good => palette.Good,
            UiButtonTone.Bad => palette.Bad,
            UiButtonTone.Highlight => palette.Highlight,
            UiButtonTone.Info => palette.InfoColor,
            UiButtonTone.Warn => palette.WarnColor,
            _ => palette.Accent
        };

        /// <summary>Fill for a button of this tone, darker while pressed.</summary>
        public static Color FillColor(in UiPalette palette, bool pressed, UiButtonTone tone) =>
            pressed ? Darken(ToneColor(palette, tone), 0.78f) : ToneColor(palette, tone);

        /// <summary>Border for a button of this tone: a darker version of its fill.</summary>
        public static Color BorderColor(in UiPalette palette, UiButtonTone tone) => Darken(ToneColor(palette, tone), 0.72f);

        /// <summary>
        /// Label colour for a button of this tone: the theme's AccentText on the Accent tone, otherwise whichever of the
        /// theme's AccentText and Text contrasts more with the fill (palette Good and Bad are light on dark themes and dark on light ones).
        /// </summary>
        public static Color LabelColor(in UiPalette palette, UiButtonTone tone)
        {
            if (tone == UiButtonTone.Accent) return palette.AccentText;
            float fill = Luminance(ToneColor(palette, tone));
            float a = Contrast(fill, Luminance(palette.AccentText));
            float b = Contrast(fill, Luminance(palette.Text));
            return a >= b ? palette.AccentText : palette.Text;
        }

        private static float Luminance(Color c)
        {
            static float Lin(float v) => v <= 0.03928f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Lin(c.R / 255f) + 0.7152f * Lin(c.G / 255f) + 0.0722f * Lin(c.B / 255f);
        }

        private static float Contrast(float l1, float l2) => l1 > l2 ? (l1 + 0.05f) / (l2 + 0.05f) : (l2 + 0.05f) / (l1 + 0.05f);

        private static Color Darken(Color c, float k) => new Color((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), c.A);

        /// <summary>Corner size in pixels for a button of this height.</summary>
        public static int CornerFor(int width, int height) => Math.Max(2, Math.Min(Math.Min(height / 4, Corner), Math.Min(width, height) / 2));

        public static void Draw(SpriteBatch spriteBatch, Rectangle bounds, bool pressed, bool hovered, float alpha = 1f, UiButtonStyle style = UiButtonStyle.Primary, UiButtonTone tone = UiButtonTone.Accent)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            EnsureTexture(spriteBatch.GraphicsDevice);

            UiPalette p = UiThemeCatalog.Current.Palette;
            int c = CornerFor(bounds.Width, bounds.Height);

            if (style == UiButtonStyle.Ghost)
            {
                Color edge = hovered || pressed ? p.Accent : p.Highlight;
                DrawNine(spriteBatch, bounds, c, edge * alpha);
                Rectangle inner = Inflate(bounds, -2);
                // Layer the panel fill over the theme's bar colour so the face reads on any table texture, light or dark.
                DrawNine(spriteBatch, inner, Math.Max(2, c - 1), p.BarFill * alpha);
                DrawNine(spriteBatch, inner, Math.Max(2, c - 1), p.PanelFill * alpha);
                if (pressed) DrawNine(spriteBatch, inner, Math.Max(2, c - 1), p.Accent * (0.25f * alpha));
            }
            else if (hovered && !pressed)
            {
                DrawNine(spriteBatch, bounds, c, p.Highlight * alpha);
                Rectangle inner = Inflate(bounds, -3);
                DrawNine(spriteBatch, inner, Math.Max(2, c - 2), FillColor(p, false, tone) * alpha);
            }
            else
            {
                DrawNine(spriteBatch, bounds, c, BorderColor(p, tone) * alpha);
                Rectangle inner = Inflate(bounds, -2);
                DrawNine(spriteBatch, inner, Math.Max(2, c - 1), FillColor(p, pressed, tone) * alpha);
            }
        }

        /// <summary>
        /// Draws a centred label in the theme's label font (or <paramref name="fallback"/>), shrunk to fit the button
        /// and dropped 2 pixels while pressed.
        /// </summary>
        public static void DrawLabel(SpriteBatch spriteBatch, SpriteFont fallback, string text, Rectangle bounds, bool pressed, float alpha = 1f, UiButtonStyle style = UiButtonStyle.Primary, UiButtonTone tone = UiButtonTone.Accent)
        {
            SpriteFont font = LabelFont ?? fallback;
            if (font == null || string.IsNullOrEmpty(text)) return;

            Vector2 size = font.MeasureString(text);
            float scale = 1f;
            float room = bounds.Width - 12;
            if (size.X > room && room > 0) scale = room / size.X;
            size *= scale;

            Vector2 pos = new Vector2(
                bounds.X + (bounds.Width - size.X) / 2f,
                bounds.Y + (bounds.Height - size.Y) / 2f + (pressed ? 2 : 0));
            UiPalette palette = UiThemeCatalog.Current.Palette;
            Color labelColor = style == UiButtonStyle.Ghost ? palette.Highlight : LabelColor(palette, tone);
            spriteBatch.DrawString(font, text, pos, labelColor * alpha,
                0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        /// <summary>Fills a rounded rectangle (a plain rectangle when <paramref name="corner"/> is 0 or less) with a flat colour.</summary>
        public static void FillRounded(SpriteBatch spriteBatch, Rectangle bounds, int corner, Color color)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            EnsureTexture(spriteBatch.GraphicsDevice);
            if (corner <= 0)
            {
                spriteBatch.Draw(slice, bounds, src[4], color);
                return;
            }
            DrawNine(spriteBatch, bounds, Math.Min(corner, Math.Min(bounds.Width, bounds.Height) / 2), color);
        }

        /// <summary>Strokes a rounded rectangle outline (about 1 to 2 pixels at the usual corner sizes) with a transparent inside, so translucent fills under it stay clean.</summary>
        public static void DrawOutline(SpriteBatch spriteBatch, Rectangle bounds, int corner, Color color)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            EnsureTexture(spriteBatch.GraphicsDevice);
            DrawNine(spriteBatch, outline, bounds, Math.Min(Math.Max(corner, 2), Math.Min(bounds.Width, bounds.Height) / 2), color);
        }

        private static Rectangle Inflate(Rectangle r, int by) => new Rectangle(r.X - by, r.Y - by, r.Width + by * 2, r.Height + by * 2);

        private static void DrawNine(SpriteBatch sb, Rectangle d, int c, Color color) => DrawNine(sb, slice, d, c, color);

        private static void DrawNine(SpriteBatch sb, Texture2D slice, Rectangle d, int c, Color color)
        {
            int x1 = d.X + c, x2 = d.Right - c, y1 = d.Y + c, y2 = d.Bottom - c;
            int mw = Math.Max(0, x2 - x1), mh = Math.Max(0, y2 - y1);

            sb.Draw(slice, new Rectangle(d.X, d.Y, c, c), src[0], color);
            sb.Draw(slice, new Rectangle(x1, d.Y, mw, c), src[1], color);
            sb.Draw(slice, new Rectangle(x2, d.Y, c, c), src[2], color);
            sb.Draw(slice, new Rectangle(d.X, y1, c, mh), src[3], color);
            sb.Draw(slice, new Rectangle(x1, y1, mw, mh), src[4], color);
            sb.Draw(slice, new Rectangle(x2, y1, c, mh), src[5], color);
            sb.Draw(slice, new Rectangle(d.X, y2, c, c), src[6], color);
            sb.Draw(slice, new Rectangle(x1, y2, mw, c), src[7], color);
            sb.Draw(slice, new Rectangle(x2, y2, c, c), src[8], color);
        }

        private static Rectangle[] BuildSource()
        {
            int[] x = { 0, Corner, Corner + 1 };
            int[] w = { Corner, 1, Corner };
            var r = new Rectangle[9];
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    r[row * 3 + col] = new Rectangle(x[col], x[row], w[col], w[row]);
            return r;
        }

        private static void EnsureTexture(GraphicsDevice device)
        {
            if (slice != null && !slice.IsDisposed && ReferenceEquals(slice.GraphicsDevice, device)
                && outline != null && !outline.IsDisposed) return;

            var data = new Color[TextureSize * TextureSize];
            const float centre = TextureSize / 2f;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float dx = x + 0.5f - centre, dy = y + 0.5f - centre;
                    float a = Math.Clamp(centre - MathF.Sqrt(dx * dx + dy * dy) + 0.5f, 0f, 1f);
                    byte b = (byte)(a * 255f + 0.5f);
                    data[y * TextureSize + x] = new Color(b, b, b, b); // premultiplied
                }
            }

            slice = new Texture2D(device, TextureSize, TextureSize);
            slice.SetData(data);

            // Same circle, but only a 2 pixel ring: the stroke of rounded outlines.
            var ring = new Color[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float dx = x + 0.5f - centre, dy = y + 0.5f - centre;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    float outer = Math.Clamp(centre - d + 0.5f, 0f, 1f);
                    float inner = Math.Clamp(centre - 2f - d + 0.5f, 0f, 1f);
                    byte b = (byte)((outer - inner) * 255f + 0.5f);
                    ring[y * TextureSize + x] = new Color(b, b, b, b);
                }
            }
            outline = new Texture2D(device, TextureSize, TextureSize);
            outline.SetData(ring);
        }
    }
}
