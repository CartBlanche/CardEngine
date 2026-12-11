using Microsoft.Xna.Framework.Net;
using CardEngine.Core;

namespace CardEngine.Tests
{
    public class SessionEndPolicyTests
    {
        [Theory]
        [InlineData(NetworkSessionEndReason.HostEndedSession, SessionEndCause.HostLeft)]
        [InlineData(NetworkSessionEndReason.Disconnected, SessionEndCause.HostConnectionLost)]
        [InlineData(NetworkSessionEndReason.RemovedByHost, SessionEndCause.RemovedByHost)]
        [InlineData(NetworkSessionEndReason.NetworkError, SessionEndCause.NetworkError)]
        [InlineData(NetworkSessionEndReason.ClientSignedOut, SessionEndCause.LeftByUser)]
        public void Client_ClassifiesEveryReason(NetworkSessionEndReason reason, SessionEndCause expected)
        {
            Assert.Equal(expected, SessionEndPolicy.Classify(reason, localIsHost: false));
        }

        [Theory]
        [InlineData(NetworkSessionEndReason.ClientSignedOut)]
        [InlineData(NetworkSessionEndReason.HostEndedSession)]
        [InlineData(NetworkSessionEndReason.Disconnected)]
        public void Host_ClosingItsOwnSession_IsNeverAHostLoss(NetworkSessionEndReason reason)
        {
            Assert.Equal(SessionEndCause.LeftByUser, SessionEndPolicy.Classify(reason, localIsHost: true));
        }

        [Fact]
        public void Host_NetworkError_StillReported()
        {
            Assert.Equal(SessionEndCause.NetworkError, SessionEndPolicy.Classify(NetworkSessionEndReason.NetworkError, localIsHost: true));
        }

        [Theory]
        [InlineData(SessionEndCause.LeftByUser, false)]
        [InlineData(SessionEndCause.HostLeft, true)]
        [InlineData(SessionEndCause.HostConnectionLost, true)]
        [InlineData(SessionEndCause.RemovedByHost, true)]
        [InlineData(SessionEndCause.NetworkError, true)]
        public void ReturnsToMenu_OnlyWhenTheUserDidNotLeave(SessionEndCause cause, bool expected)
        {
            Assert.Equal(expected, SessionEndPolicy.ReturnsToMenu(cause));
        }
    }
}
