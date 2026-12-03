using System;
using System.Collections.Generic;
using KRPC.Utils;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    [TestFixture]
    public class DeferredActionsTest
    {
        [Test]
        public void RunAllRunsInOrderPastAFailure ()
        {
            var ran = new List<int> ();
            var writer = Logger.Writer;
            var enabled = Logger.Enabled;
            var logged = new List<string> ();
            Logger.Enabled = true;
            Logger.Writer = (message, severity) => logged.Add (message);
            try {
                DeferredActions.Enqueue (() => ran.Add (1));
                DeferredActions.Enqueue (() => { throw new InvalidOperationException ("failed"); });
                DeferredActions.Enqueue (() => {
                    ran.Add (2);
                    DeferredActions.Enqueue (() => ran.Add (3));
                });
                DeferredActions.RunAll ();
            } finally {
                Logger.Writer = writer;
                Logger.Enabled = enabled;
            }
            Assert.AreEqual (new [] { 1, 2, 3 }, ran.ToArray ());
            Assert.AreEqual (1, logged.Count);
            StringAssert.Contains ("Deferred action failed: System.InvalidOperationException: failed", logged [0]);
        }
    }
}
