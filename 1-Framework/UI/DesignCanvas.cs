using System;
using Microsoft.Xna.Framework;

namespace CardEngine
{
    /// <summary>
    /// A layout drawn on a fixed design canvas (say 1280 x 720) that is scaled to fit a game's base screen size and
    /// centred in it. Points on the canvas map to base screen coordinates with <see cref="At"/>.
    /// </summary>
    public readonly struct DesignCanvas
    {
        public float Width { get; }
        public float Height { get; }
        public float Scale { get; }
        public float OriginX { get; }
        public float OriginY { get; }

        public DesignCanvas(Vector2 baseSize, float designWidth, float designHeight)
        {
            Width = designWidth;
            Height = designHeight;
            Scale = Math.Min(baseSize.X / designWidth, baseSize.Y / designHeight);
            OriginX = (baseSize.X - designWidth * Scale) / 2f;
            OriginY = (baseSize.Y - designHeight * Scale) / 2f;
        }

        /// <summary>True when a base size is taller than it is wide.</summary>
        public static bool IsPortrait(Vector2 baseSize) => baseSize.Y > baseSize.X;

        /// <summary>The canvas that suits a base size: 1280 x 720 for a landscape game, 720 x 1280 for a portrait one.</summary>
        public static DesignCanvas ForBaseSize(Vector2 baseSize) =>
            IsPortrait(baseSize) ? new DesignCanvas(baseSize, 720f, 1280f) : new DesignCanvas(baseSize, 1280f, 720f);

        /// <summary>A point on the design canvas, in base screen coordinates.</summary>
        public Vector2 At(float x, float y) => new Vector2(OriginX + x * Scale, OriginY + y * Scale);
    }
}
