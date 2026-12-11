//-----------------------------------------------------------------------------
// UiThemeCatalog.cs
//
// The themes a game offers and the one in use. A game registers its themes once
// at start-up; everything else reads Current. An unknown id falls back to
// Classic, so a settings file from another version never breaks loading.
//-----------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace CardEngine
{
    public static class UiThemeCatalog
    {
        private static readonly Dictionary<string, UiTheme> themes = new Dictionary<string, UiTheme>(StringComparer.OrdinalIgnoreCase)
        {
            [UiTheme.ClassicId] = UiTheme.Classic
        };

        private static readonly List<UiTheme> ordered = new List<UiTheme> { UiTheme.Classic };

        private static UiTheme defaultTheme = UiTheme.Classic;

        /// <summary>
        /// The theme an unknown or missing id falls back to. Classic until a game that has moved on from it calls <see cref="SetDefault"/>;
        /// Classic then drops out of <see cref="Selectable"/>, but stays registered for games that still use it.
        /// </summary>
        public static UiTheme Default => defaultTheme;

        /// <summary>Makes a registered theme the fallback for unknown ids. An unregistered id is ignored.</summary>
        public static void SetDefault(string id)
        {
            if (id != null && themes.TryGetValue(id, out UiTheme theme))
                defaultTheme = theme;
        }

        /// <summary>The themes a player can pick: every registered theme, except Classic once something else is the default.</summary>
        public static IReadOnlyList<UiTheme> Selectable
        {
            get
            {
                if (ReferenceEquals(defaultTheme, UiTheme.Classic)) return ordered;
                var list = new List<UiTheme>(ordered.Count);
                foreach (UiTheme t in ordered)
                    if (!ReferenceEquals(t, UiTheme.Classic)) list.Add(t);
                return list;
            }
        }

        /// <summary>The theme currently in use. Read it each frame; it never allocates.</summary>
        public static UiTheme Current { get; private set; } = UiTheme.Classic;

        /// <summary>Every registered theme, Classic first, in registration order.</summary>
        public static IReadOnlyList<UiTheme> All => ordered;

        /// <summary>Adds a theme, or replaces one with the same id. Classic cannot be replaced.</summary>
        public static void Register(UiTheme theme)
        {
            if (theme == null) throw new ArgumentNullException(nameof(theme));
            if (string.Equals(theme.Id, UiTheme.ClassicId, StringComparison.OrdinalIgnoreCase)) return;

            if (themes.TryGetValue(theme.Id, out UiTheme existing))
                ordered[ordered.IndexOf(existing)] = theme;
            else
                ordered.Add(theme);
            themes[theme.Id] = theme;
        }

        /// <summary>The theme with this id, or Classic when the id is null, empty or unknown.</summary>
        public static UiTheme Get(string id) =>
            id != null && themes.TryGetValue(id, out UiTheme theme) ? theme : defaultTheme;

        /// <summary>True when a theme with this id is registered.</summary>
        public static bool Contains(string id) => id != null && themes.ContainsKey(id);

        /// <summary>Makes the theme with this id current (Classic when unknown) and returns it.</summary>
        public static UiTheme Select(string id) => Current = Get(id);
    }
}
