using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace KRPC.Test.Utils
{
    sealed class MyEquatable : KRPC.Utils.Equatable<MyEquatable>
    {
        public readonly string Key;

        public MyEquatable (string key)
        {
            Key = key;
        }

        public sealed override bool Equals (MyEquatable other)
        {
            return Key == other.Key;
        }

        public sealed override int GetHashCode ()
        {
            return Key.GetHashCode ();
        }
    }

    class BaseEquatable : KRPC.Utils.Equatable<BaseEquatable>
    {
        public readonly string Key;

        public BaseEquatable (string key)
        {
            Key = key;
        }

        public sealed override bool Equals (BaseEquatable other)
        {
            return Key == other.Key;
        }

        public sealed override int GetHashCode ()
        {
            return Key.GetHashCode ();
        }
    }

    sealed class DerivedEquatable : BaseEquatable
    {
        public DerivedEquatable (string key) : base (key)
        {
        }
    }

    [TestFixture]
    public class EquatableTest
    {
        static readonly MyEquatable obj1 = new MyEquatable ("foo");
        static readonly MyEquatable obj1a = obj1;
        static readonly MyEquatable obj2 = new MyEquatable ("foo");
        static readonly MyEquatable obj3 = new MyEquatable ("bar");

        [Test]
        public void EqualsTMethod ()
        {
            Assert.True (obj1.Equals (obj1a));
            Assert.True (obj1.Equals (obj2));
            Assert.False (obj1.Equals (obj3));
        }

        [Test]
        public void EqualsObjectMethod ()
        {
            Assert.True (obj1.Equals ((object)obj1a));
            Assert.True (obj1.Equals ((object)obj2));
            Assert.False (obj1.Equals ((object)obj3));
            Assert.False (obj1.Equals ("foo"));
        }

        [Test]
        public void EqualityOperator ()
        {
            Assert.True (obj1 == obj1a);
            Assert.True (obj1 == obj2);
            Assert.False (obj1 == obj3);
            Assert.False (obj1 != obj1a);
            Assert.False (obj1 != obj2);
            Assert.True (obj1 != obj3);
        }

        [Test]
        public void HashCodes ()
        {
            Assert.AreEqual (obj1.GetHashCode (), obj1.GetHashCode ());
            Assert.AreEqual (obj1.GetHashCode (), obj2.GetHashCode ());
            Assert.AreNotEqual (obj1.GetHashCode (), obj3.GetHashCode ());
        }

        [Test]
        public void NullReferences ()
        {
            Assert.False (obj1 == null);
            Assert.False (null == obj1);
            Assert.True (obj1 != null);
            Assert.True (null != obj1);
        }

        [Test]
        public void DerivedClass ()
        {
            var baseObj = new BaseEquatable ("foo");
            var derivedObj = new DerivedEquatable ("foo");
            Assert.False (baseObj.Equals ((object)derivedObj));
            Assert.False (derivedObj.Equals ((object)baseObj));
            Assert.False (baseObj == derivedObj);
            Assert.True (baseObj != derivedObj);
            Assert.True (derivedObj == new DerivedEquatable ("foo"));
            Assert.False (((IEquatable<BaseEquatable>)baseObj).Equals (derivedObj));
            Assert.False (EqualityComparer<BaseEquatable>.Default.Equals (baseObj, derivedObj));
            Assert.False (new HashSet<BaseEquatable> { baseObj }.Contains (derivedObj));
        }
    }
}
