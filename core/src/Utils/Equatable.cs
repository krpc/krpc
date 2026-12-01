using System;

namespace KRPC.Utils
{
    /// <summary>
    /// Abstract base class for equatable objects.
    /// Provides implementations of comparison operators.
    /// </summary>
    /// <remarks>
    /// Objects are equal only when they have the same runtime type, so a derived class's object is
    /// a separate object from one of its base class with the same identity.
    /// </remarks>
    public abstract class Equatable<T> : IEquatable<T> where T : class
    {
        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public abstract bool Equals (T other);

        // Collections compare through the interface, so it checks the runtime type as Equals (object) does
        bool IEquatable<T>.Equals (T other)
        {
            return Equals ((object)other);
        }

        /// <summary>
        /// Hash the object.
        /// </summary>
        public override abstract int GetHashCode ();

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public sealed override bool Equals (object obj)
        {
            if (ReferenceEquals (this, obj))
                return true;
            if (ReferenceEquals (obj, null))
                return false;
            return obj.GetType () == GetType () && Equals ((T)obj);
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public static bool operator == (Equatable<T> lhs, Equatable<T> rhs)
        {
            if (ReferenceEquals (lhs, null) || ReferenceEquals (rhs, null))
                return ReferenceEquals (lhs, rhs);
            if (ReferenceEquals (lhs, rhs))
                return true;
            return lhs.Equals (rhs);
        }

        /// <summary>
        /// Returns true if the objects are not equal.
        /// </summary>
        public static bool operator != (Equatable<T> lhs, Equatable<T> rhs)
        {
            return !(lhs == rhs);
        }
    }
}
