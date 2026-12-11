//----------------------------------------------------------------------------- 
// NetworkSessionComponent.cs
// Adapted from NetworkStateManagement sample for Blackjack
//-----------------------------------------------------------------------------
using System;
using System.Collections.Concurrent;
using System.Diagnostics;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Net;

namespace CardEngine.Core
{
    /// <summary>
    /// Component in charge of owning and updating the current NetworkSession object.
    /// Responsible for calling NetworkSession.Update and exposing the session as a service.
    /// </summary>
    public class NetworkSessionComponent : GameComponent
    {
        public enum SystemMessageKind
        {
            GamerJoined,
            GamerLeft,
            SessionEnded,
            NetworkError,
            /// <summary>The host has been silent for longer than NotRespondingTimeout (client side only).</summary>
            HostNotResponding,
            /// <summary>The host was heard from again after HostNotResponding.</summary>
            HostResponding,
        }

        public sealed class SystemMessage
        {
            public SystemMessageKind Kind { get; set; }
            public string GamerTag { get; set; }
            public string Message { get; set; }
            /// <summary>For SessionEnded and NetworkError: why, from this machine's point of view.</summary>
            public SessionEndCause Cause { get; set; }
        }

        ScreenManager screenManager;
        NetworkSession networkSession;
        bool notifyWhenPlayersJoinOrLeave;
        string sessionEndMessage;
        bool endRequested;
        readonly ConcurrentQueue<SystemMessage> pendingSystemMessages = new ConcurrentQueue<SystemMessage>();

        /// <summary>
        /// Gets or sets whether join/leave events should be recorded.
        /// Kept as an explicit gate so callers can defer notifications during setup.
        /// </summary>
        public bool NotifyWhenPlayersJoinOrLeave
        {
            get => notifyWhenPlayersJoinOrLeave;
            set => notifyWhenPlayersJoinOrLeave = value;
        }

        /// <summary>
        /// Most recent session end message, suitable for future UI display.
        /// </summary>
        public string SessionEndMessage => sessionEndMessage;

        /// <summary>Why the session ended; LeftByUser until it does.</summary>
        public SessionEndCause EndCause { get; private set; } = SessionEndCause.LeftByUser;

        /// <summary>True once the session has ended and been shut down. The component stays registered until
        /// the next <see cref="Create"/> so the game can still read the queued messages.</summary>
        public bool HasEnded => networkSession == null;

        /// <summary>
        /// Buffered system messages (join/leave/session) for future menu/overlay UX.
        /// </summary>
        public int PendingSystemMessageCount => pendingSystemMessages.Count;

        public bool TryDequeueSystemMessage(out SystemMessage message)
        {
            return pendingSystemMessages.TryDequeue(out message);
        }

        public NetworkSessionComponent(ScreenManager screenManager, NetworkSession networkSession)
            : base(screenManager.Game)
        {
            this.screenManager = screenManager;
            this.networkSession = networkSession;
            networkSession.GamerJoined += GamerJoined;
            networkSession.GamerLeft += GamerLeft;
            networkSession.SessionEnded += NetworkSessionEnded;
            networkSession.GamerNotResponding += GamerNotResponding;
            networkSession.GamerResponding += GamerResponding;
        }

        public static void Create(ScreenManager screenManager, NetworkSession networkSession)
        {
            Game game = screenManager.Game;

            // Remove any existing NetworkSession service and component before adding new ones
            if (game.Services.GetService(typeof(NetworkSession)) != null)
            {
                game.Services.RemoveService(typeof(NetworkSession));
            }

            if (game.Services.GetService(typeof(NetworkSessionComponent)) != null)
            {
                game.Services.RemoveService(typeof(NetworkSessionComponent));
            }

            // Remove any existing NetworkSessionComponent
            var existingComponent = FindSessionComponent(game);
            if (existingComponent != null)
            {
                game.Components.Remove(existingComponent);
                existingComponent.Dispose();
            }

            game.Services.AddService(typeof(NetworkSession), networkSession);

            var component = new NetworkSessionComponent(screenManager, networkSession);
            game.Services.AddService(typeof(NetworkSessionComponent), component);
            game.Components.Add(component);
        }

        /// <summary>
        /// Searches through the Game.Components collection to find the NetworkSessionComponent (if any exists).
        /// </summary>
        static NetworkSessionComponent FindSessionComponent(Game game)
        {
            foreach (var component in game.Components)
            {
                if (component is NetworkSessionComponent sessionComponent)
                    return sessionComponent;
            }
            return null;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Enable notifications after component initialization.
            notifyWhenPlayersJoinOrLeave = true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Game.Components.Remove(this);
                Game.Services.RemoveService(typeof(NetworkSession));
                if (Game.Services.GetService(typeof(NetworkSessionComponent)) == this)
                {
                    Game.Services.RemoveService(typeof(NetworkSessionComponent));
                }
                ShutDownSession();
            }
            base.Dispose(disposing);
        }

        public override void Update(GameTime gameTime)
        {
            if (networkSession == null)
                return;
            try
            {
                networkSession.Update();
                // The end event fires inside Update; the session is shut down here, after it returns.
                if (endRequested || networkSession.SessionState == NetworkSessionState.Ended)
                {
                    LeaveSession();
                }
            }
            catch (Exception)
            {
                sessionEndMessage = "Network error.";
                EndCause = SessionEndCause.NetworkError;
                pendingSystemMessages.Enqueue(new SystemMessage
                {
                    Kind = SystemMessageKind.NetworkError,
                    Message = sessionEndMessage,
                    Cause = SessionEndCause.NetworkError,
                });
                LeaveSession();
            }
        }

        void GamerJoined(object sender, GamerJoinedEventArgs e)
        {
            if (!notifyWhenPlayersJoinOrLeave || e?.Gamer == null)
                return;

            var message = $"{e.Gamer.Gamertag} joined the session.";
            pendingSystemMessages.Enqueue(new SystemMessage
            {
                Kind = SystemMessageKind.GamerJoined,
                GamerTag = e.Gamer.Gamertag,
                Message = message,
            });
            Debug.WriteLine($"[NetworkSessionComponent] {message}");
        }

        void GamerLeft(object sender, GamerLeftEventArgs e)
        {
            if (!notifyWhenPlayersJoinOrLeave || e?.Gamer == null)
                return;

            var message = $"{e.Gamer.Gamertag} left the session.";
            pendingSystemMessages.Enqueue(new SystemMessage
            {
                Kind = SystemMessageKind.GamerLeft,
                GamerTag = e.Gamer.Gamertag,
                Message = message,
            });
            Debug.WriteLine($"[NetworkSessionComponent] {message}");
        }

        void GamerNotResponding(object sender, GamerNotRespondingEventArgs e)
        {
            if (e?.Gamer == null || !e.Gamer.IsHost || networkSession == null || networkSession.IsHost)
                return;
            Debug.WriteLine($"[NetworkSessionComponent] Host not responding for {e.SilentFor.TotalSeconds:0.0}s");
            pendingSystemMessages.Enqueue(new SystemMessage
            {
                Kind = SystemMessageKind.HostNotResponding,
                GamerTag = e.Gamer.Gamertag,
            });
        }

        void GamerResponding(object sender, GamerRespondingEventArgs e)
        {
            if (e?.Gamer == null || !e.Gamer.IsHost || networkSession == null || networkSession.IsHost)
                return;
            pendingSystemMessages.Enqueue(new SystemMessage
            {
                Kind = SystemMessageKind.HostResponding,
                GamerTag = e.Gamer.Gamertag,
            });
        }

        void NetworkSessionEnded(object sender, NetworkSessionEndedEventArgs e)
        {
            if (endRequested)
                return;
            bool localIsHost = networkSession != null && networkSession.IsHost;
            SessionEndCause cause = SessionEndPolicy.Classify(e.EndReason, localIsHost);
            EndCause = cause;
            sessionEndMessage = "Session ended.";
            Debug.WriteLine($"[NetworkSessionComponent] Session ended: {e.EndReason} ({cause})");
            if (SessionEndPolicy.ReturnsToMenu(cause))
            {
                pendingSystemMessages.Enqueue(new SystemMessage
                {
                    Kind = cause == SessionEndCause.NetworkError ? SystemMessageKind.NetworkError : SystemMessageKind.SessionEnded,
                    Message = sessionEndMessage,
                    Cause = cause,
                });
            }
            endRequested = true;
        }

        void LeaveSession()
        {
            if (!string.IsNullOrEmpty(sessionEndMessage))
                Debug.WriteLine($"[NetworkSessionComponent] {sessionEndMessage}");

            // Shut the session down but stay registered: the game still has to read the queued messages.
            ShutDownSession();
        }

        void ShutDownSession()
        {
            if (networkSession == null)
                return;
            networkSession.GamerJoined -= GamerJoined;
            networkSession.GamerLeft -= GamerLeft;
            networkSession.SessionEnded -= NetworkSessionEnded;
            networkSession.GamerNotResponding -= GamerNotResponding;
            networkSession.GamerResponding -= GamerResponding;
            if (Game.Services.GetService(typeof(NetworkSession)) == networkSession)
                Game.Services.RemoveService(typeof(NetworkSession));
            networkSession.Dispose();
            networkSession = null;
        }
    }
}