//-----------------------------------------------------------------------------
// CardMotion.cs
//
// The feel of an card (hover lift, lean toward the cursor, selected
// lift, shadow) as pure arithmetic: how a card's pose eases toward its target
// and where the four corners of its quad land on screen. No graphics here, so
// the geometry is covered by headless tests. Presentation only: nothing in this
// file reads or changes the rules, and it never touches the match's random
// source.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;

namespace CardEngine.Fx
{
    /// <summary>The visual state of one card: eased hover, eased selection and the eased lean toward the cursor.</summary>
    public sealed class CardPose
    {
        /// <summary>0 at rest, 1 with the mouse over the card (desktop only).</summary>
        public float Hover { get; private set; }

        /// <summary>0 not selected, 1 selected.</summary>
        public float Selected { get; private set; }

        /// <summary>
        /// The lean, each axis -1 to 1: x is positive when the cursor is right of the card's centre, y when it is
        /// below. Measured from the centre, so the card leans toward all four edges.
        /// </summary>
        public Vector2 Tilt { get; private set; }

        /// <summary>The frame this pose was last used on, so unused poses can be dropped.</summary>
        public long LastFrame { get; set; }

        /// <summary>
        /// The in-plane sway, in radians, positive clockwise (the top of the card swings right). Zero at rest; it follows the
        /// direction a carried card is being moved.
        /// </summary>
        public float Roll { get; private set; }

        /// <summary>Where the card was last drawn (base resolution), so input can find it again: the grab point of a drag.</summary>
        public Rectangle LastRect { get; set; }

        /// <summary>How high the card sits: hovered is a little up, selected is higher, both is highest.</summary>
        public float Height => Hover * CardMotion.HoverHeight + Selected * CardMotion.SelectedHeight + ExtraHeight;

        /// <summary>Extra height set by the caller for a card in flight (the dealing animation): it rises mid-flight, so the shadow lengthens, and sets back to 0 on landing.</summary>
        public float ExtraHeight { get; set; }

        /// <summary>True while any lift is left to ease out, so the card still needs the quad path.</summary>
        public bool IsLifted => Height > 0.002f || Tilt.LengthSquared() > 0.0001f || Math.Abs(Roll) > 0.001f;

        /// <summary>
        /// A card being carried by the pointer: held at its highest, swaying in the direction it is being moved.
        /// <paramref name="velocity"/> is the pointer's smoothed velocity in base pixels per second.
        /// </summary>
        public void StepCarried(float deltaSeconds, Vector2 velocity)
        {
            CardMotion.SwayFromVelocity(velocity, out Vector2 tilt, out float roll);
            Step(deltaSeconds, hovered: true, selected: true, tiltTarget: tilt, rollTarget: roll);
        }

        /// <summary>Sets the lean and sway directly (a scripted pose such as an intro animation), skipping the easing.</summary>
        public void Snap(Vector2 tilt, float roll)
        {
            Tilt = tilt;
            Roll = roll;
        }

        /// <summary>Eases toward the targets. <paramref name="tiltTarget"/> only matters while hovered.</summary>
        public void Step(float deltaSeconds, bool hovered, bool selected, Vector2 tiltTarget, float rollTarget = 0f)
        {
            float dt = MathHelper.Clamp(deltaSeconds, 0f, CardMotion.MaxStep);
            Hover += ((hovered ? 1f : 0f) - Hover) * CardMotion.Ease(dt, CardMotion.HoverRate);
            Selected += ((selected ? 1f : 0f) - Selected) * CardMotion.Ease(dt, CardMotion.SelectRate);

            Vector2 target = hovered
                ? new Vector2(MathHelper.Clamp(tiltTarget.X, -1f, 1f), MathHelper.Clamp(tiltTarget.Y, -1f, 1f))
                : Vector2.Zero;
            Tilt += (target - Tilt) * CardMotion.Ease(dt, CardMotion.TiltRate);

            Roll += (rollTarget - Roll) * CardMotion.Ease(dt, CardMotion.RollRate);
            if (rollTarget == 0f && Math.Abs(Roll) < 0.0005f) Roll = 0f;

            if (!hovered && Tilt.LengthSquared() < 1e-6f) Tilt = Vector2.Zero; // settle exactly at rest, not asymptotically
            if (Hover < 0.001f && !hovered) Hover = 0f;
            if (Selected < 0.001f && !selected) Selected = 0f;
        }
    }

    /// <summary>Where the four corners of a card's quad land: clip-space positions for the shader and screen pixels for tests.</summary>
    public readonly struct CardQuadCorners
    {
        /// <summary>Top-left, top-right, bottom-right, bottom-left, as clip-space x, y, z, w (w carries the perspective).</summary>
        public Vector4[] Clip { get; init; }

        /// <summary>The same corners as window pixels after perspective.</summary>
        public Vector2[] Pixels { get; init; }

        /// <summary>The perspective divisor per corner: above 1 is farther from the viewer (smaller).</summary>
        public float[] W { get; init; }
    }

    public static class CardMotion
    {
        // Feel (tunable; all provisional until you try it).
        public const float HoverHeight = 0.5f;       // a hovered card sits at half a "unit"
        public const float SelectedHeight = 1.0f;    // a selected card sits at one unit (higher than hovered)
        public const float LiftPixelsPerUnit = 12f;  // hover lifts 6 px, selected 12 px, both 18 px (at the 1280x720 base size)
        public const float MaxTiltDegrees = 9f;      // the lean at the card's edge
        public const float CameraDistance = 700f;    // perspective distance in base pixels: smaller leans look steeper
        public const float HoverRate = 16f;          // per second: how quickly the lift eases in and out
        public const float SelectRate = 12f;
        public const float TiltRate = 18f;
        public const float RollRate = 10f;
        public const float MaxRollDegrees = 10f;     // the sway of a carried card at full speed
        public const float RollSpeed = 1400f;        // base pixels per second at which the sway reaches its maximum
        public const float SwayTiltSpeed = 2200f;    // base pixels per second at which the lean reaches its maximum
        public const float SwayTiltScale = 0.7f;     // how much of the full lean a fast-moving carried card gets
        public const float MaxStep = 0.1f;           // never ease by more than this in one frame (a stalled frame must not snap)

        /// <summary>The share of the way to the target covered in a frame (frame-rate independent).</summary>
        public static float Ease(float deltaSeconds, float rate) => 1f - (float)Math.Exp(-rate * Math.Max(0f, deltaSeconds));

        public static float LiftPixels(float height) => LiftPixelsPerUnit * height;

        /// <summary>
        /// The sway of a carried card from the pointer's velocity: the top of the card swings in the direction of travel (a
        /// roll), and the card leans a little the same way. Both ease off to nothing when the pointer is still.
        /// </summary>
        public static void SwayFromVelocity(Vector2 velocity, out Vector2 tilt, out float roll)
        {
            roll = MathHelper.ToRadians(MaxRollDegrees) * MathHelper.Clamp(velocity.X / RollSpeed, -1f, 1f);
            tilt = new Vector2(MathHelper.Clamp(velocity.X / SwayTiltSpeed, -1f, 1f), MathHelper.Clamp(velocity.Y / SwayTiltSpeed, -1f, 1f)) * SwayTiltScale;
        }

        /// <summary>Where the shadow falls relative to the card: a little down and right at rest, further as the card rises.</summary>
        public static Vector2 ShadowOffset(float height) => new Vector2(2f + 7f * height, 3f + 12f * height);

        /// <summary>The soft edge around the shadow, in base pixels beyond the card edge: it widens as the card rises.</summary>
        public static float ShadowSpread(float height) => 5f + 8f * height;

        /// <summary>Higher cards cast a fainter shadow.</summary>
        public static float ShadowAlpha(float height) => MathHelper.Clamp(0.46f - 0.07f * height, 0.2f, 0.46f);

        /// <summary>A light direction from the lean, so the face brightens on the side that tips up and dims on the other.</summary>
        public static Vector2 LightFromTilt(Vector2 tilt) => new Vector2(-tilt.X, -tilt.Y);

        /// <summary>
        /// Projects a card's quad. The card stands up by <paramref name="lift"/> pixels and leans: for a positive
        /// tilt.x the right edge goes away from the viewer (smaller) and the left comes toward it, so the card
        /// leans toward a cursor on its right; the same for tilt.y and the bottom edge. The lean is measured from
        /// the card's centre, so it tips toward all four edges.
        /// </summary>
        public static CardQuadCorners Project(Rectangle rect, float lift, Vector2 tilt, Matrix transform, int viewportWidth, int viewportHeight,
                                              float maxTiltDegrees = MaxTiltDegrees, float distance = CameraDistance, float roll = 0f)
        {
            var clip = new Vector4[4];
            var pixels = new Vector2[4];
            var ws = new float[4];
            ProjectInto(clip, pixels, ws, rect, lift, tilt, transform, viewportWidth, viewportHeight, maxTiltDegrees, distance, roll);
            return new CardQuadCorners { Clip = clip, Pixels = pixels, W = ws };
        }

        /// <summary>
        /// The same projection as <see cref="Project"/> but written into caller-owned arrays of four (no allocation), for
        /// per-frame drawing. <paramref name="pixels"/> and <paramref name="w"/> may be null when not needed.
        /// </summary>
        public static void ProjectInto(Vector4[] clip, Vector2[] pixels, float[] w, Rectangle rect, float lift, Vector2 tilt, Matrix transform,
                                       int viewportWidth, int viewportHeight, float maxTiltDegrees = MaxTiltDegrees, float distance = CameraDistance, float roll = 0f)
        {
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f - lift;
            float hw = rect.Width / 2f, hh = rect.Height / 2f;

            float yaw = MathHelper.ToRadians(maxTiltDegrees) * MathHelper.Clamp(tilt.X, -1f, 1f);
            float pitch = MathHelper.ToRadians(maxTiltDegrees) * MathHelper.Clamp(tilt.Y, -1f, 1f);
            float sinYaw = (float)Math.Sin(yaw), cosYaw = (float)Math.Cos(yaw);
            float sinPitch = (float)Math.Sin(pitch), cosPitch = (float)Math.Cos(pitch);

            // The in-plane sway turns the card about its centre before it leans.
            float cosRoll = (float)Math.Cos(roll), sinRoll = (float)Math.Sin(roll);

            for (int i = 0; i < 4; i++)
            {
                float lx = (i == 0 || i == 3) ? -hw : hw;
                float ly = (i < 2) ? -hh : hh;
                float x = lx * cosRoll - ly * sinRoll, y = lx * sinRoll + ly * cosRoll;
                float z = x * sinYaw + y * sinPitch;        // positive z is away from the viewer
                float wi = Math.Max(0.2f, 1f + z / distance);
                var basePoint = new Vector2(cx + x * cosYaw / wi, cy + y * cosPitch / wi);

                Vector2 px = Vector2.Transform(basePoint, transform);
                float ndcX = px.X / viewportWidth * 2f - 1f;
                float ndcY = 1f - px.Y / viewportHeight * 2f;

                // The position is already divided by w, so multiply it back for the GPU's perspective-correct interpolation.
                clip[i] = new Vector4(ndcX * wi, ndcY * wi, 0.5f * wi, wi);
                if (pixels != null) pixels[i] = px;
                if (w != null) w[i] = wi;
            }
        }

        /// <summary>The corners of a flat (untilted) quad covering a rectangle, used for the shadow and glow.</summary>
        public static CardQuadCorners ProjectFlat(Rectangle rect, Matrix transform, int viewportWidth, int viewportHeight) =>
            Project(rect, 0f, Vector2.Zero, transform, viewportWidth, viewportHeight);

        /// <summary>The lean toward a cursor, measured from the card's centre and clamped to -1..1 on each axis.</summary>
        public static Vector2 TiltToward(Rectangle rect, Vector2 cursor)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return Vector2.Zero;
            float x = (cursor.X - (rect.X + rect.Width / 2f)) / (rect.Width / 2f);
            float y = (cursor.Y - (rect.Y + rect.Height / 2f)) / (rect.Height / 2f);
            return new Vector2(MathHelper.Clamp(x, -1f, 1f), MathHelper.Clamp(y, -1f, 1f));
        }
    }
}
