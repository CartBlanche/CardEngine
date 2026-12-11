//-----------------------------------------------------------------------------
// StampFx.cs
//
// A rubber stamp slamming onto a screen: it starts big and see-through (close to
// the camera), falls onto the UI, and on the impact the screen shakes a little.
// The timing is plain maths on one float, so it allocates nothing and is unit
// tested without a graphics device. Same feel as the Messiah "Unworthy" stamp.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;

namespace CardEngine
{
    public sealed class StampFx
    {
        /// <summary>Seconds from released to the impact.</summary>
        public const float FallTime = 0.32f;
        /// <summary>How long the shake lasts after the impact.</summary>
        public const float ShakeTime = 0.5f;

        private float t = -1f;

        public bool Started => t >= 0f;

        /// <summary>Starts the fall once; later calls do nothing until <see cref="Reset"/>.</summary>
        public void StartOnce() { if (t < 0f) t = 0f; }

        public void Reset() => t = -1f;

        public void Update(float dt) { if (t >= 0f) t += dt; }

        /// <summary>Seconds since the impact (negative while it is still falling, -1 before it starts).</summary>
        public float SinceImpact => t < 0f ? -1f : t - FallTime;

        public bool HasLanded => t >= FallTime;

        /// <summary>1 once settled; larger while it falls, with a quick bounce on the impact.</summary>
        public float Scale
        {
            get
            {
                if (t < 0f) return 1f;
                float p = MathHelper.Clamp(t / FallTime, 0f, 1f);
                float settle = t > FallTime ? 0.06f * (float)Math.Exp(-(t - FallTime) * 14f) * (float)Math.Cos((t - FallTime) * 40f) : 0f;
                return 1f + (1f - p * p) * 2.2f + settle;
            }
        }

        /// <summary>0 before it starts, fading up as it falls, 1 on the impact.</summary>
        public float Fade => t < 0f ? 0f : MathHelper.Clamp(t / (FallTime * 0.7f), 0f, 1f);

        /// <summary>How far the screen is knocked, in design units. Zero before the impact and after the shake.</summary>
        public Vector2 Shake
        {
            get
            {
                float s = SinceImpact;
                if (s < 0f || s > ShakeTime) return Vector2.Zero;
                float k = 1f - s / ShakeTime, amp = 7f * k * k;
                return new Vector2((float)Math.Sin(s * 95f), (float)Math.Cos(s * 83f + 1f)) * amp;
            }
        }
    }
}
