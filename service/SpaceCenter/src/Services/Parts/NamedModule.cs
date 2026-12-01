using System.Collections.Generic;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// The names of the part module types that a <see cref="NamedModule{TNames}"/> class stands
    /// for, as a part's cfg file names them.
    /// </summary>
    public abstract class ModuleNames
    {
        /// <summary>
        /// Create the list of names.
        /// </summary>
        protected ModuleNames (params string[] names)
        {
            Names = names;
        }

        /// <summary>
        /// The names of the part module types.
        /// </summary>
        public IList<string> Names { get; private set; }
    }

    /// <summary>
    /// The base of a class for part modules whose types are found by name when the game runs,
    /// such as those of a mod the class does not reference. <see cref="Part.Modules"/> returns a
    /// module whose type, or one of its base types, is named in <typeparamref name="TNames"/> as
    /// an object of the derived class.
    /// </summary>
    /// <remarks>
    /// The derived class has a constructor taking a <see cref="Part"/> and a
    /// <see cref="ModuleRef"/>, which it passes to this class. A <see cref="Module{TPartModule}"/>
    /// class for the same module type takes precedence.
    /// </remarks>
    public abstract class NamedModule<TNames> : Module where TNames : ModuleNames, new()
    {
        /// <summary>
        /// Create a module for one of the part's modules.
        /// </summary>
        protected NamedModule (Part part, ModuleRef reference)
            : base (part, reference)
        {
        }
    }
}
