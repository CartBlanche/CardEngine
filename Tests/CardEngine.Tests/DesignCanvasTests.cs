namespace CardEngine.Tests
{
    public class DesignCanvasTests
    {
        [Fact]
        public void Landscape1280x720_IsTheIdentity()
        {
            DesignCanvas c = DesignCanvas.ForBaseSize(new Vector2(1280, 720));
            Assert.Equal(1280f, c.Width);
            Assert.Equal(720f, c.Height);
            Assert.Equal(1f, c.Scale);
            Assert.Equal(new Vector2(300f, 480f), c.At(300f, 480f));
        }

        [Theory]
        [InlineData(480, 800)]
        [InlineData(720, 1280)]
        [InlineData(1080, 1920)]
        [InlineData(720, 721)]
        public void TallerThanWide_UsesThePortraitCanvas(int w, int h)
        {
            Assert.True(DesignCanvas.IsPortrait(new Vector2(w, h)));
            DesignCanvas c = DesignCanvas.ForBaseSize(new Vector2(w, h));
            Assert.Equal(720f, c.Width);
            Assert.Equal(1280f, c.Height);
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(800, 800)]      // square counts as landscape
        [InlineData(1920, 1080)]
        public void WiderOrSquare_UsesTheLandscapeCanvas(int w, int h)
        {
            Assert.False(DesignCanvas.IsPortrait(new Vector2(w, h)));
            Assert.Equal(1280f, DesignCanvas.ForBaseSize(new Vector2(w, h)).Width);
        }

        [Fact]
        public void Portrait480x800_FitsTheWidthAndCentresHorizontally()
        {
            DesignCanvas c = DesignCanvas.ForBaseSize(new Vector2(480, 800));
            Assert.Equal(0.625f, c.Scale, 4);       // 800 / 1280 is the smaller ratio
            Assert.Equal(15f, c.OriginX, 3);        // (480 - 720 * 0.625) / 2
            Assert.Equal(0f, c.OriginY, 3);
        }

        [Theory]
        [InlineData(480, 800)]
        [InlineData(1280, 720)]
        [InlineData(1000, 1000)]
        [InlineData(2560, 1440)]
        [InlineData(390, 844)]
        public void TheWholeCanvasStaysInsideTheBaseSize_AndIsCentred(int w, int h)
        {
            var size = new Vector2(w, h);
            DesignCanvas c = DesignCanvas.ForBaseSize(size);
            Vector2 topLeft = c.At(0f, 0f), bottomRight = c.At(c.Width, c.Height);
            Assert.InRange(topLeft.X, -0.01f, w);
            Assert.InRange(topLeft.Y, -0.01f, h);
            Assert.InRange(bottomRight.X, 0f, w + 0.01f);
            Assert.InRange(bottomRight.Y, 0f, h + 0.01f);
            Assert.Equal(topLeft.X, w - bottomRight.X, 2);   // equal margins left and right
            Assert.Equal(topLeft.Y, h - bottomRight.Y, 2);   // and top and bottom
        }
    }
}
