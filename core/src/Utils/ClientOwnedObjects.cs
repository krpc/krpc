using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Server;
using KRPC.Service;

namespace KRPC.Utils
{
    /// <summary>
    /// A collection of objects, each tagged with the client that added it, so that an
    /// object can be released when its client disconnects. Objects added outside an
    /// RPC have a null owner and are only released when the collection is cleared.
    /// </summary>
    public sealed class ClientOwnedObjects<T> : IClientOwnedCollection where T : class
    {
        sealed class Entry
        {
            public T Object;
            public IClient Owner;
        }

        readonly List<Entry> entries = new List<Entry> ();
        readonly List<Entry> detached = new List<Entry> ();
        readonly Action<T> release;
        readonly bool givenToClients;

        /// <summary>
        /// Create a collection, registered with <see cref="ClientOwnedState" />. The release
        /// action runs on each object that <see cref="Sweep" /> and the Clear methods
        /// release. A collection whose objects are never given to clients passes false for
        /// <paramref name="givenToClients" />, as it has no object store entries to sweep.
        /// </summary>
        public ClientOwnedObjects (Action<T> release = null, bool givenToClients = true)
        {
            this.release = release;
            this.givenToClients = givenToClients;
            ClientOwnedState.Register (this);
        }

        /// <summary>
        /// Add an object, owned by the client making the current RPC (or unowned if
        /// there is no current RPC).
        /// </summary>
        /// <returns>The object.</returns>
        public TObject Add<TObject> (TObject obj) where TObject : T
        {
            entries.Add (new Entry { Object = obj, Owner = CallContext.Client });
            return obj;
        }

        /// <summary>
        /// Remove an object, regardless of its owner, without invoking the release
        /// action.
        /// </summary>
        public void Remove (T obj)
        {
            var index = entries.FindIndex (x => ReferenceEquals (x.Object, obj));
            if (index < 0)
                return;
            entries.RemoveAt (index);
            LetGo (1);
        }

        /// <summary>
        /// Remove an object that the client making the current RPC owns, without invoking
        /// the release action. Throws an exception if the client did not add the object.
        /// </summary>
        /// <remarks>
        /// The message names one cause for an object another client owns, an object never
        /// added, and an object the collection detached on a scene change.
        /// </remarks>
        public void RemoveOwnedByCaller (T obj, string name)
        {
            CheckOwnedByCaller (obj, name);
            Remove (obj);
        }

        /// <summary>
        /// Remove an object that the client making the current RPC owns, and invoke the
        /// release action on it. Throws an exception if the client did not add the object.
        /// </summary>
        public void ReleaseOwnedByCaller (T obj, string name)
        {
            CheckOwnedByCaller (obj, name);
            if (release != null)
                release (obj);
            Remove (obj);
        }

        void CheckOwnedByCaller (T obj, string name)
        {
            var entry = entries.Find (x => ReferenceEquals (x.Object, obj));
            if (entry == null || entry.Owner != CallContext.Client)
                throw new InvalidOperationException (
                    name + " not found among those created by this client");
        }

        /// <summary>
        /// Remove the objects for something the game has destroyed, without invoking the
        /// release action, as there is nothing left to tear down. An object that is not an
        /// <see cref="IGameObjectState" />, or is only unloaded, stays.
        /// </summary>
        /// <remarks>
        /// The object store's sweep calls this on every collection. An addon that acts on
        /// its objects every frame also calls it first. Classifying an object can be
        /// costly, so other addons leave it to the sweep.
        /// </remarks>
        public void RemoveDestroyed ()
        {
            LetGo (entries.RemoveAll (x => {
                var obj = x.Object as IGameObjectState;
                return obj != null && obj.GameObjectState == GameObjectState.Destroyed;
            }));
        }

        /// <summary>
        /// Request a sweep of the object store, if the collection let go of any objects.
        /// </summary>
        /// <remarks>
        /// Removing a line, panel or force raises no game event, so no other sweep request
        /// follows.
        /// </remarks>
        void LetGo (int count)
        {
            if (count > 0 && givenToClients)
                GameState.RequestSweep ();
        }

        /// <summary>
        /// A snapshot of the objects in the collection, safe to iterate while the
        /// collection is modified.
        /// </summary>
        public IEnumerable<T> Items {
            get { return entries.Select (x => x.Object).ToList (); }
        }

        /// <summary>
        /// The number of objects in the collection.
        /// </summary>
        public int Count {
            get { return entries.Count; }
        }

        /// <summary>
        /// The object at an index, in the order added.
        /// </summary>
        /// <remarks>
        /// For a loop that runs every frame, as <see cref="Items" /> copies the collection.
        /// </remarks>
        public T this [int index] {
            get { return entries [index].Object; }
        }

        /// <summary>
        /// Release the objects whose owning client has disconnected.
        /// </summary>
        public void Sweep ()
        {
            ReleaseWhere (x => ClientConnections.Disconnected (x.Owner));
        }

        /// <summary>
        /// Release the objects owned by the given client.
        /// </summary>
        public void Clear (IClient owner)
        {
            ReleaseWhere (x => x.Owner == owner);
        }

        void ReleaseWhere (Predicate<Entry> match)
        {
            var released = 0;
            for (var i = entries.Count - 1; i >= 0; i--) {
                var entry = entries [i];
                if (match (entry)) {
                    entries.RemoveAt (i);
                    released++;
                    if (release != null)
                        release (entry.Object);
                }
            }
            LetGo (released);
        }

        /// <summary>
        /// Release all objects.
        /// </summary>
        public void Clear ()
        {
            ReleaseAll (entries);
        }

        /// <summary>
        /// Release the objects owned by the client making the current RPC, or all objects.
        /// </summary>
        public void Clear (bool callerOnly)
        {
            if (callerOnly)
                Clear (CallContext.Client);
            else
                Clear ();
        }

        /// <summary>
        /// Take every object out of the collection, to be released by a later call to
        /// <see cref="ReleaseDetached" />.
        /// </summary>
        public void Detach ()
        {
            detached.AddRange (entries);
            entries.Clear ();
        }

        /// <summary>
        /// Release the objects taken out by <see cref="Detach" />.
        /// </summary>
        public void ReleaseDetached ()
        {
            ReleaseAll (detached);
        }

        // Empty the list, then release what it held
        void ReleaseAll (List<Entry> list)
        {
            var released = list.ToList ();
            list.Clear ();
            if (release != null)
                foreach (var entry in released)
                    release (entry.Object);
            LetGo (released.Count);
        }
    }
}
