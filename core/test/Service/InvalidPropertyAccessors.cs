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
    }
}
