//-----------------------------------------------------------------------------
// CardGlyphSet.cs
//
// The textures a card face is composed from: a face background, four suits and
// thirteen ranks, all white so they can be tinted. Loaded from
// Images/Cards/{folder}/ with any missing glyph taken from Images/Cards/Default/,
// so a theme only supplies the glyphs it changes.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace CardEngine
{
    public sealed class CardGlyphSet
    {
        public const string DefaultFolder = "Default";

        private static readonly CardSuit[] SuitOrder = { CardSuit.Heart, CardSuit.Diamond, CardSuit.Club, CardSuit.Spade };

        private static readonly CardValue[] RankOrder =
        {
            CardValue.Ace, CardValue.Two, CardValue.Three, CardValue.Four, CardValue.Five, CardValue.Six, CardValue.Seven,
            CardValue.Eight, CardValue.Nine, CardValue.Ten, CardValue.Jack, CardValue.Queen, CardValue.King
        };

        private static readonly string[] SuitNames = { "heart", "diamond", "club", "spade" };
        private static readonly string[] RankNames = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

        /// <summary>The four standard suits, in the order the glyph files are indexed.</summary>
        public static System.Collections.Generic.IReadOnlyList<CardSuit> Suits => SuitOrder;

        /// <summary>The thirteen ranks, Ace to King.</summary>
        public static System.Collections.Generic.IReadOnlyList<CardValue> Ranks => RankOrder;

        private readonly Texture2D[] suits = new Texture2D[4];
        private readonly Texture2D[] ranks = new Texture2D[13];

        /// <summary>The card face background.</summary>
        public Texture2D Front { get; private set; }

        private CardGlyphSet() { }

        /// <summary>The file name (no extension) of the glyph for a suit, or null when it is not a single standard suit.</summary>
        public static string SuitName(CardSuit suit)
        {
            int i = Array.IndexOf(SuitOrder, suit);
            return i < 0 ? null : SuitNames[i];
        }

        /// <summary>The file name (no extension) of the glyph for a rank, or null for a joker or a combined value.</summary>
        public static string RankName(CardValue value)
        {
            int i = Array.IndexOf(RankOrder, value);
            return i < 0 ? null : RankNames[i];
        }

        public Texture2D GetSuit(CardSuit suit)
        {
            int i = Array.IndexOf(SuitOrder, suit);
            return i < 0 ? null : suits[i];
        }

        public Texture2D GetRank(CardValue value)
        {
            int i = Array.IndexOf(RankOrder, value);
            return i < 0 ? null : ranks[i];
        }

        /// <summary>
        /// Loads the glyphs of a theme folder, falling back per glyph to the Default folder.
        /// The textures belong to <paramref name="content"/>; do not dispose them.
        /// </summary>
        public static CardGlyphSet Load(ContentManager content, string folder)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            string themeFolder = string.IsNullOrEmpty(folder) ? DefaultFolder : folder;

            var set = new CardGlyphSet { Front = LoadGlyph(content, themeFolder, "front") };
            for (int i = 0; i < SuitNames.Length; i++) set.suits[i] = LoadGlyph(content, themeFolder, SuitNames[i]);
            for (int i = 0; i < RankNames.Length; i++) set.ranks[i] = LoadGlyph(content, themeFolder, RankNames[i]);
            return set;
        }

        private static Texture2D LoadGlyph(ContentManager content, string folder, string name)
        {
            if (!string.Equals(folder, DefaultFolder, StringComparison.OrdinalIgnoreCase))
            {
                try { return content.Load<Texture2D>($"Images/Cards/{folder}/{name}"); }
                catch (ContentLoadException) { /* this theme does not override the glyph */ }
            }
            return content.Load<Texture2D>($"Images/Cards/{DefaultFolder}/{name}");
        }
    }
}
