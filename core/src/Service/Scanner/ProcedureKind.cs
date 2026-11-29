namespace KRPC.Service.Scanner
{
    /// <summary>
    /// The kind of member a procedure implements, of a service or of the class in
    /// <see cref="ProcedureSignature.ClassName"/>.
    /// </summary>
    public enum ProcedureKind
    {
        /// <summary>
        /// A method, e.g. <c>Foo</c> or <c>Class_Foo</c>.
        /// </summary>
        Method,
        /// <summary>
        /// A static method of a class, e.g. <c>Class_static_Foo</c>.
        /// </summary>
        StaticMethod,
        /// <summary>
        /// The getter of a property, e.g. <c>get_Foo</c> or <c>Class_get_Foo</c>.
        /// </summary>
        Getter,
        /// <summary>
        /// The setter of a property, e.g. <c>set_Foo</c> or <c>Class_set_Foo</c>.
        /// </summary>
        Setter
    }
}
