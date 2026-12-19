using KRPC.Service.Attributes;

namespace Extending
{
    using KRPC.SpaceCenter;
    using KRPC.SpaceCenter.Services.Parts;

    public class TestFlightFailure : PartModule {
        public bool failed;
    }

    // [docs]
    [KRPCClass (Service = "TestFlight")]
    public class FailureModule : Module<TestFlightFailure> {
        internal FailureModule (Part part, ModuleRef reference)
            : base (part, reference)
        {
        }

        /// <summary>Whether the part has failed.</summary>
        [KRPCProperty]
        public bool Failed {
            get { return InternalModule.failed; }
        }
    }

    public static class TestFlightExtensions {
        /// <summary>
        /// The failure module of the part, or <c>null</c> if it
        /// does not have one.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public static FailureModule GetFailureModule (this Part part)
        {
            var reference =
                ModuleRef.ForType<TestFlightFailure> (part.InternalPart);
            return reference == ModuleRef.None
                ? null : new FailureModule (part, reference);
        }
    }
    // [/docs]

    // [docs-named]
    public sealed class SensorModules : ModuleNames {
        public SensorModules () : base ("TestFlightSensor")
        {
        }
    }

    [KRPCClass (Service = "TestFlight")]
    public class SensorModule : NamedModule<SensorModules> {
        internal SensorModule (Part part, ModuleRef reference)
            : base (part, reference)
        {
        }
    }
    // [/docs-named]
}
