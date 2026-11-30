namespace KRPC.Server
{
    /// <summary>
    /// Whether a client requesting a connection is allowed or denied, as its event handlers
    /// decide.
    /// </summary>
    public sealed class ClientConnectionRequest
    {
        bool allow;
        bool deny;

        /// <summary>
        /// Whether the connection is allowed.
        /// </summary>
        public bool ShouldAllow {
            get { return allow && !deny; }
        }

        /// <summary>
        /// Whether the connection is denied.
        /// </summary>
        public bool ShouldDeny {
            get { return deny; }
        }

        /// <summary>
        /// Whether the decision is still pending.
        /// </summary>
        public bool StillPending {
            get { return !allow && !deny; }
        }

        /// <summary>
        /// Allow the connection.
        /// </summary>
        public void Allow ()
        {
            allow = true;
        }

        /// <summary>
        /// Deny the connection.
        /// </summary>
        public void Deny ()
        {
            deny = true;
        }
    }
}
