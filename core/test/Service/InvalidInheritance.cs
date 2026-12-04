using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    // Classes for the inherited member checks. They are not KRPCClasses, so that the scan of
    // the test assembly skips them.

    public class HidesABaseMethod : TestBaseClass3
    {
        [KRPCMethod]
        public new void BaseMethod ()
        {
        }
    }

    public class HidesABaseProperty : TestBaseClass3
    {
        [KRPCProperty]
        public new int BaseProperty { get; set; }
    }

    public class HidesABasePropertyWithAMethod : TestBaseClass3
    {
        [KRPCMethod]
        public new void BaseProperty ()
        {
        }
    }

    public class HidesAVirtualMethod : TestBaseClass3
    {
        [KRPCMethod]
        public new string VirtualMethod ()
        {
            return string.Empty;
        }
    }

    public class OverridesAMethod : TestBaseClass3
    {
        [KRPCMethod]
        public override string VirtualMethod ()
        {
            return string.Empty;
        }
    }

    public class OverridesAMethodWithoutTheAttribute : TestBaseClass3
    {
        public override string VirtualMethod ()
        {
            return string.Empty;
        }
    }

    public class OverridesAProperty : TestBaseClass3
    {
        [KRPCProperty]
        public override int VirtualProperty { get; set; }
    }

    public class OverridesAPropertyWithoutTheAttribute : TestBaseClass3
    {
        public override int VirtualProperty {
            get { return 0; }
        }
    }

    public class OverridesAMethodOfTheBaseOfItsBase : TestDerivedClass3
    {
        public override string VirtualMethod ()
        {
            return string.Empty;
        }
    }

    public class HidesABasePropertyWithoutTheAttribute : TestBaseClass3
    {
        public new int BaseProperty { get; set; }
    }

    public class OverridesAMethodInAnIntermediateClass : TestBaseClass3
    {
        public override string VirtualMethod ()
        {
            return string.Empty;
        }
    }

    public class DerivesFromAClassThatOverridesAMethod : OverridesAMethodInAnIntermediateClass
    {
    }

    public class SharesTheNameOfABaseStaticMethod : TestBaseClass3
    {
        [KRPCMethod]
        public static new void BaseStaticMethod ()
        {
        }
    }

    public class SharesTheNameOfABaseStaticMethodInAnIntermediateClass : SharesTheNameOfABaseStaticMethod
    {
    }
}
