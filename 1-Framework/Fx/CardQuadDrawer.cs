//-----------------------------------------------------------------------------
// CardQuadDrawer.cs
//
// Draws a card face (any Texture2D) as a perspective quad through CardQuad.fx:
// it lifts off the table, leans, sways, carries a foil sheen and can burn away,
// with a soft shadow and an optional glow underneath. Game agnostic: the caller
// owns the face texture and the shader (build 2-Core/Content/Shaders/CardQuad.fx
// into the game's content), and a game that has no shader gets a flat fallback.
//
// Presentation only. Noise comes from a fixed visual-only seed.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine.Fx
{
    /// <summary>A quad corner: position in clip space (x, y, z, w with the perspective in w), colour and texture coordinate.</summary>
    public struct CardVertex : IVertexType
    {
        public Vector4 Position;
        public Color Color;
        public Vector2 UV;

        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.Position, 0),
            new VertexElement(16, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(20, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
    }

    /// <summary>Extra looks for one draw: dimmed, foil sheen, burn, glow. Defaults draw a plain card.</summary>
    public sealed class CardDrawEffects
    {
        public bool Dimmed;

        /// <summary>Foil sheen strength, 0 is off.</summary>
        public float FoilStrength;

        /// <summary>Added to the sheen position (which already follows the lean), so a card that is not leaning can still be swept; about -1 to 1 crosses the card. Decreasing it moves the sheen from the bottom right toward the top left; increasing it moves it the other way.</summary>
        public float FoilSweep;

        /// <summary>The sheen colour (alpha ignored), or null for a warm white.</summary>
        public Color? FoilColor;

        /// <summary>
        /// Overrides <see cref="FoilColor"/> with an RGB amount that is added to the face at the middle of the sheen and may be
        /// negative. A light card cannot get brighter, so take blue away instead (for example 0.1, -0.12, -0.45) for a gold glint.
        /// </summary>
        public Vector3? FoilAdd;

        /// <summary>Burn amount, 0 is off, 1 is gone.</summary>
        public float Burn;

        /// <summary>The glowing front of the burn, or null for orange.</summary>
        public Color? BurnColor;

        public bool SelectedGlow;

        /// <summary>The lean in degrees at a tilt of 1; raise it for a scripted pose that should lean further than the hover feel.</summary>
        public float MaxTiltDegrees = CardMotion.MaxTiltDegrees;

        /// <summary>Multiplies the card and its shadow, 0 to 1, for fading in and out. 1 is opaque.</summary>
        public float Opacity = 1f;
    }

    /// <summary>
    /// Draws cards as quads. Owns a shadow texture and a noise texture (disposed with it) but not the effect or the
    /// sprite batch it is given.
    /// </summary>
    public sealed class CardQuadDrawer : IDisposable
    {
        private static readonly short[] Indices = { 0, 1, 2, 0, 2, 3 };
        private static readonly Vector2[] Uv = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        private static readonly Vector4 DefaultFoil = new Vector4(1f, 0.95f, 0.8f, 1f);
        private static readonly Vector4 DefaultBurn = new Vector4(1f, 0.45f, 0.1f, 1f);

        private readonly GraphicsDevice device;
        private readonly SpriteBatch spriteBatch;
        private readonly Effect effect;
        private readonly CardVertex[] vertices = new CardVertex[4];
        private readonly Vector4[] clipScratch = new Vector4[4];
        private Texture2D shadowTexture;
        private Texture2D noiseTexture;

        /// <summary>True when the shader is present, so cards lean; false means the flat fallback.</summary>
        public bool UsesQuads => effect != null;

        /// <param name="effect">The built CardQuad.fx, or null for the flat fallback (lift and shadow, no lean).</param>
        public CardQuadDrawer(GraphicsDevice device, SpriteBatch spriteBatch, Effect effect)
        {
            this.device = device;
            this.spriteBatch = spriteBatch;
            this.effect = effect;
        }

        /// <summary>
        /// Draws one card: glow, shadow, then the card, lifted and leaning by its pose. <paramref name="endBatch"/> and
        /// <paramref name="beginBatch"/> close and reopen the caller's sprite batch around the quads (not called in the
        /// flat fallback, which draws inside the batch).
        /// </summary>
        public void DrawCard(Texture2D face, Rectangle rect, CardPose pose, CardDrawEffects effects, Matrix transform,
                             Action endBatch, Action beginBatch)
        {
            effects ??= new CardDrawEffects();
            float height = pose.Height;
            float lift = CardMotion.LiftPixels(height);
            Vector2 shadowOffset = CardMotion.ShadowOffset(height);
            float spread = CardMotion.ShadowSpread(height);

            if (effect == null)
            {
                DrawFlat(face, rect, lift, shadowOffset, spread, height, effects);
                return;
            }

            int vw = device.Viewport.Width, vh = device.Viewport.Height;
            endBatch();
            SetConstantParameters(effects);
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            device.RasterizerState = RasterizerState.CullNone;
            device.SamplerStates[0] = SamplerState.LinearClamp;
            device.SamplerStates[1] = SamplerState.LinearWrap;

            if (effects.SelectedGlow)
                DrawShadowQuad(Inflate(rect, spread * 0.4f + 2f), new Color(1f, 0.82f, 0.3f), 0.5f * effects.Opacity, transform, vw, vh, new Vector2(0f, -lift));
            DrawShadowQuad(Inflate(rect, spread), Color.Black, CardMotion.ShadowAlpha(height) * effects.Opacity, transform, vw, vh, shadowOffset);

            CardMotion.ProjectInto(clipScratch, null, null, rect, lift, pose.Tilt, transform, vw, vh, effects.MaxTiltDegrees, roll: pose.Roll);
            Fill(clipScratch, Color.White);
            SetCardParameters(face, pose, effects);
            DrawQuad();

            beginBatch();
        }

        // Values that do not change per card are set explicitly because a shader's own default values are not reliably applied.
        private void SetConstantParameters(CardDrawEffects effects)
        {
            effect.Parameters["NoiseTexture"]?.SetValue(NoiseTexture);
            effect.Parameters["FoilColor"]?.SetValue(effects.FoilAdd is Vector3 add ? new Vector4(add, 1f) : effects.FoilColor is Color f ? f.ToVector4() : DefaultFoil);
            effect.Parameters["FoilDir"]?.SetValue(new Vector2(0.7f, 0.7f));
            effect.Parameters["BurnColor"]?.SetValue(effects.BurnColor is Color b ? b.ToVector4() : DefaultBurn);
            effect.Parameters["BurnWidth"]?.SetValue(0.12f);
            effect.Parameters["Light"]?.SetValue(Vector2.Zero);
            effect.Parameters["FoilOffset"]?.SetValue(0f);
        }

        private void DrawShadowQuad(Rectangle rect, Color color, float alpha, Matrix transform, int vw, int vh, Vector2 offset)
        {
            var shifted = new Rectangle(rect.X + (int)offset.X, rect.Y + (int)offset.Y, rect.Width, rect.Height);
            CardMotion.ProjectInto(clipScratch, null, null, shifted, 0f, Vector2.Zero, transform, vw, vh);
            Fill(clipScratch, Color.White);

            effect.Parameters["FaceTexture"]?.SetValue(ShadowTexture);
            effect.Parameters["Tint"]?.SetValue(new Vector4(color.R / 255f * alpha, color.G / 255f * alpha, color.B / 255f * alpha, alpha));
            effect.Parameters["LightAmount"]?.SetValue(0f);
            effect.Parameters["FoilStrength"]?.SetValue(0f);
            effect.Parameters["Burn"]?.SetValue(0f);
            DrawQuad();
        }

        private void SetCardParameters(Texture2D face, CardPose pose, CardDrawEffects effects)
        {
            effect.Parameters["FaceTexture"]?.SetValue(face);
            float dim = (effects.Dimmed ? 0.55f : 1f) * effects.Opacity;
            effect.Parameters["Tint"]?.SetValue(new Vector4(dim, dim, dim, effects.Opacity));
            effect.Parameters["Light"]?.SetValue(CardMotion.LightFromTilt(pose.Tilt));
            effect.Parameters["LightAmount"]?.SetValue(0.35f * Math.Min(1f, pose.Hover));
            effect.Parameters["FoilStrength"]?.SetValue(effects.FoilStrength);
            effect.Parameters["FoilOffset"]?.SetValue(pose.Tilt.X * 0.25f + pose.Tilt.Y * 0.25f + effects.FoilSweep);
            effect.Parameters["Burn"]?.SetValue(effects.Burn);
        }

        private void Fill(Vector4[] clip, Color color)
        {
            for (int i = 0; i < 4; i++)
                vertices[i] = new CardVertex { Position = clip[i], Color = color, UV = Uv[i] };
        }

        private void DrawQuad()
        {
            effect.CurrentTechnique.Passes[0].Apply();
            device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0, 4, Indices, 0, 2, CardVertex.Declaration);
        }

        // Fallback without the shader: a flat shadow, then the face drawn lifted, inside the caller's batch.
        private void DrawFlat(Texture2D face, Rectangle rect, float lift, Vector2 shadowOffset, float spread, float height, CardDrawEffects effects)
        {
            if (effects.SelectedGlow)
                spriteBatch.Draw(ShadowTexture, Inflate(new Rectangle(rect.X, rect.Y - (int)lift, rect.Width, rect.Height), spread * 0.4f + 2f), new Color(1f, 0.82f, 0.3f) * (0.5f * effects.Opacity));
            var shadowRect = Inflate(new Rectangle(rect.X + (int)shadowOffset.X, rect.Y + (int)shadowOffset.Y, rect.Width, rect.Height), spread);
            spriteBatch.Draw(ShadowTexture, shadowRect, Color.Black * (CardMotion.ShadowAlpha(height) * effects.Opacity));
            float dim = (effects.Dimmed ? 0.55f : 1f) * effects.Opacity;
            spriteBatch.Draw(face, new Rectangle(rect.X, rect.Y - (int)lift, rect.Width, rect.Height), new Color(dim, dim, dim, effects.Opacity));
        }

        // A rectangle grown so a card-sized shape sits inside the shadow texture's solid middle (76% of its width), leaving the soft edge outside by spread pixels.
        private static Rectangle Inflate(Rectangle rect, float spread)
        {
            const float core = 0.76f;
            float extraX = rect.Width / core - rect.Width;
            float extraY = rect.Height / core - rect.Height;
            int ex = (int)(extraX / 2f + spread * 0.5f), ey = (int)(extraY / 2f + spread * 0.5f);
            return new Rectangle(rect.X - ex, rect.Y - ey, rect.Width + 2 * ex, rect.Height + 2 * ey);
        }

        /// <summary>A soft rounded shadow, premultiplied white (tinted at draw time): solid in the middle 76%, fading out to the edge. Also usable by callers for their own shadows.</summary>
        public Texture2D ShadowTexture
        {
            get
            {
                if (shadowTexture != null) return shadowTexture;
                const int size = 64;
                var data = new Color[size * size];
                const float core = 0.38f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float nx = Math.Abs((x + 0.5f) / size - 0.5f), ny = Math.Abs((y + 0.5f) / size - 0.5f);
                        float dx = Math.Max(0f, nx - core * 0.85f), dy = Math.Max(0f, ny - core * 0.85f);
                        float d = (float)Math.Sqrt(dx * dx + dy * dy) / (0.5f - core * 0.85f);
                        float a = MathHelper.Clamp(1f - d, 0f, 1f);
                        a = a * a * (3f - 2f * a);
                        data[y * size + x] = new Color(a, a, a, a);
                    }
                shadowTexture = new Texture2D(device, size, size);
                shadowTexture.SetData(data);
                return shadowTexture;
            }
        }

        /// <summary>Tileable value noise for the burn edge, from a fixed seed so it looks the same every run.</summary>
        private Texture2D NoiseTexture
        {
            get
            {
                if (noiseTexture != null) return noiseTexture;
                const int size = 64;
                var rnd = new Random(7);
                var coarse = new float[9 * 9];
                for (int i = 0; i < coarse.Length; i++) coarse[i] = (float)rnd.NextDouble();
                for (int i = 0; i < 8; i++) { coarse[8 * 9 + i] = coarse[i]; coarse[i * 9 + 8] = coarse[i * 9]; }
                coarse[80] = coarse[0];

                var data = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x / (float)size * 8f, fy = y / (float)size * 8f;
                        int ix = (int)fx, iy = (int)fy;
                        float tx = fx - ix, ty = fy - iy;
                        tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                        float a = MathHelper.Lerp(coarse[iy * 9 + ix], coarse[iy * 9 + ix + 1], tx);
                        float b = MathHelper.Lerp(coarse[(iy + 1) * 9 + ix], coarse[(iy + 1) * 9 + ix + 1], tx);
                        float v = MathHelper.Lerp(a, b, ty);
                        data[y * size + x] = new Color(v, v, v, 1f);
                    }
                noiseTexture = new Texture2D(device, size, size);
                noiseTexture.SetData(data);
                return noiseTexture;
            }
        }

        public void Dispose()
        {
            shadowTexture?.Dispose();
            noiseTexture?.Dispose();
            shadowTexture = null;
            noiseTexture = null;
        }
    }
}
