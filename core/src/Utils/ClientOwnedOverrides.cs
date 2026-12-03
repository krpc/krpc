using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Service;

namespace KRPC.Utils
{
    /// <summary>
    /// An override on a single in-game object, tagged with the client that owns it (so
    /// it can be released when that client disconnects).
    /// </summary>
    public abstract class ClientOwnedEntry
    {
        /// <summary>
        /// The client that owns this entry, or null if it was set outside an RPC.
        /// </summary>
        internal IClient Owner { get; set; }
    }

    /// <summary>
    /// A set of overrides of one kind, keyed by the in-game object being overridden. An
    /// override is installed on enable, and released on disable, when its client
    /// disconnects, or when its object is destroyed. Delegates install and release it, and
    /// tell whether the game has destroyed its object.
    /// </summary>
    public sealed class ClientOwnedOverrides<TKey, TEntry> : IClientOwnedCollection
        where TKey : class
        where TEntry : ClientOwnedEntry
    {
        readonly Dictionary<TKey, TEntry> entries = new Dictionary<TKey, TEntry> ();
        // The keys a sweep releases, kept to sweep every frame without allocating
        readonly List<TKey> finished = new List<TKey> ();
        // A detach while an earlier detach is still waiting to be released must hold both
        // entries, even for the same key, so these are a list and not a dictionary
        readonly List<KeyValuePair<TKey, TEntry>> detached =
            new List<KeyValuePair<TKey, TEntry>> ();
        readonly Func<TKey, TEntry> install;
        readonly Action<TKey, TEntry> release;
        readonly Func<TKey, bool> destroyed;

        /// <summary>
        /// Create a set of overrides, registered with <see cref="ClientOwnedState" />. The
        /// release delegate restores the state the install delegate saved, and must handle
        /// a destroyed key.
        /// </summary>
        public ClientOwnedOverrides (Func<TKey, TEntry> install, Action<TKey, TEntry> release, Func<TKey, bool> destroyed)
        {
            this.install = install;
            this.release = release;
            this.destroyed = destroyed;
            ClientOwnedState.Register (this);
        }

        /// <summary>
        /// Whether the given object is being overridden.
        /// </summary>
        public bool IsSet (TKey key)
        {
            return entries.ContainsKey (key);
        }

        /// <summary>
        /// The override for the given object, or null if it is not being overridden.
        /// </summary>
        public TEntry Get (TKey key)
        {
            TEntry entry;
            return entries.TryGetValue (key, out entry) ? entry : null;
        }

        /// <summary>
        /// The override for the given object, re-tagged with the calling client, or
        /// null if it is not being overridden. Used when changing a live override's
        /// command.
        /// </summary>
        public TEntry Own (TKey key)
        {
            var entry = Get (key);
            if (entry != null)
                entry.Owner = CallContext.Client;
            return entry;
        }

        /// <summary>
        /// Enable or disable the override on the given object. Enabling installs the
        /// override (or re-tags an existing one) owned by the calling client;
        /// disabling releases it.
        /// </summary>
        public void Set (TKey key, bool enabled)
        {
            var entry = Get (key);
            if (entry != null) {
                if (enabled)
                    entry.Owner = CallContext.Client;
                else {
                    release (key, entry);
                    entries.Remove (key);
                }
            } else if (enabled) {
                entry = install (key);
                entry.Owner = CallContext.Client;
                entries [key] = entry;
            }
        }

        /// <summary>
        /// Release the overrides whose key object has been destroyed or whose owning
        /// client has disconnected.
        /// </summary>
        public void Sweep ()
        {
            Drop (true);
        }

        /// <summary>
        /// Release the overrides whose key object has been destroyed, keeping those whose
        /// client has merely gone: an override on an object that is still there is still
        /// installed on it, and releasing it is what puts the object back.
        /// </summary>
        public void RemoveDestroyed ()
        {
            Drop (false);
        }

        // Release the overrides whose object is destroyed, and when disconnected is set,
        // those whose client has disconnected
        void Drop (bool disconnected)
        {
            if (entries.Count == 0)
                return;
            try {
                foreach (var entry in entries) {
                    if (destroyed (entry.Key) || (disconnected && ClientConnections.Disconnected (entry.Value.Owner)))
                        finished.Add (entry.Key);
                }
                for (var i = 0; i < finished.Count; i++) {
                    var key = finished [i];
                    release (key, entries [key]);
                    entries.Remove (key);
                }
            } finally {
                finished.Clear ();
            }
        }

        /// <summary>
        /// Release all overrides, whoever owns them.
        /// </summary>
        public void Clear ()
        {
            foreach (var entry in entries)
                release (entry.Key, entry.Value);
            entries.Clear ();
        }

        /// <summary>
        /// Take every override out of the collection, to be released by a later call to
        /// <see cref="ReleaseDetached" />.
        /// </summary>
        public void Detach ()
        {
            detached.AddRange (entries);
            entries.Clear ();
        }

        /// <summary>
        /// Release the overrides taken out by <see cref="Detach" />.
        /// </summary>
        public void ReleaseDetached ()
        {
            var released = detached.ToList ();
            detached.Clear ();
            foreach (var entry in released)
                release (entry.Key, entry.Value);
        }
    }
}
