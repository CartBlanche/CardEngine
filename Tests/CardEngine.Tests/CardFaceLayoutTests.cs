namespace CardEngine.Tests
{
    public class CardFaceLayoutTests
    {
        [Fact]
        public void SuitRect_IsSquare_AndCentredAtTheLayoutPoint()
        {
            var layout = CardFaceLayout.Default;
            Rectangle r = layout.SuitRect(160, 212);
            Assert.Equal(r.Width, r.Height);
            Assert.InRange(Math.Abs(160 * layout.SuitCenterX - (r.X + r.Width / 2f)), 0f, 1f);
            Assert.InRange(Math.Abs(212 * layout.SuitCenterY - (r.Y + r.Height / 2f)), 0f, 1f);
        }

        [Fact]
        public void SuitRect_StaysInsideTheCard_AtEverySize()
        {
            foreach ((int w, int h) in new[] { (80, 106), (160, 212), (240, 318), (71, 96) })
            {
                Rectangle r = CardFaceLayout.Default.SuitRect(w, h);
                Assert.True(r.X >= 0 && r.Y >= 0 && r.Right <= w && r.Bottom <= h, $"{w}x{h}: {r}");
            }
        }

        [Fact]
        public void RankRect_KeepsTheGlyphAspectRatio()
        {
            Rectangle r = CardFaceLayout.Default.RankRect(160, 212, glyphWidth: 100, glyphHeight: 50);
            Assert.Equal(2f, r.Width / (float)r.Height, 1);
        }

        [Fact]
        public void RankRect_AndSuitRect_DoNotOverlap_ForTheWidestRank()
        {
            // "10" is the widest rank; the glyph set draws it about 1.2 times as wide as it is tall at the frame height.
            var layout = CardFaceLayout.Default;
            foreach ((int w, int h) in new[] { (80, 106), (160, 212) })
            {
                Rectangle rank = layout.RankRect(w, h, glyphWidth: 120, glyphHeight: 100);
                Rectangle suit = layout.SuitRect(w, h);
                Assert.True(rank.Bottom <= suit.Top + (int)(suit.Height * 0.15f), $"{w}x{h}: rank {rank} suit {suit}");
                Assert.True(rank.Right <= w, $"{w}x{h}: rank runs off the card");
            }
        }

        [Fact]
        public void RankRect_RejectsAZeroHeightGlyph()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CardFaceLayout.Default.RankRect(80, 106, 10, 0));
        }

        [Theory]
        [InlineData(CardSuit.Heart, "heart")]
        [InlineData(CardSuit.Diamond, "diamond")]
        [InlineData(CardSuit.Club, "club")]
        [InlineData(CardSuit.Spade, "spade")]
        public void SuitName_MapsEachStandardSuit(CardSuit suit, string name) => Assert.Equal(name, CardGlyphSet.SuitName(suit));

        [Fact]
        public void SuitName_IsNullForACombinedSuit() => Assert.Null(CardGlyphSet.SuitName(CardSuit.AllSuits));

        [Theory]
        [InlineData(CardValue.Ace, "A")]
        [InlineData(CardValue.Ten, "10")]
        [InlineData(CardValue.Queen, "Q")]
        [InlineData(CardValue.King, "K")]
        public void RankName_MapsRanks(CardValue value, string name) => Assert.Equal(name, CardGlyphSet.RankName(value));

        [Theory]
        [InlineData(CardValue.FirstJoker)]
        [InlineData(CardValue.SecondJoker)]
        [InlineData(CardValue.AllFigures)]
        public void RankName_IsNullForJokersAndCombinedValues(CardValue value) => Assert.Null(CardGlyphSet.RankName(value));

        [Fact]
        public void EveryRankNameIsDistinct()
        {
            var names = new HashSet<string>();
            foreach (CardValue v in new[] { CardValue.Ace, CardValue.Two, CardValue.Three, CardValue.Four, CardValue.Five, CardValue.Six, CardValue.Seven,
                CardValue.Eight, CardValue.Nine, CardValue.Ten, CardValue.Jack, CardValue.Queen, CardValue.King })
                Assert.True(names.Add(CardGlyphSet.RankName(v)));
            Assert.Equal(13, names.Count);
        }
    }
}
