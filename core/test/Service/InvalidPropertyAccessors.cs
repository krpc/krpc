using System.Collections.Generic;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    // Properties that set an accessor's setting where the check refuses it. The class is not a
    // KRPCClass, so that the scan of the test assembly skips it.
    public class InvalidPropertyAccessors
    {
        [KRPCProperty (GetterGameScene = GameScene.Flight)]
        public int GetterGameSceneWithoutAGetter {
            set { }
        }

        [KRPCProperty (SetterGameScene = GameScene.Flight)]
        public int SetterGameSceneWithoutASetter {
            get { return 0; }
        }

        [KRPCProperty]
        public string NullableGetter {
            [KRPCNullable]
            get { return null; }
            set { }
        }

        [KRPCProperty]
        public IList<string> NullableGetterElementAndValue {
            [KRPCNullable, KRPCNullable (Position.Element)]
            get { return null; }
            set { }
        }

        [KRPCProperty]
        public string NullableSetterValue {
            get { return null; }
            [param: KRPCNullable]
            set { }
        }

        [KRPCProperty]
        public string NullablePropertySetter {
            get { return null; }
        }

        [KRPCPropertySetter (nameof (NullablePropertySetter))]
        public Operation SetNullablePropertySetter ([KRPCNullable] string value)
        {
            return Operation.Of ();
        }
    }
}
