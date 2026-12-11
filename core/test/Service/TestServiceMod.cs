using System.Collections.Generic;
using KRPC.Mods;
using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    // The integrations for the KRPCRequiresMod tests. TestMod's main assembly is this test assembly,
    // so a test loads it with the assembly to make it available, or without to make it
    // unavailable. OtherTestMod is never installed.

    public sealed class TestMod : ModAPI
    {
        TestMod () : base ("TestMod", "KRPC.Core.Test")
        {
        }

        /// <summary>
        /// Why the mod is not ready, or null when it is.
        /// </summary>
        public static string Unready;

        protected override void Bind (ModBinder mod)
        {
        }

        protected override string NotReady ()
        {
            return Unready;
        }

        /// <summary>
        /// Load the integrations, with the mod installed or not.
        /// </summary>
        public static void Load (bool installed)
        {
            ModAPI.LoadAll (new Assemblies (installed), new [] { typeof (TestMod), typeof (SecondTestMod), typeof (OtherTestMod) });
        }

        sealed class Assemblies : IModAssemblies
        {
            readonly bool installed;

            public Assemblies (bool installed)
            {
                this.installed = installed;
            }

            public IEnumerable<LoadedAssembly> Loaded {
                get {
                    if (installed)
                        yield return new LoadedAssembly (typeof (TestMod).Assembly, "/GameData/Test/KRPC.Core.Test.dll");
                }
            }
        }
    }

    public sealed class SecondTestMod : ModAPI
    {
        SecondTestMod () : base ("SecondTestMod", "KRPC.Core.Test")
        {
        }

        /// <summary>
        /// Why the mod is not ready, or null when it is.
        /// </summary>
        public static string Unready;

        protected override void Bind (ModBinder mod)
        {
        }

        protected override string NotReady ()
        {
            return Unready;
        }
    }

    public sealed class OtherTestMod : ModAPI
    {
        OtherTestMod () : base ("OtherTestMod", "NoSuchAssembly")
        {
        }

        protected override void Bind (ModBinder mod)
        {
        }
    }

    // Sets its game scenes, so a class derived from another service's class does not take that
    // service's
    [KRPCService (GameScene = GameScene.All)]
    [KRPCRequiresMod (typeof (TestMod))]
    public static class TestServiceMod
    {
        [KRPCProperty]
        public static bool Available {
            get { return ModAPI.Get<TestMod> ().IsAvailable; }
        }

        [KRPCProperty]
        public static int Number {
            get { return 42; }
        }

        [KRPCProcedure]
        public static TestModClass CreateClass ()
        {
            return new TestModClass ();
        }

        [KRPCProcedure]
        [KRPCRequiresMod (typeof (OtherTestMod))]
        public static int OtherModProcedure ()
        {
            return 43;
        }

        [KRPCProcedure]
        [KRPCRequiresMod (typeof (OtherTestMod))]
        [KRPCRequiresMod (typeof (TestMod))]
        public static int AnyModProcedure ()
        {
            return 45;
        }

        [KRPCProcedure]
        [KRPCRequiresMod (typeof (TestMod), typeof (OtherTestMod))]
        public static int AllModsProcedure ()
        {
            return 46;
        }

        [KRPCProcedure]
        [KRPCRequiresMod (typeof (TestMod))]
        [KRPCRequiresMod (typeof (SecondTestMod))]
        public static int EitherModProcedure ()
        {
            return 47;
        }

        // A getter that takes the service's mod, and a setter that needs OtherTestMod in its place
        [KRPCProperty]
        public static int Tuning {
            get { return 48; }
            [KRPCRequiresMod (typeof (OtherTestMod))]
            set { }
        }

        // A getter that needs SecondTestMod in place of the property's mod, and a setter that
        // takes the property's
        [KRPCProperty]
        [KRPCRequiresMod (typeof (OtherTestMod))]
        public static int Trim {
            [KRPCRequiresMod (typeof (SecondTestMod))]
            get { return 49; }
        }

        [KRPCPropertySetter (nameof (Trim))]
        public static Operation SetTrim (int value)
        {
            return Operation.Of ();
        }

        // A setter operation that needs OtherTestMod in place of the service's mod
        [KRPCProperty]
        public static int Gain {
            get { return 50; }
        }

        [KRPCPropertySetter (nameof (Gain))]
        [KRPCRequiresMod (typeof (OtherTestMod))]
        public static Operation SetGain (int value)
        {
            return Operation.Of ();
        }
    }

    [KRPCClass (Service = "TestServiceMod")]
    public class TestModClass
    {
        [KRPCProperty]
        public int Number {
            get { return 44; }
        }
    }

    // A class of a service that requires a mod, derived from a class of a service that does not
    [KRPCClass (Service = "TestServiceMod")]
    public class TestModDerivedClass : TestBaseClass3
    {
        [KRPCMethod]
        public void OwnMethod ()
        {
        }
    }

    public sealed class NoConstructorTestMod : ModAPI
    {
        public NoConstructorTestMod (string name) : base (name, "NoSuchAssembly")
        {
        }

        protected override void Bind (ModBinder mod)
        {
        }
    }

    // Not a KRPCClass, so that the scan of the test assembly skips it
    internal static class InvalidRequiresMod
    {
        [KRPCRequiresMod (typeof (string))]
        public static void NotAModAPI ()
        {
        }

        [KRPCRequiresMod (typeof (NoConstructorTestMod))]
        public static void NoConstructor ()
        {
        }

        [KRPCRequiresMod]
        public static void NoMods ()
        {
        }
    }
}
