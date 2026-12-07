using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace TestServer
{
    /// <summary>
    /// Server state the conformance tests control, so a test chooses when a stream updates, an
    /// event fires or a connection ends. State is keyed by name, and shared by every client.
    /// </summary>
    [KRPCService]
    public static class ConformanceService
    {
        static readonly IDictionary<string, int> values = new Dictionary<string, int> ();
        static readonly IDictionary<string, string> failures = new Dictionary<string, string> ();
        static readonly IDictionary<string, double?> doubles = new Dictionary<string, double?> ();
        static readonly IDictionary<string, EventState> events = new Dictionary<string, EventState> ();

        /// <summary>
        /// Sets a named value, and clears a failure set by <see cref="FailValue"/>.
        /// </summary>
        [KRPCProcedure]
        public static void SetValue (string name, int value)
        {
            values [name] = value;
            failures.Remove (name);
        }

        /// <summary>
        /// A named value, zero until set.
        /// </summary>
        [KRPCProcedure]
        public static int Value (string name)
        {
            string message;
            if (failures.TryGetValue (name, out message))
                throw new InvalidOperationException (message);
            int value;
            return values.TryGetValue (name, out value) ? value : 0;
        }

        /// <summary>
        /// Adds one to a named value, so a test can count the runs of a call. Throws as
        /// <see cref="Value"/> does after <see cref="FailValue"/>.
        /// </summary>
        [KRPCProcedure]
        public static void Increment (string name)
        {
            values [name] = Value (name) + 1;
        }

        /// <summary>
        /// Makes <see cref="Value"/> throw an <see cref="InvalidOperationException"/> with the
        /// given message.
        /// </summary>
        [KRPCProcedure]
        public static void FailValue (string name, string message)
        {
            failures [name] = message;
        }

        /// <summary>
        /// Sets a named floating point value.
        /// </summary>
        [KRPCProcedure]
        public static void SetDouble (string name, double? value)
        {
            doubles [name] = value;
        }

        /// <summary>
        /// A named floating point value, null until set.
        /// </summary>
        [KRPCProcedure]
        public static double? Double (string name)
        {
            double? value;
            return doubles.TryGetValue (name, out value) ? value : null;
        }

        sealed class EventState
        {
            public int Triggered;
            public int Fired;
            public bool Removed;
        }

        /// <summary>
        /// An event that fires once per <see cref="TriggerEvent"/>, and ends on
        /// <see cref="RemoveEvent"/> once its firings are sent.
        /// </summary>
        [KRPCProcedure]
        public static KRPC.Service.Messages.Event CreateEvent (string name)
        {
            var state = new EventState ();
            events [name] = state;
            var evnt = new Event (
                (Event e) => {
                    if (state.Fired < state.Triggered) {
                        state.Fired++;
                        return true;
                    }
                    if (state.Removed)
                        e.Remove ();
                    return false;
                });
            return evnt.Message;
        }

        /// <summary>
        /// Fires the named event on the next update.
        /// </summary>
        [KRPCProcedure]
        public static void TriggerEvent (string name)
        {
            events [name].Triggered++;
        }

        /// <summary>
        /// The number of times the named event has fired. The server writes each firing in the
        /// update pass that counts it.
        /// </summary>
        [KRPCProcedure]
        public static int EventFirings (string name)
        {
            return events [name].Fired;
        }

        /// <summary>
        /// Ends the named event, after any firing not yet sent.
        /// </summary>
        [KRPCProcedure]
        public static void RemoveEvent (string name)
        {
            events [name].Removed = true;
        }

        /// <summary>
        /// Returns after the given time, in milliseconds, without holding up other calls.
        /// </summary>
        [KRPCProcedure]
        public static Operation<int> Block (int milliseconds)
        {
            return Operation.Of<int> (BlockFor (Stopwatch.StartNew (), milliseconds));
        }

        static IEnumerable<Step> BlockFor (Stopwatch timer, int milliseconds)
        {
            yield return Step.Until (() => timer.ElapsedMilliseconds >= milliseconds);
            yield return Step.Return (milliseconds);
        }

        /// <summary>
        /// Returns the given number of updates after waiting that many updates. A stream of it
        /// gets its first value after that many updates.
        /// </summary>
        [KRPCProcedure]
        public static Operation<int> ValueAfter (int updates)
        {
            return Operation.Of<int> (WaitUpdates (updates));
        }

        static IEnumerable<Step> WaitUpdates (int updates)
        {
            for (var i = 0; i < updates; i++)
                yield return Step.Next;
            yield return Step.Return (updates);
        }

        /// <summary>
        /// Ends the connection of every client with the given name, with a disconnect message
        /// carrying the given reason, such as <c>ServerStopped</c>.
        /// </summary>
        [KRPCProcedure]
        public static void DisconnectClient (string name, string reason, string message)
        {
            var disconnectReason = (DisconnectReason)Enum.Parse (typeof (DisconnectReason), reason);
            var clients = KRPC.Core.Instance.Clients.Where (x => x.Name == name).ToList ();
            if (clients.Count == 0)
                throw new ArgumentException ("No client is named " + name);
            foreach (var client in clients) {
                ((IClient<IMessageStream>)client).Stream.Disconnect (disconnectReason, message);
            }
        }

        /// <summary>
        /// A new probe.
        /// </summary>
        [KRPCProcedure]
        public static Probe CreateProbe ()
        {
            return new Probe ();
        }

        /// <summary>
        /// An object whose members report the client that called them.
        /// </summary>
        [KRPCClass]
        public sealed class Probe : Equatable<Probe>
        {
            readonly Guid id = Guid.NewGuid ();

            /// <summary>
            /// The name of the client that called this method.
            /// </summary>
            [KRPCMethod]
            public string ClientName ()
            {
                return CallContext.Client.Name;
            }

            /// <summary>
            /// The name of the client that called this method.
            /// </summary>
            [KRPCMethod]
            public static string StaticClientName ()
            {
                return CallContext.Client.Name;
            }

            public override bool Equals (Probe other)
            {
                return !ReferenceEquals (other, null) && id == other.id;
            }

            public override int GetHashCode ()
            {
                return id.GetHashCode ();
            }
        }

        /// <summary>
        /// A class derived from a class of another service.
        /// </summary>
        [KRPCClass]
        public sealed class Square : TestService.Shape
        {
            /// <summary>
            /// Create a square.
            /// </summary>
            public Square (string name, double side) : base (name)
            {
                Side = side;
            }

            /// <summary>
            /// A new square.
            /// </summary>
            /// <param name="name">The name of the square.</param>
            /// <param name="side">The length of a side.</param>
            [KRPCMethod]
            public static Square Create (string name, double side)
            {
                return new Square (name, side);
            }

            /// <summary>
            /// The length of a side of the square.
            /// </summary>
            [KRPCProperty]
            public double Side { get; set; }

            /// <summary>
            /// The kind of shape.
            /// </summary>
            protected override string Kind {
                get { return "square"; }
            }
        }

        /// <summary>
        /// A class derived from a class of another service, with a class derived from it.
        /// </summary>
        [KRPCClass]
        public class Polygon : TestService.Shape
        {
            /// <summary>
            /// Create a polygon.
            /// </summary>
            protected Polygon (string name, int sides) : base (name)
            {
                Sides = sides;
            }

            /// <summary>
            /// The number of sides of the polygon.
            /// </summary>
            [KRPCProperty]
            public int Sides { get; set; }

            /// <summary>
            /// The kind of shape.
            /// </summary>
            protected override string Kind {
                get { return "polygon"; }
            }
        }

        /// <summary>
        /// A class whose base class has a base class.
        /// </summary>
        [KRPCClass]
        public sealed class Pentagon : Polygon
        {
            Pentagon (string name) : base (name, 5)
            {
            }

            /// <summary>
            /// A new pentagon.
            /// </summary>
            /// <param name="name">The name of the pentagon.</param>
            [KRPCMethod]
            public static Pentagon Create (string name)
            {
                return new Pentagon (name);
            }

            /// <summary>
            /// Whether the pentagon has sides of equal length.
            /// </summary>
            [KRPCProperty]
            public bool Regular { get; set; }

            /// <summary>
            /// The kind of shape.
            /// </summary>
            protected override string Kind {
                get { return "pentagon"; }
            }
        }

        /// <summary>
        /// A deprecated class derived from a class that is not deprecated.
        /// </summary>
        [KRPCClass]
        [Obsolete ("Use <see cref='Square'/> instead.")]
        public sealed class Rectangle : TestService.Shape
        {
            Rectangle (string name) : base (name)
            {
            }

            /// <summary>
            /// A new rectangle.
            /// </summary>
            /// <param name="name">The name of the rectangle.</param>
            [KRPCMethod]
            public static Rectangle Create (string name)
            {
                return new Rectangle (name);
            }

            /// <summary>
            /// The kind of shape.
            /// </summary>
            protected override string Kind {
                get { return "rectangle"; }
            }
        }
    }
}
