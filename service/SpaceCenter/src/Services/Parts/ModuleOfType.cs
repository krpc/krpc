namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The base of a class for one type of part module, known when the class compiles.
    /// <see cref="Part.Modules"/> returns a module of type <typeparamref name="TPartModule"/>,
    /// or of a type derived from it, as an object of the derived class.
    /// </summary>
    /// <remarks>
    /// The derived class has a constructor taking a <see cref="Part"/> and a
    /// <see cref="ModuleRef"/>, which it passes to this class.
    /// </remarks>
    public abstract class Module<TPartModule> : Module where TPartModule : PartModule
    {
        /// <summary>
        /// Create a module for one of the part's modules.
        /// </summary>
        protected Module (Part part, ModuleRef reference)
            : base (part, reference)
        {
        }

        /// <summary>
        /// The underlying KSP part module.
        /// </summary>
        protected new TPartModule InternalModule {
            get { return (TPartModule)base.InternalModule; }
        }
    }
}
