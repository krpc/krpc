using System;
using System.Collections.Generic;
using KRPC.Server;
using KRPC.Service;
using KRPC.Service.Messages;
using NUnit.Framework;

namespace KRPC.Test.Server
{
    [TestFixture]
    public class CallQueueTest
    {
        sealed class TestCall : KRPC.Server.Call
        {
            readonly bool decodes;

            public TestCall (long arrived, bool decodes = true) : base (arrived)
            {
                this.decodes = decodes;
            }

            public Response Response { get; private set; }

            public bool Aborted { get; private set; }

            public override Request Decode ()
            {
                if (!decodes)
                    throw new ArgumentException ("bad request");
                return new Request ();
            }

            public override void Complete (Response response)
            {
                Response = response;
            }

            public override void Abort ()
            {
                Aborted = true;
            }
        }

        sealed class TestCallQueue : CallQueue
        {
            public int Polls { get; private set; }

            protected override void Poll ()
            {
                Polls++;
            }

            public override void Disconnect (DisconnectReason reason, string message)
            {
            }

            public override void Close ()
            {
            }
        }

        [Test]
        public void ResponsesCompleteTheirCalls ()
        {
            var queue = new TestCallQueue ();
            var first = new TestCall (1);
            var second = new TestCall (2);
            queue.Enqueue (first);
            queue.Enqueue (second);
            var firstRequest = queue.Read ();
            var secondRequest = queue.Read ();
            Assert.AreEqual (1, firstRequest.Arrived);
            Assert.AreEqual (2, secondRequest.Arrived);
            Assert.AreNotEqual (firstRequest.Id, secondRequest.Id);
            Assert.IsFalse (queue.DataAvailable);
            var firstResponse = new Response { Id = firstRequest.Id };
            var secondResponse = new Response { Id = secondRequest.Id };
            queue.Write (secondResponse);
            queue.Write (firstResponse);
            Assert.AreSame (firstResponse, first.Response);
            Assert.AreSame (secondResponse, second.Response);
            // A response with no call in flight completes none
            queue.Write (new Response { Id = firstRequest.Id });
            Assert.AreSame (firstResponse, first.Response);
        }

        [Test]
        public void PollsWhenNoCallIsQueued ()
        {
            var queue = new TestCallQueue ();
            Assert.IsFalse (queue.DataAvailable);
            Assert.AreEqual (1, queue.Polls);
            queue.Enqueue (new TestCall (1));
            Assert.IsTrue (queue.DataAvailable);
            Assert.AreEqual (1, queue.Polls);
        }

        [Test]
        public void DecodeFailureCompletesTheCall ()
        {
            var queue = new TestCallQueue ();
            var bad = new TestCall (1, false);
            var good = new TestCall (2);
            queue.Enqueue (bad);
            queue.Enqueue (good);
            var request = queue.Read ();
            Assert.AreEqual (2, request.Arrived);
            Assert.AreEqual (ErrorCategory.InvalidArgument, bad.Response.Error.Category);
            StringAssert.Contains ("bad request", bad.Response.Error.Description);
            queue.Write (new Response { Id = request.Id });
            Assert.IsNotNull (good.Response);
        }

        [Test]
        public void EndAbortsQueuedAndInFlightCalls ()
        {
            var queue = new TestCallQueue ();
            var inFlight = new TestCall (1);
            var ready = new TestCall (2);
            var queued = new TestCall (3);
            queue.Enqueue (inFlight);
            queue.Enqueue (ready);
            queue.Enqueue (queued);
            var request = queue.Read ();
            Assert.IsTrue (queue.DataAvailable);
            queue.End ();
            Assert.IsTrue (inFlight.Aborted);
            Assert.IsTrue (ready.Aborted);
            Assert.IsTrue (queued.Aborted);
            Assert.IsFalse (queue.DataAvailable);
            // A response after the end has no call to complete
            queue.Write (new Response { Id = request.Id });
            Assert.IsNull (inFlight.Response);
        }

        [Test]
        public void CallQueuedAfterTheEndIsAborted ()
        {
            var queue = new TestCallQueue ();
            queue.End ();
            var call = new TestCall (1);
            queue.Enqueue (call);
            Assert.IsTrue (call.Aborted);
            Assert.IsFalse (queue.DataAvailable);
        }
    }
}
