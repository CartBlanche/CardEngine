//-----------------------------------------------------------------------------
// UiBackdrop.cs
//
// The themed full-screen backdrop for menu screens. Looks the texture up once per
// theme and keeps it, so calling Get every frame allocates nothing. Returns null
// for Classic (and any theme without one), meaning "draw what you always drew".
//-----------------------------------------------------------------------------

using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine
{
    public enum UiBackdropKind
    {
        /// <summary>Plain backdrop for Settings, About, Lobby and Session Browser.</summary>
        Menu,
        /// <summary>Main menu backdrop with the game's title.</summary>
        Title
    }

    public static class UiBackdrop
    {
        private static UiTheme menuTheme, titleTheme;
        private static ContentManager menuOwner, titleOwner;
        private static Texture2D menuTexture, titleTexture;

        /// <summary>The current theme's backdrop of this kind, or null when it has none. Call from the main thread.</summary>
        public static Texture2D Get(ContentManager content, UiBackdropKind kind)
        {
            UiTheme theme = UiThemeCatalog.Current;
            if (kind == UiBackdropKind.Menu)
                return Resolve(content, theme, theme.MenuBackground, ref menuTheme, ref menuOwner, ref menuTexture);
            return Resolve(content, theme, theme.TitleBackground, ref titleTheme, ref titleOwner, ref titleTexture);
        }

        private static Texture2D Resolve(ContentManager content, UiTheme theme, string path,
            ref UiTheme cachedTheme, ref ContentManager cachedOwner, ref Texture2D cachedTexture)
        {
            if (ReferenceEquals(cachedTheme, theme) && ReferenceEquals(cachedOwner, content))
                return cachedTexture;

            cachedTheme = theme;
            cachedOwner = content;
            cachedTexture = null;
            if (path != null && content != null)
            {
                try { cachedTexture = content.Load<Texture2D>(path); }
                catch (ContentLoadException) { cachedTexture = null; }
            }
            return cachedTexture;
        }
    }
}
