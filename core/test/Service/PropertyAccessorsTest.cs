using System;
using KRPC.Service;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class PropertyAccessorsTest
    {
        // Not a kRPC class, so that the scan of the test assembly skips it
        public class Deprecations
        {
            [Obsolete ("Property")]
            public int Property {
                get { return 0; }
                [Obsolete ("Setter")]
                set { }
            }

            public int Accessor {
                get { return 0; }
                [Obsolete ("Setter")]
                set { }
            }
        }

        [TestCase ("Property", false, true, "Property")]
        [TestCase ("Property", true, true, "Setter")]
        [TestCase ("Accessor", false, false, "")]
        [TestCase ("Accessor", true, true, "Setter")]
        public void Deprecation (string name, bool isSetter, bool deprecated, string reason)
        {
            var property = typeof (Deprecations).GetProperty (name);
            string actualReason;
            var accessor = isSetter ? property.GetSetMethod () : property.GetGetMethod ();
            Assert.AreEqual (deprecated, AttributeUtils.GetPropertyDeprecated (property, accessor, out actualReason));
            Assert.AreEqual (reason, actualReason);
        }
    }
}
