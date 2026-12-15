using System.Collections.Generic;
using KRPC.SpaceCenter.Services.Parts;
using KRPC.Utils;

namespace KRPC.SpaceCenter
{
    /// <summary>
    /// Addon to apply forces to parts.
    /// </summary>
    [KSPAddon (KSPAddon.Startup.Flight, false)]
    public sealed class PartForcesAddon : ClientCleanupAddon
    {
        static readonly ClientOwnedObjects<Force> forces =
            new ClientOwnedObjects<Force> ();
        // An instantaneous force is applied in the update it was added in and is never
        // handed to the client, so it has no identifier in the object store.
        static readonly ClientOwnedObjects<Force> instantaneousForces =
            new ClientOwnedObjects<Force> (givenToClients: false);

        static readonly IClientOwnedCollection[] collections = { forces, instantaneousForces };

        /// <summary>
        /// The forces currently being applied.
        /// </summary>
        protected override IEnumerable<IClientOwnedCollection> Collections {
            get { return collections; }
        }

        /// <summary>
        /// Add a force
        /// </summary>
        static internal void Add (Force force)
        {
            forces.Add (force);
        }

        /// <summary>
        /// Add an instantaneous force
        /// </summary>
        static internal void AddInstantaneous (Force force)
        {
            instantaneousForces.Add (force);
        }

        /// <summary>
        /// Remove a force. Throws an exception if the calling client did not add it, which is
        /// also what a force let go of on a scene change looks like.
        /// </summary>
        static internal void Remove (Force force)
        {
            forces.RemoveOwnedByCaller (force, "Force");
        }

        /// <summary>
        /// Apply the forces to the parts, first dropping the forces of any client that
        /// has disconnected, and those on a part the game has destroyed, so that neither
        /// is applied again.
        /// </summary>
        public void FixedUpdate ()
        {
            Sweep ();
            forces.RemoveDestroyed ();
            instantaneousForces.RemoveDestroyed ();
            foreach (var force in instantaneousForces.Items)
                force.Update ();
            instantaneousForces.Clear ();
            foreach (var force in forces.Items)
                force.Update ();
        }
    }
}
