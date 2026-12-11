using CardEngine.Fx;
using Microsoft.Xna.Framework;

namespace CardEngine.Tests
{
    /// <summary>The feel of Art-style cards as pure arithmetic: easing, lean direction, perspective, projection and shadow rules.</summary>
    public class CardMotionTests
    {
        private static readonly Rectangle Card = new Rectangle(200, 300, 154, 194);

        private static CardPose Settled(bool hovered, bool selected, Vector2 tilt)
        {
            var p = new CardPose();
            for (int i = 0; i < 200; i++) p.Step(0.05f, hovered, selected, tilt);
            return p;
        }

        // ── Pose ──────────────────────────────────────────────────────────

        [Fact]
        public void AtRest_ThereIsNoLiftAndNoLean()
        {
            var p = new CardPose();
            p.Step(0.016f, false, false, new Vector2(1, 1));
            Assert.Equal(0f, p.Height);
            Assert.Equal(Vector2.Zero, p.Tilt);
            Assert.False(p.IsLifted);
        }

        [Fact]
        public void Hovering_LiftsALittle_AndSelectedLiftsHigher()
        {
            var hovered = Settled(true, false, Vector2.Zero);
            var selected = Settled(false, true, Vector2.Zero);
            var both = Settled(true, true, Vector2.Zero);
            Assert.True(hovered.Height > 0.4f);
            Assert.True(selected.Height > hovered.Height, "selected sits higher than hovered");
            Assert.True(both.Height > selected.Height);
            Assert.True(CardMotion.LiftPixels(selected.Height) > CardMotion.LiftPixels(hovered.Height));
        }

        [Fact]
        public void Pose_EasesInGraduallyAndOut_NeverSnaps()
        {
            var p = new CardPose();
            p.Step(0.016f, true, false, Vector2.Zero);
            Assert.InRange(p.Hover, 0.05f, 0.5f);          // one 60 fps frame covers part of the way, not all of it
            for (int i = 0; i < 100; i++) p.Step(0.016f, true, false, Vector2.Zero);
            Assert.True(p.Hover > 0.99f);
            p.Step(0.016f, false, false, Vector2.Zero);
            Assert.InRange(p.Hover, 0.5f, 0.99f);          // and it eases back out
            for (int i = 0; i < 200; i++) p.Step(0.016f, false, false, Vector2.Zero);
            Assert.Equal(0f, p.Hover);
        }

        [Fact]
        public void Ease_IsFrameRateIndependent()
        {
            // Two 8 ms steps reach the same place as one 16 ms step.
            var a = new CardPose(); a.Step(0.016f, true, false, Vector2.Zero);
            var b = new CardPose(); b.Step(0.008f, true, false, Vector2.Zero); b.Step(0.008f, true, false, Vector2.Zero);
            Assert.Equal(a.Hover, b.Hover, 3);
        }

        [Fact]
        public void AStalledFrame_DoesNotSnapTheCard()
        {
            var p = new CardPose();
            p.Step(5f, true, false, Vector2.Zero);          // a 5 second hitch counts as at most MaxStep
            Assert.True(p.Hover < 0.9f);
        }

        [Fact]
        public void Lean_FollowsTheCursor_AndReleasesWhenTheMouseLeaves()
        {
            var p = new CardPose();
            for (int i = 0; i < 100; i++) p.Step(0.016f, true, false, new Vector2(0.8f, -0.5f));
            Assert.Equal(0.8f, p.Tilt.X, 2);
            Assert.Equal(-0.5f, p.Tilt.Y, 2);
            for (int i = 0; i < 200; i++) p.Step(0.016f, false, false, new Vector2(0.8f, -0.5f)); // cursor ignored when not hovered
            Assert.Equal(Vector2.Zero, p.Tilt);
            // A target beyond the card edge is clamped.
            var q = new CardPose();
            for (int i = 0; i < 200; i++) q.Step(0.016f, true, false, new Vector2(5f, -9f));
            Assert.Equal(1f, q.Tilt.X, 2);
            Assert.Equal(-1f, q.Tilt.Y, 2);
        }

        [Fact]
        public void TiltToward_IsMeasuredFromTheCentre_SoItLeansTowardAllFourEdges()
        {
            var c = new Vector2(Card.X + Card.Width / 2f, Card.Y + Card.Height / 2f);
            Assert.Equal(Vector2.Zero, CardMotion.TiltToward(Card, c));
            Assert.Equal(1f, CardMotion.TiltToward(Card, c + new Vector2(Card.Width / 2f, 0)).X, 3);   // right edge
            Assert.Equal(-1f, CardMotion.TiltToward(Card, c - new Vector2(Card.Width / 2f, 0)).X, 3);  // left edge
            Assert.Equal(-1f, CardMotion.TiltToward(Card, c - new Vector2(0, Card.Height / 2f)).Y, 3); // top edge
            Assert.Equal(1f, CardMotion.TiltToward(Card, c + new Vector2(0, Card.Height / 2f)).Y, 3);  // bottom edge
            Assert.Equal(0.5f, CardMotion.TiltToward(Card, c + new Vector2(Card.Width / 4f, 0)).X, 3); // half way out
            Assert.Equal(Vector2.Zero, CardMotion.TiltToward(Rectangle.Empty, c));
        }

        // ── Geometry ──────────────────────────────────────────────────────

        [Fact]
        public void NoLeanNoLift_ReproducesTheRectangleExactly()
        {
            var q = CardMotion.Project(Card, 0f, Vector2.Zero, Matrix.Identity, 1280, 720);
            Assert.Equal(new Vector2(Card.Left, Card.Top), q.Pixels[0]);
            Assert.Equal(new Vector2(Card.Right, Card.Top), q.Pixels[1]);
            Assert.Equal(new Vector2(Card.Right, Card.Bottom), q.Pixels[2]);
            Assert.Equal(new Vector2(Card.Left, Card.Bottom), q.Pixels[3]);
            Assert.All(q.W, w => Assert.Equal(1f, w, 4));
        }

        [Fact]
        public void ClipSpace_AgreesWithPixels_AfterTheDivideByW()
        {
            var q = CardMotion.Project(Card, 8f, new Vector2(0.7f, -0.4f), Matrix.Identity, 1280, 720);
            for (int i = 0; i < 4; i++)
            {
                float ndcX = q.Clip[i].X / q.Clip[i].W, ndcY = q.Clip[i].Y / q.Clip[i].W;
                Assert.Equal(q.Pixels[i].X, (ndcX + 1f) / 2f * 1280f, 2);
                Assert.Equal(q.Pixels[i].Y, (1f - ndcY) / 2f * 720f, 2);
                Assert.True(q.Clip[i].W > 0f);
            }
        }

        [Fact]
        public void Lift_MovesTheCardUp_ByThatManyPixels()
        {
            var q = CardMotion.Project(Card, 12f, Vector2.Zero, Matrix.Identity, 1280, 720);
            Assert.Equal(Card.Top - 12f, q.Pixels[0].Y, 3);
            Assert.Equal(Card.Bottom - 12f, q.Pixels[3].Y, 3);
            Assert.Equal(Card.Left, q.Pixels[0].X, 3);   // up only, not sideways
        }

        [Fact]
        public void CursorOnTheRight_TipsTheRightEdgeAway_AndTheLeftEdgeToward()
        {
            var q = CardMotion.Project(Card, 0f, new Vector2(1f, 0f), Matrix.Identity, 1280, 720);
            // Corners 1 and 2 are on the right: farther away (w above 1, smaller). Corners 0 and 3 are on the left: nearer.
            Assert.True(q.W[1] > 1f && q.W[2] > 1f);
            Assert.True(q.W[0] < 1f && q.W[3] < 1f);
            // So the right edge is shorter on screen than the left edge.
            float rightHeight = q.Pixels[2].Y - q.Pixels[1].Y, leftHeight = q.Pixels[3].Y - q.Pixels[0].Y;
            Assert.True(rightHeight < leftHeight);
        }

        [Theory]
        [InlineData(1f, 0f)]    // right
        [InlineData(-1f, 0f)]   // left
        [InlineData(0f, 1f)]    // bottom
        [InlineData(0f, -1f)]   // top
        public void Lean_TipsTheNearEdgeAway_InAllFourDirections(float tx, float ty)
        {
            var q = CardMotion.Project(Card, 0f, new Vector2(tx, ty), Matrix.Identity, 1280, 720);
            // The corners on the cursor's side are the farther ones.
            var cursorSide = new[] { 0, 1, 2, 3 }.Where(i =>
                (tx > 0 && (i == 1 || i == 2)) || (tx < 0 && (i == 0 || i == 3)) ||
                (ty > 0 && (i == 2 || i == 3)) || (ty < 0 && (i == 0 || i == 1))).ToList();
            var farSide = new[] { 0, 1, 2, 3 }.Except(cursorSide).ToList();
            Assert.All(cursorSide, i => Assert.True(q.W[i] > 1f, $"corner {i} should be farther"));
            Assert.All(farSide, i => Assert.True(q.W[i] < 1f, $"corner {i} should be nearer"));
        }

        [Fact]
        public void Lean_IsSymmetric_AndSmall()
        {
            var right = CardMotion.Project(Card, 0f, new Vector2(1f, 0f), Matrix.Identity, 1280, 720);
            var left = CardMotion.Project(Card, 0f, new Vector2(-1f, 0f), Matrix.Identity, 1280, 720);
            Assert.Equal(right.W[1], left.W[0], 4);                 // mirrored: the cursor's side is equally far either way
            Assert.Equal(right.W[0], left.W[1], 4);
            Assert.Equal(2f, right.W[0] + right.W[1], 3);          // one side 1 + d, the other 1 - d
            // At the edge the lean stays modest: a card never shrinks or grows by more than 12%.
            foreach (var w in right.W) Assert.InRange(w, 0.88f, 1.12f);
        }

        [Fact]
        public void TheGlobalTransform_IsAppliedToThePixels()
        {
            var scale = Matrix.CreateScale(2f, 2f, 1f);
            var q = CardMotion.Project(Card, 0f, Vector2.Zero, scale, 2560, 1440);
            Assert.Equal(Card.Left * 2f, q.Pixels[0].X, 3);
            Assert.Equal(Card.Bottom * 2f, q.Pixels[3].Y, 3);
            // The same card in clip space is the same wherever the window is scaled to.
            var baseQ = CardMotion.Project(Card, 0f, Vector2.Zero, Matrix.Identity, 1280, 720);
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(baseQ.Clip[i].X, q.Clip[i].X, 4);
                Assert.Equal(baseQ.Clip[i].Y, q.Clip[i].Y, 4);
            }
        }

        // ── Shadow ────────────────────────────────────────────────────────

        [Fact]
        public void TheShadow_FallsFurtherAsTheCardRises_AndFades()
        {
            var rest = CardMotion.ShadowOffset(0f);
            var hover = CardMotion.ShadowOffset(0.5f);
            var selected = CardMotion.ShadowOffset(1f);
            Assert.True(hover.Y > rest.Y && selected.Y > hover.Y, "a selected card's shadow is displaced more");
            Assert.True(hover.X > rest.X && selected.X > hover.X);
            Assert.True(CardMotion.ShadowSpread(1f) > CardMotion.ShadowSpread(0f));
            Assert.True(CardMotion.ShadowAlpha(1f) < CardMotion.ShadowAlpha(0f));
            Assert.InRange(CardMotion.ShadowAlpha(10f), 0.2f, 0.46f);   // never vanishes
        }

        [Fact]
        public void Light_BrightensTheSideThatTipsUp()
        {
            Assert.Equal(new Vector2(-1f, 0f), CardMotion.LightFromTilt(new Vector2(1f, 0f)));
            Assert.Equal(Vector2.Zero, CardMotion.LightFromTilt(Vector2.Zero));
        }

        [Fact]
        public void ProjectInto_MatchesProject()
        {
            var rect = new Rectangle(100, 80, 150, 210);
            var tilt = new Vector2(0.6f, -0.4f);
            var expected = CardMotion.Project(rect, 6f, tilt, Matrix.Identity, 1280, 720, 30f, roll: 0.2f);
            var clip = new Vector4[4];
            var pixels = new Vector2[4];
            var w = new float[4];
            CardMotion.ProjectInto(clip, pixels, w, rect, 6f, tilt, Matrix.Identity, 1280, 720, 30f, roll: 0.2f);
            Assert.Equal(expected.Clip, clip);
            Assert.Equal(expected.Pixels, pixels);
            Assert.Equal(expected.W, w);
        }

        [Fact]
        public void Snap_SetsTheLeanAndSwayAtOnce()
        {
            var pose = new CardPose();
            pose.Snap(new Vector2(0.5f, -0.25f), 0.3f);
            Assert.Equal(new Vector2(0.5f, -0.25f), pose.Tilt);
            Assert.Equal(0.3f, pose.Roll);
            Assert.True(pose.IsLifted);
        }
    }
}
