using CardEngine;
using Microsoft.Xna.Framework;
using Xunit;

namespace CardEngine.Tests
{
    public class StampFxTests
    {
        [Fact]
        public void BeforeItStarts_ThereIsNoShakeAndNoFade()
        {
            var s = new StampFx();
            Assert.False(s.Started);
            Assert.Equal(Vector2.Zero, s.Shake);
            Assert.Equal(0f, s.Fade);
        }

        [Fact]
        public void WhileFalling_ItIsBigAndNothingShakes()
        {
            var s = new StampFx();
            s.StartOnce();
            s.Update(StampFx.FallTime * 0.5f);
            Assert.True(s.Scale > 1.5f);
            Assert.False(s.HasLanded);
            Assert.Equal(Vector2.Zero, s.Shake);
        }

        [Fact]
        public void OnImpact_ItShakesThenSettlesToScaleOne()
        {
            var s = new StampFx();
            s.StartOnce();
            s.Update(StampFx.FallTime + 0.05f);
            Assert.True(s.HasLanded);
            Assert.NotEqual(Vector2.Zero, s.Shake);

            s.Update(StampFx.ShakeTime + 0.5f);
            Assert.Equal(Vector2.Zero, s.Shake);
            Assert.InRange(s.Scale, 0.999f, 1.001f);
            Assert.Equal(1f, s.Fade);
        }

        [Fact]
        public void StartOnce_DoesNotRestartUntilReset()
        {
            var s = new StampFx();
            s.StartOnce();
            s.Update(1f);
            s.StartOnce();
            Assert.True(s.SinceImpact > 0.5f);

            s.Reset();
            Assert.False(s.Started);
        }
    }
}
