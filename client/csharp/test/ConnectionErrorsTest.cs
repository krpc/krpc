using System;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Messages = KRPC.Schema.KRPC;

namespace KRPC.Client.Test
{
    // The client's status and reason enums convert from the protocol's by a cast
    [TestFixture]
    public class ConnectionErrorsTest
    {
        static string[] Members (Type type)
        {
            return Enum.GetValues (type).Cast<object> ()
                .Select (x => x + "=" + Convert.ToInt32 (x, CultureInfo.InvariantCulture))
                .ToArray ();
        }

        [Test]
        public void StatusMatchesTheProtocol ()
        {
            CollectionAssert.AreEquivalent (
                Members (typeof(Messages.ConnectionResponse.Types.Status)),
                Members (typeof(ConnectionStatus)));
        }

        [Test]
        public void ReasonMatchesTheProtocol ()
        {
            CollectionAssert.AreEquivalent (
                Members (typeof(Messages.Disconnect.Types.Reason)),
                Members (typeof(DisconnectReason)));
        }
    }
}
