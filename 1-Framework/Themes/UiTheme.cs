//-----------------------------------------------------------------------------
// UiTheme.cs
//
// A named look for a game's chrome: palette, font set and table art. A null
// asset name means "use the game's built-in asset", which is how the Classic
// theme keeps every existing game looking exactly as it did.
//-----------------------------------------------------------------------------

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
    }
}
