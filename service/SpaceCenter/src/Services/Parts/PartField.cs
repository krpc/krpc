using System;
using System.Globalization;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using ObjectDestroyedException = KRPC.Service.KRPC.ObjectDestroyedException;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// A field of a part module. Obtained by calling <see cref="Module.FieldList"/>.
    /// </summary>
    /// <remarks>
    /// Setting a field runs the callbacks that the right-click menu of the part runs.
    /// Setting a field in flight throws an exception if the menu changes it only in the editor.
    /// </remarks>
    [KRPCClass (Service = "SpaceCenter")]
    public class PartField : Equatable<PartField>, IGameObjectState
    {
        readonly string name;

        internal PartField (Module module, BaseField partField)
        {
            Module = module;
            name = partField.name;
        }

        /// <summary>
        /// The underlying KSP field, found on the module by its identifier.
        /// </summary>
        BaseField InternalField {
            get {
                var partField = Module.InternalModule.Fields [name];
                if (partField == null)
                    throw new ObjectDestroyedException (
                        "The part module no longer has a field called " + name + ".");
                return partField;
            }
        }

        /// <summary>
        /// The state of the module this belongs to.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Module.GameObjectState; }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (PartField other)
        {
            return !ReferenceEquals (other, null) && Module == other.Module && name == other.name;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Module).And (name);
        }

        /// <summary>
        /// The part module that contains this field.
        /// </summary>
        [KRPCProperty]
        public Module Module { get; private set; }

        /// <summary>
        /// The identifier of the field. This is stable and does not change between game versions,
        /// unlike <see cref="GuiName"/>.
        /// </summary>
        [KRPCProperty]
        public string Name {
            get { return name; }
        }

        /// <summary>
        /// The name of the field, as displayed in the right-click menu of the part. This may be
        /// empty for fields that are not visible in the menu.
        /// </summary>
        [KRPCProperty]
        public string GuiName {
            get { return InternalField.guiName; }
        }

        /// <summary>
        /// Whether the field is visible in the right-click menu of the part, in the current scene
        /// (flight or editor).
        /// </summary>
        [KRPCProperty]
        public bool Visible {
            get { return HighLogic.LoadedSceneIsEditor ? InternalField.guiActiveEditor : InternalField.guiActive; }
        }

        /// <summary>
        /// The type of the field.
        /// </summary>
        [KRPCProperty]
        public FieldType Type {
            get { return TypeOf (InternalField.FieldInfo.FieldType); }
        }

        static FieldType TypeOf (Type type)
        {
            if (type == typeof (bool))
                return FieldType.Boolean;
            if (type == typeof (float))
                return FieldType.Float;
            if (type == typeof (double))
                return FieldType.Double;
            if (type == typeof (string))
                return FieldType.String;
            if (type.IsEnum ||
                type == typeof (int) || type == typeof (short) || type == typeof (long) ||
                type == typeof (byte) || type == typeof (sbyte) ||
                type == typeof (uint) || type == typeof (ushort) || type == typeof (ulong))
                return FieldType.Integer;
            return FieldType.Unknown;
        }

        /// <summary>
        /// BaseField.SetValue fails silently if the value being set is of the wrong type.
        /// (It only outputs a message to the debug log, it does not throw on error.)
        /// This method first checks that the type of the field is assignable from the type
        /// of the value being set, and throws an exception if not.
        /// </summary>
        void Assign (object value)
        {
            var type = InternalField.FieldInfo.FieldType;
            if (!type.IsAssignableFrom (value.GetType ()))
                throw new ArgumentException (
                    "Cannot set field with type " + type + " to a value of type " + value.GetType ());
            SetValue (value);
        }

        /// <summary>
        /// Set the field as the part's right-click menu does. Some modules act on a change
        /// only through the UI control callback, such as B9PartSwitch switching subtype.
        /// </summary>
        void SetValue (object value)
        {
            var field = InternalField;
            var editor = HighLogic.LoadedSceneIsEditor;
            if (!editor && ChangesOnlyInEditor (field))
                throw new InvalidOperationException (
                    "Field " + name + " can only be set in the editor");
            var host = Module.InternalModule;
            var oldValue = field.GetValue (host);
            field.SetValue (value, host);
            if (Equals (oldValue, field.GetValue (host)))
                return;
            var control = editor ? field.uiControlEditor : field.uiControlFlight;
            if (control != null && control.onFieldChanged != null)
                control.onFieldChanged (field, oldValue);
            if (editor && (control == null || !control.suppressEditorShipModified))
                GameEvents.onEditorShipModified.Fire (EditorLogic.fetch.ship);
        }

        /// <summary>
        /// Whether the module acts on a change to the field only through its editor menu
        /// control, such as B9PartSwitch's subtype selector.
        /// </summary>
        static bool ChangesOnlyInEditor (BaseField field)
        {
            var editor = field.uiControlEditor;
            var flight = field.uiControlFlight;
            return editor != null && editor.onFieldChanged != null && (flight == null || flight.onFieldChanged == null);
        }

        void CheckType (FieldType expected)
        {
            if (Type != expected)
                throw new InvalidOperationException (
                    "Field " + InternalField.name + " has type " + Type + ", not " + expected);
        }

        /// <summary>
        /// The value of the field, as a string. This works for fields of any type, and returns the
        /// same string that is shown in the right-click menu of the part.
        /// </summary>
        /// <remarks>
        /// Setting the value using this property is only permitted for string fields. Use the typed
        /// properties (<see cref="BoolValue"/>, <see cref="IntValue"/>, <see cref="FloatValue"/>,
        /// <see cref="DoubleValue"/>) to set fields of other types.
        /// </remarks>
        [KRPCProperty]
        public string Value {
            get { return InternalField.GetValueString (Module.InternalModule); }
            set { Assign (value); }
        }

        /// <summary>
        /// The value of a boolean field.
        /// </summary>
        /// <remarks>
        /// The getter throws an exception if the field is not a boolean field
        /// (see <see cref="PartField.Type"/>).
        /// </remarks>
        [KRPCProperty]
        public bool BoolValue {
            get {
                CheckType (FieldType.Boolean);
                return Convert.ToBoolean (InternalField.GetValue (Module.InternalModule), CultureInfo.InvariantCulture);
            }
            set { Assign (value); }
        }

        /// <summary>
        /// The value of an integer field.
        /// </summary>
        /// <remarks>
        /// The getter throws an exception if the field is not an integer field
        /// (see <see cref="PartField.Type"/>).
        /// </remarks>
        [KRPCProperty]
        public int IntValue {
            get {
                CheckType (FieldType.Integer);
                return Convert.ToInt32 (InternalField.GetValue (Module.InternalModule), CultureInfo.InvariantCulture);
            }
            set { Assign (value); }
        }

        /// <summary>
        /// The value of a single precision floating point field.
        /// </summary>
        /// <remarks>
        /// The getter throws an exception if the field is not a single precision floating point
        /// field (see <see cref="PartField.Type"/>).
        /// </remarks>
        [KRPCProperty]
        public float FloatValue {
            get {
                CheckType (FieldType.Float);
                return Convert.ToSingle (InternalField.GetValue (Module.InternalModule), CultureInfo.InvariantCulture);
            }
            set { Assign (value); }
        }

        /// <summary>
        /// The value of a double precision floating point field.
        /// </summary>
        /// <remarks>
        /// The getter throws an exception if the field is not a double precision floating point
        /// field (see <see cref="PartField.Type"/>).
        /// </remarks>
        [KRPCProperty]
        public double DoubleValue {
            get {
                CheckType (FieldType.Double);
                return Convert.ToDouble (InternalField.GetValue (Module.InternalModule), CultureInfo.InvariantCulture);
            }
            set { Assign (value); }
        }

        /// <summary>
        /// Set the value of the field to its original value.
        /// </summary>
        /// <remarks>
        /// The original value is the value the field had when the part was loaded.
        /// Works for any field, including those not visible in the right-click menu.
        /// </remarks>
        [KRPCMethod]
        public void Reset ()
        {
            // Note: BaseField.SetOriginalValue snapshots the current value as the original.
            var original = InternalField.originalValue;
            if (original == null && InternalField.FieldInfo.FieldType.IsValueType)
                return;
            SetValue (original);
        }
    }
}
