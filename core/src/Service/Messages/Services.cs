using System.Collections.Generic;
using KRPC.Service.Scanner;

namespace KRPC.Service.Messages
{
    #pragma warning disable 1591
    public class Services : IMessage
    {
        /// <summary>
        /// The signatures of the services, which the wire message is built from.
        /// </summary>
        internal IList<ServiceSignature> Signatures { get; private set; }

        internal Services (IList<ServiceSignature> signatures)
        {
            Signatures = signatures;
        }
    }
}
