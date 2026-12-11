//-----------------------------------------------------------------------------
// CardEngineIntroScreen.cs
//
// The CardEngine start-up intro: four face-down cards sit fanned out in the top third
// of a dark velvet table. One after another (a wave, left to right) each card travels
// to its place in the line and flips over to show its letter, C, A, R, D. As a card
// lands a foil sheen sweeps across it, and the word ENGINE appears underneath letter
// by letter as the sheen moves along the line. It then hands over to the game's first
// screens, the same way SplashScreen does, and any key, click or touch skips it.
//
// Needs no content of its own: the card faces and the table are drawn in code. If
// the game builds CardQuad.fx as "Shaders/Card" the cards lean in perspective and
// show the foil; without it they are drawn flat (no lean, no foil).
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using CardEngine.Fx;

namespace CardEngine.Core
{
    public class CardEngineIntroScreen : GameScreen
    {
        private const string Word = "CARD";
        private const string Subtitle = "ENGINE";
        private const float SubtitleScale = 2f, SubtitleSpacing = 26f;
        private const int FaceWidth = 220, FaceHeight = 308;

        // Timeline, in seconds.
        private const float DropInTime = 0.7f;       // the face-down fan arrives
        private const float WaveStart = 1.0f;        // the first card sets off
        private const float WaveStagger = 0.4f;      // each next card sets off this much later
        private const float TravelTime = 1.1f;       // one card's trip to the line
        private const float SweepTime = 0.7f;        // the foil crossing a landed card
        private const float EndTime = 5.3f;

        private static readonly Color Gold = new Color(0xE6, 0xC7, 0x5A);
        private static readonly Color CardFill = new Color(0x1B, 0x15, 0x13);

        private readonly Func<GameScreen[]> onComplete;
        private readonly Texture2D[] faces = new Texture2D[4];
        private Texture2D back;
        private readonly CardPose[] poses = { new CardPose(), new CardPose(), new CardPose(), new CardPose() };
        private readonly CardDrawEffects[] effects = new CardDrawEffects[4];
        private readonly Action endBatch, beginBatch;
        private readonly string[] subtitleLetters = new string[Subtitle.Length];
        private readonly float[] subtitleWidths = new float[Subtitle.Length];
        private Texture2D table;
        private CardQuadDrawer drawer;
        private float time;
        private bool completed;
        private bool loaded;

        /// <param name="onComplete">Factory for the screens to push when the intro ends, as in <see cref="SplashScreen"/>.</param>
        public CardEngineIntroScreen(Func<GameScreen[]> onComplete)
        {
            this.onComplete = onComplete;
            TransitionOnTime = TimeSpan.FromSeconds(0.5);
            TransitionOffTime = TimeSpan.FromSeconds(0.5);
            for (int i = 0; i < 4; i++)
                effects[i] = new CardDrawEffects { MaxTiltDegrees = 180f };   // tilt 1 is a half turn: the flip is a yaw from 0 to 180 degrees
            endBatch = EndBatch;
            beginBatch = BeginBatch;
        }

        public override void LoadContent()
        {
            GraphicsDevice device = ScreenManager.GraphicsDevice;

            Effect fx = null;
            try { fx = ScreenManager.Game.Content.Load<Effect>("Shaders/Card"); }
            catch (ContentLoadException) { }   // the game did not build CardQuad.fx: draw flat

            drawer = new CardQuadDrawer(device, ScreenManager.SpriteBatch, fx);
            for (int i = 0; i < 4; i++)
                faces[i] = BuildFace(device, Word[i]);
            table = BuildTable(device);
            back = BuildBack(device);

            SpriteFont font = ScreenManager.BoldFont ?? ScreenManager.Font;
            for (int i = 0; i < Subtitle.Length; i++)
            {
                subtitleLetters[i] = Subtitle[i].ToString();
                subtitleWidths[i] = font.MeasureString(subtitleLetters[i]).X * SubtitleScale + (i < Subtitle.Length - 1 ? SubtitleSpacing : 0f);
            }
            loaded = true;
            base.LoadContent();
        }

        public override void UnloadContent()
        {
            for (int i = 0; i < faces.Length; i++) { faces[i]?.Dispose(); faces[i] = null; }
            table?.Dispose(); table = null;
            back?.Dispose(); back = null;
            drawer?.Dispose(); drawer = null;
            base.UnloadContent();
        }

        public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
        {
            base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
            if (!loaded || completed || coveredByOtherScreen) return;

            time += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (time >= EndTime) Complete();
        }

        public override void HandleInput(InputState inputState)
        {
            if (completed) return;

            if (inputState.IsNewKeyPress(Keys.Space, ControllingPlayer, out _) ||
                inputState.IsNewKeyPress(Keys.Enter, ControllingPlayer, out _) ||
                inputState.IsNewKeyPress(Keys.Escape, ControllingPlayer, out _) ||
                inputState.IsNewButtonPress(Buttons.A, ControllingPlayer, out _) ||
                inputState.IsNewButtonPress(Buttons.Start, ControllingPlayer, out _))
            {
                Complete();
                return;
            }

            if (UIUtility.IsDesktop &&
                (inputState.CurrentMouseState.LeftButton == ButtonState.Pressed ||
                 inputState.CurrentMouseState.RightButton == ButtonState.Pressed))
            {
                Complete();
                return;
            }

            foreach (TouchLocation touch in inputState.CurrentTouchState)
            {
                if (touch.State == TouchLocationState.Pressed)
                {
                    Complete();
                    return;
                }
            }
        }

        private void Complete()
        {
            if (completed) return;
            completed = true;
            ExitScreen();
            foreach (var screen in onComplete())
                ScreenManager.AddScreen(screen, null);
        }

        public override void Draw(GameTime gameTime)
        {
            if (!loaded) return;

            SpriteBatch sb = ScreenManager.SpriteBatch;
            BeginBatch();
            sb.Draw(table, new Rectangle(0, 0, ScreenManager.BASE_BUFFER_WIDTH, ScreenManager.BASE_BUFFER_HEIGHT), Color.White * TransitionAlpha);

            const float cardW = 150f, cardH = cardW * FaceHeight / FaceWidth, gap = 40f;
            float lineLeft = (ScreenManager.BASE_BUFFER_WIDTH - (4 * cardW + 3 * gap)) / 2f + cardW / 2f;
            const float lineY = 340f;
            const float fanRadius = 460f, fanStep = 0.17f;
            var fanPivot = new Vector2(ScreenManager.BASE_BUFFER_WIDTH / 2f, 135f + fanRadius);   // the fan's cards sit in the top third

            float reveal = 0f;   // how far the sheen has got along the line, 0 to 1: it uncovers ENGINE

            for (int i = 0; i < 4; i++)
            {
                float lineX = lineLeft + i * (cardW + gap);
                float fanAngle = (i - 1.5f) * fanStep;
                var fanPos = fanPivot + new Vector2((float)Math.Sin(fanAngle), -(float)Math.Cos(fanAngle)) * fanRadius;

                float start = WaveStart + i * WaveStagger;
                float landed = start + TravelTime;
                float drop = Smooth((time - i * 0.08f) / DropInTime);          // arrives from above the screen
                float u = Smooth((time - start) / TravelTime);                  // 0 in the fan, 1 on the line
                float flip = Smooth((time - start - 0.12f) / (TravelTime * 0.7f));   // 0 face down, 1 face up

                Vector2 pos = Vector2.Lerp(fanPos, new Vector2(lineX, lineY), u);
                pos.Y -= (1f - drop) * 360f;
                float roll = MathHelper.Lerp(fanAngle, 0f, u);

                // In flight a card rises, so its shadow lengthens.
                poses[i].ExtraHeight = (float)Math.Sin(Math.PI * u) * 2f + (1f - drop) * 1.2f;

                // Yaw runs 0 to 180 degrees over the flip. Past 90 the face is shown, with the yaw taken from 180 so it is not mirrored.
                bool faceUp = flip >= 0.5f;
                float yawTilt = faceUp ? flip - 1f : flip;

                // After landing the card settles with a small wobble, so the foil crosses a moving surface.
                float since = time - landed;
                float wobble = since > 0f ? (float)Math.Exp(-since * 1.8f) * (float)Math.Sin(since * 7f) : 0f;
                poses[i].Snap(new Vector2(yawTilt + wobble * 0.09f, wobble * 0.06f), roll + wobble * 0.03f);

                // The sheen crosses a card from the moment it lands.
                float p = Smooth(since / SweepTime);
                bool sweeping = since > 0f && since < SweepTime + 0.15f;
                CardDrawEffects fx = effects[i];
                fx.Opacity = Smooth(drop * 3f) * TransitionAlpha;
                fx.FoilColor = new Color(1f, 0.93f, 0.75f);
                fx.FoilStrength = sweeping && faceUp ? (i == 0 ? 1f : 0.85f) : 0f;
                fx.FoilSweep = MathHelper.Lerp(-0.8f, 0.8f, p);
                if (since > 0f) reveal = Math.Max(reveal, (i + p) / 4f);

                var rect = new Rectangle((int)(pos.X - cardW / 2f), (int)(pos.Y - cardH / 2f), (int)cardW, (int)cardH);
                drawer.DrawCard(faceUp ? faces[i] : back, rect, poses[i], fx, ScreenManager.GlobalTransformation, endBatch, beginBatch);
            }

            DrawSubtitle(sb, reveal);
            sb.End();
            base.Draw(gameTime);
        }

        // ENGINE appears letter by letter, each as the sheen (reveal, 0 to 1 along the line) passes its place.
        private void DrawSubtitle(SpriteBatch sb, float reveal)
        {
            if (reveal <= 0f) return;

            SpriteFont font = ScreenManager.BoldFont ?? ScreenManager.Font;
            float width = 0f;
            for (int i = 0; i < subtitleWidths.Length; i++) width += subtitleWidths[i];

            float x = (ScreenManager.BASE_BUFFER_WIDTH - width) / 2f;
            for (int i = 0; i < subtitleLetters.Length; i++)
            {
                float centre = (i + 0.5f) / subtitleLetters.Length;
                float a = Smooth((reveal - centre) / 0.12f + 0.5f) * TransitionAlpha;
                if (a > 0f)
                {
                    var at = new Vector2(x, 500f + (1f - a) * 14f);
                    sb.DrawString(font, subtitleLetters[i], at, Gold * a, 0f, Vector2.Zero, SubtitleScale, SpriteEffects.None, 0f);
                }
                x += subtitleWidths[i];
            }
        }

        private void BeginBatch() =>
            ScreenManager.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, ScreenManager.GlobalTransformation);

        private void EndBatch() => ScreenManager.SpriteBatch.End();

        private static float Smooth(float t)
        {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // ----- Drawn-in-code assets -----

        /// <summary>A dark velvet table: a soft pool of green-black light in the middle fading to near black at the edges.</summary>
        private static Texture2D BuildTable(GraphicsDevice device)
        {
            const int w = 128, h = 72;
            var data = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w - 0.5f, dy = ((y + 0.5f) / h - 0.5f) * 0.9f;
                    float d = MathHelper.Clamp((float)Math.Sqrt(dx * dx + dy * dy) / 0.62f, 0f, 1f);
                    float k = 1f - d * d;
                    data[y * w + x] = new Color((int)(5 + 14 * k), (int)(8 + 38 * k), (int)(7 + 30 * k), 255);
                }
            var tex = new Texture2D(device, w, h);
            tex.SetData(data);
            return tex;
        }

        /// <summary>A dark card with a gold hairline border and one large gold letter drawn from strokes.</summary>
        private static Texture2D BuildFace(GraphicsDevice device, char letter)
        {
            var data = new Color[FaceWidth * FaceHeight];
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cardA = Coverage(RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f, FaceHeight / 2f, 16f));
                    if (cardA <= 0f) { data[y * FaceWidth + x] = Color.Transparent; continue; }

                    // Gold hairline inside the edge.
                    float inset = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f - 9f, FaceHeight / 2f - 9f, 9f);
                    float border = Coverage(0.9f - Math.Abs(inset));

                    float glyph = Coverage(11f - LetterDistance(letter, px, py));
                    Color c = Color.Lerp(CardFill, Gold, Math.Max(glyph, border * 0.8f));
                    data[y * FaceWidth + x] = c * cardA;   // premultiplied
                }
            var tex = new Texture2D(device, FaceWidth, FaceHeight);
            tex.SetData(data);
            return tex;
        }

        /// <summary>The card back: deep wine red with a gold hairline border and a gold diamond lattice.</summary>
        private static Texture2D BuildBack(GraphicsDevice device)
        {
            var wine = new Color(0x3A, 0x10, 0x1C);
            var data = new Color[FaceWidth * FaceHeight];
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cardA = Coverage(RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f, FaceHeight / 2f, 16f));
                    if (cardA <= 0f) { data[y * FaceWidth + x] = Color.Transparent; continue; }

                    float inset = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f - 9f, FaceHeight / 2f - 9f, 9f);
                    float border = Coverage(0.9f - Math.Abs(inset));

                    // Diagonal lines every 22 px in both directions, inside a panel.
                    float inner = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f - 20f, FaceHeight / 2f - 20f, 6f);
                    float d1 = Math.Abs(((px + py) % 22f) - 11f), d2 = Math.Abs(((px - py + 2000f) % 22f) - 11f);
                    float lattice = Math.Max(Coverage(0.9f - (11f - d1)), Coverage(0.9f - (11f - d2))) * Coverage(inner) * 0.55f;

                    Color c = Color.Lerp(wine, Gold, Math.Max(lattice, border * 0.8f));
                    data[y * FaceWidth + x] = c * cardA;   // premultiplied
                }
            var tex = new Texture2D(device, FaceWidth, FaceHeight);
            tex.SetData(data);
            return tex;
        }

        // Anti-aliased coverage from a signed distance in pixels (positive inside).
        private static float Coverage(float d) => MathHelper.Clamp(d + 0.5f, 0f, 1f);

        private static float RoundedBoxDistance(float px, float py, float cx, float cy, float halfW, float halfH, float radius)
        {
            float qx = Math.Abs(px - cx) - (halfW - radius);
            float qy = Math.Abs(py - cy) - (halfH - radius);
            float outside = (float)Math.Sqrt(Math.Max(qx, 0f) * Math.Max(qx, 0f) + Math.Max(qy, 0f) * Math.Max(qy, 0f));
            return -(outside + Math.Min(Math.Max(qx, qy), 0f) - radius);
        }

        // Distance from a point to the centre line of the letter; the stroke is that distance under half its thickness.
        private static float LetterDistance(char letter, float x, float y)
        {
            switch (letter)
            {
                case 'C': return Arc(x, y, 112f, 154f, 72f, MathHelper.Pi, MathHelper.ToRadians(138f));
                case 'A':
                    return Min(Seg(x, y, 58f, 232f, 110f, 76f), Seg(x, y, 110f, 76f, 162f, 232f), Seg(x, y, 76f, 188f, 144f, 188f));
                case 'R':
                    return Min(Seg(x, y, 70f, 78f, 70f, 232f), Seg(x, y, 70f, 80f, 112f, 80f), Arc(x, y, 112f, 124f, 44f, 0f, MathHelper.PiOver2),
                               Seg(x, y, 112f, 168f, 70f, 168f), Seg(x, y, 108f, 168f, 158f, 232f));
                default: // 'D'
                    return Min(Seg(x, y, 66f, 82f, 66f, 230f), Seg(x, y, 66f, 82f, 100f, 82f), Seg(x, y, 66f, 230f, 100f, 230f),
                               Arc(x, y, 100f, 156f, 74f, 0f, MathHelper.PiOver2));
            }
        }

        private static float Min(float a, float b) => Math.Min(a, b);
        private static float Min(float a, float b, float c) => Math.Min(a, Math.Min(b, c));
        private static float Min(float a, float b, float c, float d) => Math.Min(Math.Min(a, b), Math.Min(c, d));
        private static float Min(float a, float b, float c, float d, float e) => Math.Min(Math.Min(a, b), Math.Min(Math.Min(c, d), e));

        private static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay;
            float t = MathHelper.Clamp(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy), 0f, 1f);
            float dx = px - (ax + vx * t), dy = py - (ay + vy * t);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // An arc of a circle centred on (cx, cy): the part within halfSpan radians of the direction centreAngle (screen angles, y down).
        private static float Arc(float px, float py, float cx, float cy, float r, float centreAngle, float halfSpan)
        {
            float dx = px - cx, dy = py - cy;
            float angle = (float)Math.Atan2(dy, dx);
            float diff = Math.Abs(MathHelper.WrapAngle(angle - centreAngle));
            if (diff <= halfSpan)
                return Math.Abs((float)Math.Sqrt(dx * dx + dy * dy) - r);

            float e1 = centreAngle + halfSpan, e2 = centreAngle - halfSpan;
            float d1x = px - (cx + r * (float)Math.Cos(e1)), d1y = py - (cy + r * (float)Math.Sin(e1));
            float d2x = px - (cx + r * (float)Math.Cos(e2)), d2y = py - (cy + r * (float)Math.Sin(e2));
            return (float)Math.Sqrt(Math.Min(d1x * d1x + d1y * d1y, d2x * d2x + d2y * d2y));
        }
    }
}
