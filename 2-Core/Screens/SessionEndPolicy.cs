using Microsoft.Xna.Framework.Net;

namespace CardEngine.Core
{
    /// <summary>Why a network session ended, from the point of view of the local machine.</summary>
    public enum SessionEndCause
    {
        /// <summary>This machine left or shut the session down itself.</summary>
        LeftByUser,

        /// <summary>The host said goodbye (quit, closed the app, or ended the session).</summary>
        HostLeft,

        /// <summary>The host went silent and the session dropped it (hard kill, cable pulled).</summary>
        HostConnectionLost,

        /// <summary>The host removed this machine.</summary>
        RemovedByHost,

        /// <summary>A transport failure.</summary>
        NetworkError,
    }

    /// <summary>Decides what the game does when the session ends. Pure logic, no sockets.</summary>
    public static class SessionEndPolicy
    {
        public static SessionEndCause Classify(NetworkSessionEndReason reason, bool localIsHost)
        {
            // A host only ever loses its own session by closing it.
            if (localIsHost)
                return reason == NetworkSessionEndReason.NetworkError ? SessionEndCause.NetworkError : SessionEndCause.LeftByUser;

            switch (reason)
            {
                case NetworkSessionEndReason.ClientSignedOut: return SessionEndCause.LeftByUser;
                case NetworkSessionEndReason.HostEndedSession: return SessionEndCause.HostLeft;
                case NetworkSessionEndReason.Disconnected: return SessionEndCause.HostConnectionLost;
                case NetworkSessionEndReason.RemovedByHost: return SessionEndCause.RemovedByHost;
                default: return SessionEndCause.NetworkError;
            }
        }

        /// <summary>True when the player should be told and sent back to the main menu.</summary>
        public static bool ReturnsToMenu(SessionEndCause cause)
        {
            return cause != SessionEndCause.LeftByUser;
        }
    }
}
