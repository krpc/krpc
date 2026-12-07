using System;
using System.Collections.Generic;
using System.Diagnostics;
using KRPC.Server;
using KRPC.Service;
using KRPC.Utils;

namespace KRPC
{
    public sealed partial class Core
    {
        // The client holding the game on the current tick, and the timestamp its hold runs
        // out at. One client at a time, as a hold means no other client's calls run
        IClient<IMessageStream> tickHoldClient;
        long tickHoldDeadline;

        // Whether the update is executing calls a client made. A stream or an event runs after
        // the calls, so a hold taken there would outlast the update
        bool executingRPCs;

        // Whether a client held the tick during the update. A tick is held at most once, and
        // the budget ignores a held frame
        bool heldTick;

        /// <summary>
        /// Hold the game on the current tick for a client, so that the calls it makes next are
        /// executed in this tick rather than in later ones. Waits for the next tick if this one
        /// has already been held and let go.
        /// </summary>
        internal Operation HoldTick (IClient caller)
        {
            if (!executingRPCs)
                throw new InvalidOperationException (
                    "The tick can only be held by a client making a call, " +
                    "not by a stream or an event");
            return Operation.Of (Hold (ConnectedClient (caller).Client));
        }

        IEnumerable<Step> Hold (IClient<IMessageStream> client)
        {
            while (true) {
                // Renewing a hold would let a client hold the game for as long as it liked
                if (TickHeld)
                    throw new InvalidOperationException (
                        HoldsTick (client)
                        ? "This client is already holding the tick"
                        : "Another client is holding the tick");
                // One hold per tick. Holding a tick that has already been held and released
                // would defer it a second time, so the call waits for the next tick
                if (!heldTick)
                    break;
                yield return Step.Next;
            }
            tickHoldClient = client;
            tickHoldDeadline = Stopwatch.GetTimestamp () +
                StopwatchExtensions.MicrosecondsToTicks (Configuration.TickHoldTimeout);
            if (Logger.ShouldLog (Logger.Severity.Debug))
                Logger.WriteLine ("Client " + client.Label () + " is holding the tick", Logger.Severity.Debug);
        }

        /// <summary>
        /// Let the game move on from the current tick. Does nothing if the client is not
        /// holding it, as when its hold has already ended.
        /// </summary>
        internal void ReleaseTick (IClient caller)
        {
            if (!HoldsTick (caller))
                return;
            if (Logger.ShouldLog (Logger.Severity.Debug))
                Logger.WriteLine ("Client " + tickHoldClient.Label () + " released the tick", Logger.Severity.Debug);
            ReleaseTickHold ();
        }

        /// <summary>
        /// Let the game move on from the current tick and hold the next one. The hold waits,
        /// and resumes at the start of the next update, before any polling.
        /// </summary>
        internal Operation NextTick (IClient caller)
        {
            ReleaseTick (caller);
            return HoldTick (caller);
        }

        /// <summary>
        /// Whether a client is holding the game on this tick. Ends a hold that has run out of
        /// time or whose client has disconnected.
        /// </summary>
        bool TickHeld {
            get {
                if (tickHoldClient == null)
                    return false;
                if (Stopwatch.GetTimestamp () >= tickHoldDeadline) {
                    Logger.WriteLine (
                        "Client " + tickHoldClient.Label () + " held the tick for longer than the " +
                        "timeout allows, so the game has moved on without it",
                        Logger.Severity.Warning);
                    ReleaseTickHold ();
                    return false;
                }
                // Clients are only reconciled between updates, so an update holding a tick
                // checks for itself that the client is still connected
                if (!clients.ContainsKey (tickHoldClient.Guid) || !tickHoldClient.Connected) {
                    Logger.WriteLine (
                        "Client " + tickHoldClient.Label () + " disconnected while holding the tick",
                        Logger.Severity.Warning);
                    ReleaseTickHold ();
                    return false;
                }
                return true;
            }
        }

        /// <summary>
        /// End a client's hold on the tick because a call it made waits. Only a later update
        /// runs the call on, and the hold stops a later update.
        /// </summary>
        void ReleaseTickToWait (IClient<IMessageStream> client)
        {
            if (!HoldsTick (client))
                return;
            Logger.WriteLine (
                "Client " + client.Label () + " called a procedure that takes more than one " +
                "update to finish while holding the tick, so the hold has ended",
                Logger.Severity.Warning);
            ReleaseTickHold ();
        }

        bool HoldsTick (IClient client)
        {
            return tickHoldClient != null && tickHoldClient.Guid == client.Guid;
        }

        void ReleaseTickHold ()
        {
            tickHoldClient = null;
            tickHoldDeadline = 0;
        }
    }
}
