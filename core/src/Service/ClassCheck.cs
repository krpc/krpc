using System;
using System.Collections.Generic;

namespace KRPC.Service
{
    /// <summary>
    /// A check of the classes the scanner loads, added by a service assembly. The scanner
    /// creates each subclass once every class is loaded, runs it, and reports its errors with
    /// its own.
    /// </summary>
    /// <remarks>
    /// The derived class has a public constructor that takes no arguments.
    /// </remarks>
    public abstract class ClassCheck
    {
        /// <summary>
        /// The errors in the given classes, each with the class it is in.
        /// </summary>
        /// <param name="classes">The types of the classes that loaded.</param>
        public abstract IEnumerable<KeyValuePair<Type, string>> Check (IList<Type> classes);
    }
}
