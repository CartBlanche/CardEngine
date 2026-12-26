//-----------------------------------------------------------------------------
// CardEngineIntroScreen.cs
//
// The CardEngine start-up intro: four face-down cards sit fanned out in the top third
// of a dark velvet table. One after another (a wave, left to right) each card travels
// to its place in the line and flips over to show its letter, C, A, R, D. As a card
// lands a foil sheen sweeps across it, and the word Engine appears underneath letter
// by letter as the sheen moves along the line. It then hands over to the game's first
// screens, the same way SplashScreen does, and any key, click or touch skips it.
//
// The faces, backs and table are drawn in code. For the full effect a game builds two
// files from 2-Core/Content into its content: Shaders/CardQuad.fx as "Shaders/Card"
// (cards flip, lean and glint; without it they are drawn flat) and
// Fonts/Intro/CardEngineIntro.spritefont as "Fonts/CardEngineIntro" (a sharp subtitle;
// without it the subtitle is soft). Every game that uses CardEngine starts with this
// screen, so the intro is changed here once.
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
        private const string Subtitle = "Engine";
        private const float SubtitleSpacing = 12f;
        private const int FaceWidth = 220, FaceHeight = 308;

        // Timeline, in seconds.
        private const float DropInTime = 0.7f;       // the face-down fan arrives
        private const float WaveStart = 1.0f;        // the first card sets off
        private const float WaveStagger = 0.4f;      // each next card sets off this much later
        private const float TravelTime = 1.1f;       // one card's trip to the line
        private const float SweepTime = 0.7f;        // the foil crossing a landed card
        private const float HoldTime = 1.2f;         // the finished title stays this long before the intro ends
        private const float LastAnimationEnd = WaveStart + 3 * WaveStagger + TravelTime + SweepTime + 0.2f;   // the last sheen and the last Engine letter
        private const float EndTime = LastAnimationEnd + HoldTime;

        private const float StackTop = 220f;   // portrait: where the first landed card starts, on the design canvas

        private static readonly Color Gold = new Color(0xE6, 0xC7, 0x5A);
        private static readonly Color Cream = new Color(0xFB, 0xF8, 0xEF);
        private static readonly Color CreamEdge = new Color(0xCF, 0xC6, 0xAA);
        private static readonly Color Ink = new Color(0x14, 0x14, 0x1A);
        private static readonly Color Red = new Color(0xB3, 0x20, 0x2F);
        private static readonly Color BackRed = new Color(0xA3, 0x18, 0x2B);

        // The suit that goes with each letter: clubs, spades, hearts, diamonds.
        private static readonly int[] Suits = { 0, 1, 2, 3 };

        private readonly Func<GameScreen[]> onComplete;
        private readonly Texture2D[] faces = new Texture2D[4];
        private Texture2D back;
        private Texture2D rule;
        private SpriteFont subtitleFont;
        private readonly string versionText = "v" + EngineInfo.Version;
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

        /// <summary>
        /// Content asset name of the subtitle font. The default is the engine's own display font, which a game builds from
        /// 2-Core/Content/Fonts/Intro/CardEngineIntro.spritefont as "Fonts/CardEngineIntro". Without it the screen manager's bold
        /// font is used, scaled up, so it looks soft. Null does the same.
        /// </summary>
        public string SubtitleFontAsset { get; set; } = "Fonts/CardEngineIntro";

        /// <summary>How much the subtitle is scaled: null is 1 for the built display font and 2.6 for the fallback font.</summary>
        public float? SubtitleScale { get; set; }

        private float subtitleScale = 1f;

        // The layout is drawn on a design canvas, 1280 x 720 for a landscape game and 720 x 1280 for a portrait one (a
        // game whose BaseScreenSize is taller than wide). The canvas is scaled to fit the base size and centred in it.
        private bool portrait;
        private DesignCanvas canvas;
        private float designW, designH, scale;

        private void LayOut()
        {
            Vector2 size = ScreenManager.BaseScreenSize;
            portrait = DesignCanvas.IsPortrait(size);
            canvas = DesignCanvas.ForBaseSize(size);
            designW = canvas.Width;
            designH = canvas.Height;
            scale = canvas.Scale;
        }

        /// <summary>A point on the design canvas, in base screen coordinates.</summary>
        private Vector2 At(float x, float y) => canvas.At(x, y);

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
                faces[i] = BuildFace(device, Word[i], Suits[i]);
            LayOut();
            table = BuildTable(device, (int)ScreenManager.BaseScreenSize.X, (int)ScreenManager.BaseScreenSize.Y);
            back = BuildBack(device);

            if (!string.IsNullOrEmpty(SubtitleFontAsset))
            {
                try { subtitleFont = ScreenManager.Game.Content.Load<SpriteFont>(SubtitleFontAsset); }   // owned by the ContentManager
                catch (ContentLoadException) { }
            }
            SpriteFont font = subtitleFont ?? ScreenManager.BoldFont ?? ScreenManager.Font;
            subtitleScale = SubtitleScale ?? (subtitleFont != null ? 1f : 2.6f);
            rule = BuildRule(device);
            for (int i = 0; i < Subtitle.Length; i++)
            {
                subtitleLetters[i] = Subtitle[i].ToString();
                subtitleWidths[i] = font.MeasureString(subtitleLetters[i]).X * subtitleScale + (i < Subtitle.Length - 1 ? SubtitleSpacing : 0f);
            }
            loaded = true;
            base.LoadContent();
        }

        public override void UnloadContent()
        {
            for (int i = 0; i < faces.Length; i++) { faces[i]?.Dispose(); faces[i] = null; }
            table?.Dispose(); table = null;
            back?.Dispose(); back = null;
            rule?.Dispose(); rule = null;
            drawer?.Dispose(); drawer = null;
            base.UnloadContent();
        }

        public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
        {
            base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
            if (!loaded || completed || coveredByOtherScreen) return;

            time += Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);   // a load hitch must not skip the start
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
            LayOut();
            Vector2 baseSize = ScreenManager.BaseScreenSize;
            BeginBatch();
            sb.Draw(table, new Rectangle(0, 0, (int)baseSize.X, (int)baseSize.Y), Color.White * TransitionAlpha);

            // Landscape: the cards land in a row. Portrait: they land in a column, with Engine under it.
            float designCardW = portrait ? 130f : 150f, designGap = portrait ? 24f : 40f;
            float cardW = designCardW * scale, cardH = cardW * FaceHeight / FaceWidth;
            float step = (portrait ? designCardW * FaceHeight / FaceWidth : designCardW) + designGap;   // from one landed card to the next, in design units
            const float fanRadius = 460f, fanStep = 0.17f;
            Vector2 fanPivot = At(designW / 2f, 175f + fanRadius);   // the fan's cards sit in the top of the screen
            float fanR = fanRadius * scale;

            float reveal = 0f;   // how far the sheen has got along the line, 0 to 1: it uncovers Engine

            for (int i = 0; i < 4; i++)
            {
                Vector2 landing = portrait
                    ? At(designW / 2f, StackTop + designCardW * FaceHeight / FaceWidth / 2f + i * step)
                    : At((designW - (4 * designCardW + 3 * designGap)) / 2f + designCardW / 2f + i * step, 300f);
                float fanAngle = (i - 1.5f) * fanStep;
                var fanPos = fanPivot + new Vector2((float)Math.Sin(fanAngle), -(float)Math.Cos(fanAngle)) * fanR;

                float start = WaveStart + i * WaveStagger;
                float landed = start + TravelTime;
                float drop = Smooth((time - i * 0.08f) / DropInTime);          // arrives from above the screen
                float u = Smooth((time - start) / TravelTime);                  // 0 in the fan, 1 on the line
                float flip = Smooth((time - start - 0.12f) / (TravelTime * 0.7f));   // 0 face down, 1 face up

                Vector2 pos = Vector2.Lerp(fanPos, landing, u);
                pos.Y -= (1f - drop) * 360f * scale;
                float roll = MathHelper.Lerp(fanAngle, 0f, u);

                // In flight a card rises, so its shadow lengthens.
                poses[i].ExtraHeight = (float)Math.Sin(Math.PI * u) * 2f + (1f - drop) * 1.2f;

                // Yaw runs 0 to 180 degrees over the flip. Past 90 the face is shown, with the yaw taken from 180 so it is not mirrored.
                bool faceUp = flip >= 0.5f;
                float yawTilt = faceUp ? flip - 1f : flip;

                // After landing the card settles with a small wobble, so the foil crosses a moving surface.
                float since = time - landed;
                // Tilt is in half turns, so 0.22 is about 40 degrees of yaw and 0.14 about 25 of pitch; it lasts through the sheen.
                float wobble = since > 0f ? (float)Math.Exp(-since * 0.6f) * (float)Math.Sin(since * 5.5f) : 0f;
                float nod = since > 0f ? (float)Math.Exp(-since * 0.6f) * (float)Math.Cos(since * 4.4f) : 0f;
                poses[i].Snap(new Vector2(yawTilt + wobble * 0.22f, nod * 0.14f), roll + wobble * 0.05f);

                // The sheen crosses a card from the moment it lands.
                float p = Smooth(since / SweepTime);
                bool sweeping = since > 0f && since < SweepTime + 0.15f;
                CardDrawEffects fx = effects[i];
                fx.Opacity = Smooth(drop * 3f) * TransitionAlpha;
                fx.FoilAdd = new Vector3(0.12f, -0.14f, -0.5f);   // a gold glint: on a cream face the blue is taken away
                fx.FoilStrength = sweeping && faceUp ? 1f : 0f;
                fx.FoilSweep = MathHelper.Lerp(0.8f, -0.8f, p);   // top left to bottom right
                if (since > 0f) reveal = Math.Max(reveal, (i + p) / 4f);

                var rect = new Rectangle((int)(pos.X - cardW / 2f), (int)(pos.Y - cardH / 2f), (int)cardW, (int)cardH);
                drawer.DrawCard(faceUp ? faces[i] : back, rect, poses[i], fx, ScreenManager.GlobalTransformation, endBatch, beginBatch);
            }

            DrawSubtitle(sb, reveal);
            DrawVersion(sb);
            sb.End();
            base.Draw(gameTime);
        }

        // The engine version in the bottom right corner, inside the table's gold frame.
        private void DrawVersion(SpriteBatch sb)
        {
            float a = Smooth((time - 0.6f) / 0.6f) * TransitionAlpha * 0.8f;
            SpriteFont font = ScreenManager.RegularFont ?? ScreenManager.Font;
            Vector2 size = font.MeasureString(versionText);
            Vector2 corner = At(designW - 44f, designH - 40f);   // the bottom right corner, inside the frame
            sb.DrawString(font, versionText, corner - size * scale, Gold * a, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        // Engine appears letter by letter, each as the sheen (reveal, 0 to 1 along the line) passes its place.
        private void DrawSubtitle(SpriteBatch sb, float reveal)
        {
            if (reveal <= 0f) return;

            SpriteFont font = subtitleFont ?? ScreenManager.BoldFont ?? ScreenManager.Font;
            float width = 0f;
            for (int i = 0; i < subtitleWidths.Length; i++) width += subtitleWidths[i];

            float subtitleY = portrait ? 1060f : 480f;
            float ruleY = subtitleY + 102f, ruleWidth = portrait ? 440f : 520f;
            float x = At(designW / 2f, 0f).X - width * scale / 2f;
            float ruleAlpha = Smooth((reveal - 0.7f) / 0.3f) * TransitionAlpha;
            if (ruleAlpha > 0f)
            {
                Vector2 ruleAt = At(designW / 2f - ruleWidth / 2f, ruleY);
                sb.Draw(rule, new Rectangle((int)ruleAt.X, (int)ruleAt.Y, (int)(ruleWidth * scale), Math.Max(1, (int)(2f * scale))), Color.White * ruleAlpha);
            }
            for (int i = 0; i < subtitleLetters.Length; i++)
            {
                float centre = (i + 0.5f) / subtitleLetters.Length;
                float a = Smooth((reveal - centre) / 0.12f + 0.5f) * TransitionAlpha;
                if (a > 0f)
                {
                    var at = new Vector2(x, At(0f, subtitleY).Y + (1f - a) * 14f * scale);
                    sb.DrawString(font, subtitleLetters[i], at, Gold * a, 0f, Vector2.Zero, subtitleScale * scale, SpriteEffects.None, 0f);
                }
                x += subtitleWidths[i] * scale;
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

        /// <summary>The table: a green radial pool of light fading to near black, inside a thin gold frame.</summary>
        private static Texture2D BuildTable(GraphicsDevice device, int w, int h)
        {
            var data = new Color[w * h];
            float cx = w * 0.5f, cy = h * 0.4f, rx = w * 0.9f, ry = h * 0.72f;   // 640, 288, 1154, 519 at 1280 x 720
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float t = (float)Math.Sqrt(dx * dx + dy * dy);
                    Color c = t < 0.55f
                        ? Color.Lerp(new Color(0x16, 0x60, 0x4A), new Color(0x0C, 0x3B, 0x2E), t / 0.55f)
                        : Color.Lerp(new Color(0x0C, 0x3B, 0x2E), new Color(0x06, 0x1A, 0x14), Math.Min(1f, (t - 0.55f) / 0.45f));

                    float frame = Coverage(1.1f - Math.Abs(RoundedBoxDistance(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 18f, h / 2f - 18f, 26f))) * 0.6f;
                    data[y * w + x] = Color.Lerp(c, new Color(0xD9, 0xB8, 0x4A), frame);
                }
            var tex = new Texture2D(device, w, h);
            tex.SetData(data);
            return tex;
        }

        /// <summary>A gold line that fades out to both ends.</summary>
        private static Texture2D BuildRule(GraphicsDevice device)
        {
            const int w = 128;
            var data = new Color[w];
            for (int x = 0; x < w; x++)
            {
                float a = 1f - Math.Abs((x + 0.5f) / w * 2f - 1f);
                data[x] = Gold * a;   // premultiplied
            }
            var tex = new Texture2D(device, w, 1);
            tex.SetData(data);
            return tex;
        }

        /// <summary>A cream card with a corner index (letter over suit), a big letter and a big suit, in black or red.</summary>
        private static Texture2D BuildFace(GraphicsDevice device, char letter, int suit)
        {
            Color ink = suit >= 2 ? Red : Ink;
            var data = new Color[FaceWidth * FaceHeight];
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f, FaceHeight / 2f, 18f);
                    float cardA = Coverage(d);
                    if (cardA <= 0f) { data[y * FaceWidth + x] = Color.Transparent; continue; }

                    Color c = Color.Lerp(Cream, CreamEdge, Coverage(1.4f - d));

                    float glyph = Math.Max(Math.Max(
                        GlyphCoverage(letter, px, py, 110f, 148f, 0.84f, 11f),
                        GlyphCoverage(letter, px, py, 30f, 38f, 0.2f, 15f)),
                        Math.Max(SuitCoverage(suit, px, py, 110f, 262f, 24f), SuitCoverage(suit, px, py, 30f, 76f, 9f)));
                    c = Color.Lerp(c, ink, glyph);
                    data[y * FaceWidth + x] = c * cardA;   // premultiplied
                }
            var tex = new Texture2D(device, FaceWidth, FaceHeight);
            tex.SetData(data);
            return tex;
        }

        /// <summary>A crimson card back: cream border, gold hairline and a dark cross-hatch.</summary>
        private static Texture2D BuildBack(GraphicsDevice device)
        {
            var data = new Color[FaceWidth * FaceHeight];
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f, FaceHeight / 2f, 18f);
                    float cardA = Coverage(d);
                    if (cardA <= 0f) { data[y * FaceWidth + x] = Color.Transparent; continue; }

                    // Cream border 9 px wide, then the crimson panel with a gold hairline just inside it.
                    float panel = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f - 9f, FaceHeight / 2f - 9f, 9f);
                    Color c = Color.Lerp(Cream, BackRed, Coverage(panel));

                    float hatchD1 = Math.Abs(((px + py) % 17f) - 8.5f), hatchD2 = Math.Abs(((px - py + 2040f) % 17f) - 8.5f);
                    float hatch = Math.Max(Coverage(0.9f - (8.5f - hatchD1)), Coverage(0.9f - (8.5f - hatchD2))) * Coverage(panel - 6f) * 0.2f;
                    c = Color.Lerp(c, Color.Black, hatch);

                    float gold = RoundedBoxDistance(px, py, FaceWidth / 2f, FaceHeight / 2f, FaceWidth / 2f - 15f, FaceHeight / 2f - 15f, 6f);
                    c = Color.Lerp(c, Gold, Coverage(1.3f - Math.Abs(gold)));
                    data[y * FaceWidth + x] = c * cardA;   // premultiplied
                }
            var tex = new Texture2D(device, FaceWidth, FaceHeight);
            tex.SetData(data);
            return tex;
        }

        // The stroke letter placed so its design box (centred on 110,154) lands on (cx, cy) at the given scale; halfThick is in design units.
        private static float GlyphCoverage(char letter, float px, float py, float cx, float cy, float scale, float halfThick)
        {
            float lx = 110f + (px - cx) / scale, ly = 154f + (py - cy) / scale;
            if (Math.Abs(lx - 110f) > 90f || Math.Abs(ly - 154f) > 100f) return 0f;
            return Coverage((halfThick - LetterDistance(letter, lx, ly)) * scale);
        }

        // 0 club, 1 spade, 2 heart, 3 diamond: coverage by 3x3 sampling of an inside test; half is the half-size in pixels.
        private static float SuitCoverage(int suit, float px, float py, float cx, float cy, float half)
        {
            if (Math.Abs(px - cx) > half * 1.3f || Math.Abs(py - cy) > half * 1.3f) return 0f;
            int hit = 0;
            for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++)
                {
                    float x = (px - 0.5f + (sx + 0.5f) / 3f - cx) / half, y = (py - 0.5f + (sy + 0.5f) / 3f - cy) / half;
                    if (InsideSuit(suit, x, y)) hit++;
                }
            return hit / 9f;
        }

        // x and y run -1 to 1 across the suit, y down.
        private static bool InsideSuit(int suit, float x, float y)
        {
            switch (suit)
            {
                case 0: // club: three circles and a stem
                    return Circle(x, y, 0f, -0.42f, 0.38f) || Circle(x, y, -0.43f, 0.1f, 0.38f) || Circle(x, y, 0.43f, 0.1f, 0.38f) || Stem(x, y, 0.1f);
                case 1: // spade: an upside-down heart and a stem
                    return Heart(x * 1.2f, y * 1.5f + 0.4f) || Stem(x, y, 0.3f);
                case 2: // heart
                    return Heart(x * 1.05f, -(y - 0.08f));
                default: // diamond
                    return Math.Abs(x) / 0.68f + Math.Abs(y) <= 1f;
            }
        }

        private static bool Circle(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

        private static bool Stem(float x, float y, float top) => y >= top && y <= 1f && Math.Abs(x) <= 0.07f + 0.25f * (y - top) / (1f - top);

        // The classic heart curve; u,v span about -1.1..1.1 and -1..1.2 with v up.
        private static bool Heart(float u, float v)
        {
            v += 0.1f;
            float a = u * u + v * v - 1f;
            return a * a * a - u * u * v * v * v <= 0f;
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
