using CardEngine;
using Microsoft.Xna.Framework;
using Xunit;

namespace CardEngine.Tests
{
    public class UiButtonPainterTests
    {
        [Fact]
        public void ClassicIsNotThemed()
        {
            UiThemeCatalog.Select(UiTheme.ClassicId);
            Assert.False(UiButtonPainter.IsThemed);
        }

        [Fact]
        public void PressedFillIsDarkerThanNormal()
        {
            UiPalette p = UiPalette.Classic;
            Color normal = UiButtonPainter.FillColor(p, false);
            Color pressed = UiButtonPainter.FillColor(p, true);
            Assert.Equal(p.Accent, normal);
            Assert.True(pressed.R < normal.R && pressed.G < normal.G);
            Assert.True(UiButtonPainter.BorderColor(p).G < normal.G);
        }

        [Fact]
        public void ToneColorsComeFromThePalette()
        {
            UiPalette p = UiPalette.Classic;
            Assert.Equal(p.Accent, UiButtonPainter.ToneColor(p, UiButtonTone.Accent));
            Assert.Equal(p.Good, UiButtonPainter.ToneColor(p, UiButtonTone.Good));
            Assert.Equal(p.Bad, UiButtonPainter.ToneColor(p, UiButtonTone.Bad));
            Assert.Equal(p.Highlight, UiButtonPainter.ToneColor(p, UiButtonTone.Highlight));
            Assert.Equal(UiButtonPainter.FillColor(p, false), UiButtonPainter.FillColor(p, false, UiButtonTone.Accent));
            Assert.True(UiButtonPainter.FillColor(p, true, UiButtonTone.Good).G < p.Good.G);
        }

        [Fact]
        public void InfoAndWarnTonesUseTheirOwnColoursOrFallBack()
        {
            UiPalette p = UiPalette.Classic with { Info = new Color(1, 2, 3), Warn = new Color(4, 5, 6) };
            Assert.Equal(new Color(1, 2, 3), UiButtonPainter.ToneColor(p, UiButtonTone.Info));
            Assert.Equal(new Color(4, 5, 6), UiButtonPainter.ToneColor(p, UiButtonTone.Warn));

            UiPalette bare = UiPalette.Classic with { Info = null, Warn = null };
            Assert.Equal(bare.Accent, UiButtonPainter.ToneColor(bare, UiButtonTone.Info));
            Assert.Equal(bare.Highlight, UiButtonPainter.ToneColor(bare, UiButtonTone.Warn));
        }

        [Fact]
        public void LabelContrastsWithTheToneFill()
        {
            // light fills get the dark text, dark fills get the light text
            UiPalette light = UiPalette.Classic with { Good = new Color(0x8F, 0xE3, 0xB8), AccentText = new Color(20, 14, 5), Text = Color.White };
            Assert.Equal(light.AccentText, UiButtonPainter.LabelColor(light, UiButtonTone.Good));
            UiPalette dark = UiPalette.Classic with { Bad = new Color(0x8F, 0x2C, 0x1A), AccentText = new Color(20, 14, 5), Text = Color.White };
            Assert.Equal(dark.Text, UiButtonPainter.LabelColor(dark, UiButtonTone.Bad));
            Assert.Equal(dark.AccentText, UiButtonPainter.LabelColor(dark, UiButtonTone.Accent));
        }

        [Theory]
        [InlineData(200, 56, 14)]
        [InlineData(200, 200, 16)]
        [InlineData(10, 8, 2)]
        public void CornerScalesWithHeightAndIsCapped(int w, int h, int expected)
        {
            Assert.Equal(expected, UiButtonPainter.CornerFor(w, h));
        }
    }
}
