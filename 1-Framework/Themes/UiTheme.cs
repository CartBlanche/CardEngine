//-----------------------------------------------------------------------------
// UiTheme.cs
//
// A named look for a game's chrome: palette, font set and table art. A null
// asset name means "use the game's built-in asset", which is how the Classic
// theme keeps every existing game looking exactly as it did.
//-----------------------------------------------------------------------------

using Microsoft.Xna.Framework;

namespace CardEngine
{
    /// <summary>
    /// A game's UI theme. Card backs are not part of it: they stay a separate choice
    /// (the <c>string theme</c> that <see cref="CardsGame"/> and <see cref="GameTable"/> already take).
    /// </summary>
    public sealed class UiTheme
    {
        /// <summary>The id of the built-in theme that matches the original look.</summary>
        public const string ClassicId = "Classic";

        /// <summary>The id of the built-in Velvet Noir theme.</summary>
        public const string VelvetNoirId = "VelvetNoir";

        /// <summary>Stable, invariant id that is saved in settings. Never localised.</summary>
        public string Id { get; }

        /// <summary>Key of the localised display name in the game's resources.</summary>
        public string NameResourceKey { get; }

        public UiPalette Palette { get; }

        /// <summary>Content folder of the font set (Fonts/{FontSet}/Regular, Bold, Menu), or null for the game's own fonts.</summary>
        public string FontSet { get; }

        /// <summary>Content path of the table cloth texture, or null for the game's own.</summary>
        public string TableTexture { get; }

        /// <summary>Content path of the bet ring texture, or null for the game's own.</summary>
        public string RingTexture { get; }

        /// <summary>Content path of a plain, full-bleed backdrop for menu screens (Settings, About, Lobby, Session Browser), or null for the game's own.</summary>
        public string MenuBackground { get; }

        /// <summary>Content path of the main menu backdrop (the menu backdrop plus the game's title), or null for the game's own.</summary>
        public string TitleBackground { get; }

        /// <summary>True when <see cref="ButtonFont"/> has Cyrillic glyphs. Without them, Russian keeps the game's own button font.</summary>
        public bool ButtonFontCyrillic { get; }

        /// <summary>Content path of the button label SpriteFont, or null to use the game's own. CJK languages ignore it.</summary>
        public string ButtonFont { get; }

        public UiTheme(string id, string nameResourceKey, UiPalette palette,
            string fontSet = null, string tableTexture = null, string ringTexture = null, string buttonFont = null,
            string menuBackground = null, string titleBackground = null, bool buttonFontCyrillic = false)
        {
            Id = id ?? throw new System.ArgumentNullException(nameof(id));
            NameResourceKey = nameResourceKey;
            Palette = palette;
            FontSet = fontSet;
            TableTexture = tableTexture;
            RingTexture = ringTexture;
            ButtonFont = buttonFont;
            MenuBackground = menuBackground;
            ButtonFontCyrillic = buttonFontCyrillic;
            TitleBackground = titleBackground;
        }

        /// <summary>The table texture content path to load: this theme's own, or <paramref name="fallback"/> when it has none.</summary>
        public string ResolveTableTexture(string fallback) => TableTexture ?? fallback;

        /// <summary>The built-in theme: the original palette, fonts and art.</summary>
        public static UiTheme Classic { get; } = new UiTheme(ClassicId, "ThemeClassic", UiPalette.Classic);

        /// <summary>
        /// A dark, gold-accented look on a velvet table. The table art ships with CardEngine.Core
        /// (<c>Images/Themes/VelvetNoir/table</c>, add it to your game's content). A game opts in with
        /// <c>UiThemeCatalog.Register(UiTheme.VelvetNoir)</c> and <c>UiThemeCatalog.SetDefault(UiTheme.VelvetNoirId)</c>.
        /// </summary>
        public static UiTheme VelvetNoir { get; } = new UiTheme(VelvetNoirId, "ThemeVelvetNoir",
            new UiPalette(
                Text: new Color(0xF4, 0xEF, 0xE2), Muted: new Color(0xCF, 0xC6, 0xAA),
                Accent: new Color(0xE6, 0xC7, 0x5A), AccentText: new Color(0x1A, 0x14, 0x05),
                Good: new Color(0x8F, 0xE3, 0xB8), Bad: new Color(0xFF, 0x8A, 0x8A),
                PanelFill: Color.Black * 0.45f, PanelBorder: new Color(0xD9, 0xB8, 0x4A) * 0.4f,
                BarFill: Color.Black * 0.65f, Highlight: new Color(0xD9, 0xB8, 0x4A), Active: new Color(0xFF, 0x6B, 0x6B),
                NpcName: new Color(0xE6, 0xC7, 0x5A), HumanName: new Color(0x9E, 0xE8, 0xF0),
                HostName: new Color(0x8F, 0xE3, 0xB8), Ring: new Color(0xD9, 0xB8, 0x4A),
                Info: new Color(0x7F, 0xB8, 0xE6), Warn: new Color(0xE8, 0x93, 0x5A)),
            tableTexture: "Images/Themes/VelvetNoir/table");
    }
}
