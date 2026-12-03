using System;
using System.Collections.Generic;

namespace KRPC.Server
{
    /// <summary>
    /// The errors of each server, by its id, that the server window shows under it: from its
    /// last start or stop, or the last save of its settings. A server with no errors has no
    /// entry.
    /// </summary>
    public sealed class ServerErrors
    {
        static readonly IList<string> none = new List<string> ().AsReadOnly ();
        readonly Dictionary<Guid, List<string>> errors = new Dictionary<Guid, List<string>> ();

        /// <summary>
        /// The errors of a server, empty if it has none. Read each frame by the server
        /// window, so it allocates nothing, when looped over by index.
        /// </summary>
        public IList<string> this [Guid id] {
            get {
                List<string> result;
                return errors.TryGetValue (id, out result) ? result : none;
            }
        }

        /// <summary>
        /// Replace the errors of a server, such as with those of a save of its settings. No
        /// errors leave no entry.
        /// </summary>
        public void Set (Guid id, IEnumerable<string> errors)
        {
            var list = new List<string> (errors);
            if (list.Count > 0)
                this.errors [id] = list;
            else
                Clear (id);
        }

        /// <summary>
        /// Clear the errors of a server.
        /// </summary>
        public void Clear (Guid id)
        {
            errors.Remove (id);
        }
    }
}
