//-----------------------------------------------------------------------------
// UiPalette.cs
//
// The colours a game's chrome (menus, panels, status text) draws with. Plain
// data, no graphics device, so it is safe to build anywhere and to unit test.
//-----------------------------------------------------------------------------

using Microsoft.Xna.Framework;

namespace CardEngine
{
    /// <summary>The colours of a UI theme. Immutable, so it can be shared and read every frame without allocating.</summary>
    public readonly record struct UiPalette(
        Color Text,
        Color Muted,
        Color Accent,
        Color AccentText,
        Color Good,
        Color Bad,
        Color PanelFill,
        Color PanelBorder,
        Color BarFill,
        Color Highlight,
        Color Active,
        Color NpcName,
        Color HumanName,
        Color HostName,
        Color Ring,
        Color? Info = null,
        Color? Warn = null)
    {
        /// <summary>Fill for a neutral secondary action (Double): <see cref="Info"/>, or <see cref="Accent"/> when the theme sets none.</summary>
        public Color InfoColor => Info ?? Accent;

        /// <summary>Fill for a cautionary action (Split): <see cref="Warn"/>, or <see cref="Highlight"/> when the theme sets none.</summary>
        public Color WarnColor => Warn ?? Highlight;

        /// <summary>The look the games had before themes existed. No visual change for a game that never picks another theme.</summary>
        public static UiPalette Classic { get; } = new UiPalette(
            Text: Color.White,
            Muted: Color.Gray,
            Accent: Color.Yellow,
            AccentText: Color.Black,
            Good: Color.LightGreen,
            Bad: Color.Red,
            PanelFill: Color.Black * 0.45f,
            PanelBorder: Color.White * 0.35f,
            BarFill: Color.Black * 0.65f,
            Highlight: Color.Gold,
            Active: Color.Red,
            NpcName: Color.Yellow,
            HumanName: Color.Cyan,
            HostName: Color.LightGreen,
            Ring: Color.White,
            Info: Color.Cyan,
            Warn: Color.Yellow);
    }
}
