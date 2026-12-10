using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Google.Protobuf;
using KRPC.Service;
using KRPC.Service.Messages;

namespace KRPC.Server.ProtocolBuffers
{
    static class Encoder
    {
        // Used on the game thread only
        static readonly EncodeBuffers buffers = new EncodeBuffers ();

        /// <summary>
        /// Encode an object using the protocol buffer encoding scheme. The spec names the type
        /// the value is encoded as, and which of the positions inside it can hold null.
        /// </summary>
        public static ByteString Encode (object value, TypeSpec spec)
        {
            if (spec == null)
                throw new ArgumentNullException (nameof (spec));
            if (value == null)
                throw new ArgumentNullException (nameof (value));
            using (var buffer = buffers.Push ())
                return EncodeObject (buffer, value, spec, false);
        }

        /// <summary>
        /// Encode a value into a buffer. At a position that allows a null, a presence bool goes
        /// first, followed by the value itself when it is present.
        /// </summary>
        static ByteString EncodeObject (EncodeBuffers.Buffer buffer, object value, TypeSpec spec, bool nullable)
        {
            var stream = buffer.Start ();
            if (nullable)
                stream.WriteBool (value != null);
            if (value != null)
                WriteObject (value, spec, stream);
            return buffer.Finish ();
        }

        /// <summary>
        /// Encode one of the values a collection holds, at the position the given spec
        /// describes.
        /// </summary>
        static ByteString EncodeItem (EncodeBuffers.Buffer buffer, object value, TypeSpec spec)
        {
            return EncodeObject (buffer, value, spec, spec.Nullable);
        }

        /// <summary>
        /// The error for a null at a position that does not allow one. A null carries nothing
        /// about where it came from, so the message names the position and the type holding it.
        /// </summary>
        static ServiceException NullAt (string position, Type type, string reason)
        {
            return new ServiceException (position + " of " + type + " is null; " + reason);
        }

        static void WriteObject (object value, TypeSpec spec, CodedOutputStream stream)
        {
            switch (spec.Kind) {
            case TypeKind.Enum:
            case TypeKind.UndeclaredEnum:
                stream.WriteSInt32 ((int)value);
                break;
            case TypeKind.Double:
                stream.WriteDouble ((double)value);
                break;
            case TypeKind.Single:
                stream.WriteFloat ((float)value);
                break;
            case TypeKind.Int32:
                stream.WriteSInt32 ((int)value);
                break;
            case TypeKind.Int64:
                stream.WriteSInt64 ((long)value);
                break;
            case TypeKind.UInt32:
                stream.WriteUInt32 ((uint)value);
                break;
            case TypeKind.UInt64:
                stream.WriteUInt64 ((ulong)value);
                break;
            case TypeKind.Boolean:
                stream.WriteBool ((bool)value);
                break;
            case TypeKind.String:
                stream.WriteString ((string)value);
                break;
            case TypeKind.Bytes:
                stream.WriteBytes (ByteString.CopyFrom ((byte[])value));
                break;
            case TypeKind.Class:
                WriteObjectValue (value, spec, stream);
                break;
            case TypeKind.Struct:
                WriteStruct (value, spec, stream);
                break;
            case TypeKind.Tuple:
                WriteTuple (value, spec, stream);
                break;
            case TypeKind.List:
                WriteList (value, spec, stream);
                break;
            case TypeKind.Set:
                WriteSet (value, spec, stream);
                break;
            case TypeKind.Dictionary:
                WriteDictionary (value, spec, stream);
                break;
            case TypeKind.Stream:
                stream.WriteUInt64 (((Service.Messages.Stream)value).Id);
                break;
            case TypeKind.Event:
                stream.WriteUInt64 (((Service.Event)value).Stream.Id);
                break;
            case TypeKind.Message:
                WriteMessage (value, stream);
                break;
            default:
                throw new ArgumentException (spec.Type + " is not a serializable type");
            }
        }

        /// <summary>
        /// Write an object as an Object message: its id, and the service and class ids of its
        /// own class when that is not the class the value is declared as.
        /// </summary>
        // We write the fields of the Object message ourselves, as building the message would
        // allocate one for each object in a result
        static void WriteObjectValue (object value, TypeSpec spec, CodedOutputStream stream)
        {
            stream.WriteTag (Schema.KRPC.Object.IdFieldNumber, WireFormat.WireType.Varint);
            stream.WriteUInt64 (ObjectStore.Instance.AddInstance (value));
            if (value.GetType () == spec.Type)
                return;
            var cls = KRPC.Service.Services.Instance.GetObjectClass (value.GetType ());
            if (cls == null || cls.UnderlyingType == spec.Type)
                return;
            stream.WriteTag (Schema.KRPC.Object.ServiceIdFieldNumber, WireFormat.WireType.Varint);
            stream.WriteUInt32 (cls.ServiceId);
            stream.WriteTag (Schema.KRPC.Object.ClassIdFieldNumber, WireFormat.WireType.Varint);
            stream.WriteUInt32 (cls.Id);
        }

        static void WriteTuple (object value, TypeSpec spec, CodedOutputStream stream)
        {
            var encodedTuple = new Schema.KRPC.Tuple ();
            var tupleType = spec.Type;
            using (var buffer = buffers.Push ()) {
                for (int i = 0; i < spec.Types.Count; i++) {
                    var item = TypeUtils.TupleItem (value, i);
                    var itemSpec = spec.Types [i];
                    if (item == null && !itemSpec.Nullable)
                        throw NullAt (
                            "Item " + (i + 1), tupleType, "the item is not nullable");
                    encodedTuple.Items.Add (EncodeItem (buffer, item, itemSpec));
                }
            }
            encodedTuple.WriteTo (stream);
        }

        /// <summary>
        /// Write a structure value as the values of its fields, in the order the structure
        /// declares them, which is the same encoding as a tuple of those values.
        /// </summary>
        static void WriteStruct (object value, TypeSpec spec, CodedOutputStream stream)
        {
            var encodedStruct = new Schema.KRPC.Tuple ();
            var type = spec.Type;
            System.Collections.Generic.IList<PropertyInfo> fields;
            System.Collections.Generic.IList<TypeSpec> specs;
            TypeUtils.GetStructFieldsAndSpecs (type, out fields, out specs);
            using (var buffer = buffers.Push ()) {
                for (int i = 0; i < fields.Count; i++) {
                    var field = fields [i];
                    var fieldSpec = specs [i];
                    var item = field.GetGetMethod ().Invoke (value, null);
                    if (item == null && !fieldSpec.Nullable)
                        throw NullAt (
                            "Field " + field.Name, type, "the field is not nullable");
                    encodedStruct.Items.Add (EncodeItem (buffer, item, fieldSpec));
                }
            }
            encodedStruct.WriteTo (stream);
        }

        static void WriteList (object value, TypeSpec spec, CodedOutputStream stream)
        {
            var encodedList = new Schema.KRPC.List ();
            var list = (IList)value;
            var type = spec.Type;
            var itemSpec = spec.Types [0];
            var nullable = itemSpec.Nullable;
            using (var buffer = buffers.Push ()) {
                foreach (var item in list) {
                    if (item == null && !nullable)
                        throw NullAt ("An element", type, "the element is not nullable");
                    encodedList.Items.Add (EncodeItem (buffer, item, itemSpec));
                }
            }
            encodedList.WriteTo (stream);
        }

        static void WriteSet (object value, TypeSpec spec, CodedOutputStream stream)
        {
            var encodedSet = new Schema.KRPC.Set ();
            var set = (IEnumerable)value;
            var type = spec.Type;
            var itemSpec = spec.Types [0];
            var items = new System.Collections.Generic.List<ByteString> ();
            using (var buffer = buffers.Push ()) {
                foreach (var item in set) {
                    if (item == null)
                        throw NullAt ("An element", type, "a set element cannot be null");
                    items.Add (EncodeObject (buffer, item, itemSpec, false));
                }
            }
            // Sorted, so sets with the same elements encode the same
            items.Sort (EncodingOrder.Instance);
            encodedSet.Items.Add (items);
            encodedSet.WriteTo (stream);
        }

        static void WriteDictionary (object value, TypeSpec spec, CodedOutputStream stream)
        {
            var encodedDictionary = new Schema.KRPC.Dictionary ();
            var type = spec.Type;
            var keySpec = spec.Types [0];
            var valueSpec = spec.Types [1];
            var nullable = valueSpec.Nullable;
            var entries = new System.Collections.Generic.List<Schema.KRPC.DictionaryEntry> ();
            using (var buffer = buffers.Push ()) {
                foreach (DictionaryEntry entry in (IDictionary) value) {
                    if (entry.Key == null)
                        throw NullAt ("A key", type, "a dictionary key cannot be null");
                    if (entry.Value == null && !nullable)
                        throw NullAt ("A value", type, "the value is not nullable");
                    var encodedEntry = new Schema.KRPC.DictionaryEntry ();
                    encodedEntry.Key = EncodeObject (buffer, entry.Key, keySpec, false);
                    encodedEntry.Value = EncodeItem (buffer, entry.Value, valueSpec);
                    entries.Add (encodedEntry);
                }
            }
            // Sorted by key, so dictionaries with the same entries encode the same
            entries.Sort (CompareKeys);
            encodedDictionary.Entries.Add (entries);
            encodedDictionary.WriteTo (stream);
        }

        static readonly Comparison<Schema.KRPC.DictionaryEntry> CompareKeys =
            (x, y) => EncodingOrder.Instance.Compare (x.Key, y.Key);

        /// <summary>
        /// Orders encodings by their bytes as unsigned values, with an encoding that is a prefix
        /// of another first.
        /// </summary>
        sealed class EncodingOrder : System.Collections.Generic.IComparer<ByteString>
        {
            internal static readonly EncodingOrder Instance = new EncodingOrder ();

            public int Compare (ByteString x, ByteString y)
            {
                var length = Math.Min (x.Length, y.Length);
                for (int i = 0; i < length; i++) {
                    if (x [i] != y [i])
                        return x [i].CompareTo (y [i]);
                }
                return x.Length.CompareTo (y.Length);
            }
        }

        static void WriteMessage (object value, CodedOutputStream stream)
        {
            var services = value as Service.Messages.Services;
            if (services == null)
                throw new ArgumentException ("Cannot convert a " + value.GetType () + " to a protobuf message");
            services.ToProtobufMessage ().WriteTo (stream);
        }

        /// <summary>
        /// Decode a value of the type the given spec describes, which says which of the
        /// positions inside it can hold null. Throws an exception if bytes are left over, as
        /// from a value encoded at another type.
        /// </summary>
        public static object Decode (ByteString value, TypeSpec spec)
        {
            return Decode (value, spec, false);
        }

        /// <summary>
        /// Decode a value. At a position that allows a null, a presence bool comes first.
        /// </summary>
        static object Decode (ByteString value, TypeSpec spec, bool nullable)
        {
            var stream = value.CreateCodedInput ();
            try {
                var result = !nullable || ReadBool (stream) ? DecodeValue (stream, spec) : null;
                CheckAtEnd (stream, spec);
                return result;
            } catch (InvalidProtocolBufferException e) {
                throw new ArgumentException (
                    "The value of type " + spec.Type + " cannot be decoded: " + e.Message, e);
            }
        }

        static void CheckAtEnd (CodedInputStream stream, TypeSpec spec)
        {
            if (!stream.IsAtEnd)
                throw new ArgumentException (
                    "The value of type " + spec.Type + " is followed by bytes it does not use");
        }

        /// <summary>
        /// Decode one of the values a collection holds, at the position the given spec
        /// describes.
        /// </summary>
        static object DecodeItem (ByteString value, TypeSpec spec)
        {
            return Decode (value, spec, spec.Nullable);
        }

        // A 32-bit value is read as a 64-bit varint, as protobuf drops the upper bits of a
        // 32-bit read
        static int ReadSInt32 (CodedInputStream stream, TypeSpec spec)
        {
            var value = stream.ReadSInt64 ();
            if (value < int.MinValue || value > int.MaxValue)
                throw new ArgumentException (
                    "The value " + value + " is out of the range of " + spec.Type);
            return (int)value;
        }

        static uint ReadUInt32 (CodedInputStream stream, TypeSpec spec)
        {
            var value = stream.ReadUInt64 ();
            if (value > uint.MaxValue)
                throw new ArgumentException (
                    "The value " + value + " is out of the range of " + spec.Type);
            return (uint)value;
        }

        static object ReadEnum (CodedInputStream stream, TypeSpec spec)
        {
            var number = ReadSInt32 (stream, spec);
            object value;
            if (spec.EnumValues.TryGetValue (number, out value))
                return value;
            // A combination of the values of a flags enumeration
            if (spec.EnumMask.HasValue && (number & ~spec.EnumMask.Value) == 0)
                return Enum.ToObject (spec.Type, number);
            throw new ArgumentException (
                "The value " + number + " is not declared by " + spec.Type);
        }

        static bool ReadBool (CodedInputStream stream)
        {
            var value = stream.ReadUInt64 ();
            if (value > 1)
                throw new ArgumentException ("The value " + value + " is not a bool");
            return value == 1;
        }

        static object DecodeValue (CodedInputStream stream, TypeSpec spec)
        {
            // The spec names the type a value decodes as, with Nullable<T> already unwrapped;
            // the null itself is read by the caller, from the presence bool or a flag beside
            // the value
            var type = spec.Type;
            switch (spec.Kind) {
            case TypeKind.Enum:
                return ReadEnum (stream, spec);
            case TypeKind.Double:
                return stream.ReadDouble ();
            case TypeKind.Single:
                return stream.ReadFloat ();
            case TypeKind.Int32:
                return ReadSInt32 (stream, spec);
            case TypeKind.Int64:
                return stream.ReadSInt64 ();
            case TypeKind.UInt32:
                return ReadUInt32 (stream, spec);
            case TypeKind.UInt64:
                return stream.ReadUInt64 ();
            case TypeKind.Boolean:
                return ReadBool (stream);
            case TypeKind.String:
                return stream.ReadString ();
            case TypeKind.Bytes:
                return stream.ReadBytes ().ToByteArray ();
            case TypeKind.Class:
                return ObjectStore.Instance.GetInstance (ReadObjectId (stream, type));
            case TypeKind.Struct:
                return DecodeStruct (stream, type);
            case TypeKind.Tuple:
                return DecodeTuple (stream, spec);
            case TypeKind.List:
                return DecodeList (stream, spec);
            case TypeKind.Set:
                return DecodeSet (stream, spec);
            case TypeKind.Dictionary:
                return DecodeDictionary (stream, spec);
            case TypeKind.Call:
                return new Service.Call ((ProcedureCall)DecodeMessage (stream, typeof (ProcedureCall)));
            case TypeKind.Message:
                return DecodeMessage (stream, type);
            }
            throw new ArgumentException (type + " is not a serializable type");
        }

        // The tags of the bytes fields of a Tuple, List, Set, Dictionary or DictionaryEntry
        // message. The fields are read by hand, as a generated parser skips unknown fields.
        static readonly uint Field1Tag = WireFormat.MakeTag (1, WireFormat.WireType.LengthDelimited);
        static readonly uint Field2Tag = WireFormat.MakeTag (2, WireFormat.WireType.LengthDelimited);

        static ArgumentException UnknownField (uint tag, Type type)
        {
            return new ArgumentException (
                "The value of type " + type + " holds an unknown field with tag " + tag);
        }

        /// <summary>
        /// Read the items of a Tuple, List or Set message, or the entries of a Dictionary message.
        /// </summary>
        static System.Collections.Generic.List<ByteString> ReadItems (CodedInputStream stream, Type type)
        {
            var items = new System.Collections.Generic.List<ByteString> ();
            uint tag;
            while ((tag = stream.ReadTag ()) != 0) {
                if (tag != Field1Tag)
                    throw UnknownField (tag, type);
                items.Add (stream.ReadBytes ());
            }
            return items;
        }

        static object DecodeTuple (CodedInputStream stream, TypeSpec spec)
        {
            var items = ReadItems (stream, spec.Type);
            var valueTypes = spec.Types.Select (x => x.DeclaredType).ToArray ();
            if (items.Count != valueTypes.Length)
                throw new ArgumentException (
                    "A tuple of " + items.Count + " items is not a value of type " + spec.Type);
            var genericType = Type.GetType ("System.Tuple`" + valueTypes.Length);
            var values = new object[valueTypes.Length];
            for (int i = 0; i < valueTypes.Length; i++)
                values [i] = DecodeItem (items [i], spec.Types [i]);
            var tuple = genericType
                .MakeGenericType (valueTypes)
                .GetConstructor (valueTypes)
                .Invoke (values);
            return tuple;
        }

        static readonly uint ObjectIdTag = WireFormat.MakeTag (Schema.KRPC.Object.IdFieldNumber, WireFormat.WireType.Varint);
        static readonly uint ObjectServiceIdTag = WireFormat.MakeTag (Schema.KRPC.Object.ServiceIdFieldNumber, WireFormat.WireType.Varint);
        static readonly uint ObjectClassIdTag = WireFormat.MakeTag (Schema.KRPC.Object.ClassIdFieldNumber, WireFormat.WireType.Varint);

        /// <summary>
        /// Read the id from an Object message. The service and class ids a client sends are
        /// skipped, as the class of a stored object is the class of its type.
        /// </summary>
        static ulong ReadObjectId (CodedInputStream stream, Type type)
        {
            ulong id = 0;
            uint tag;
            while ((tag = stream.ReadTag ()) != 0) {
                if (tag == ObjectIdTag)
                    id = stream.ReadUInt64 ();
                else if (tag == ObjectServiceIdTag || tag == ObjectClassIdTag)
                    stream.ReadUInt32 ();
                else
                    throw UnknownField (tag, type);
            }
            return id;
        }

        /// <summary>
        /// Read a structure value from the values of its fields, in the order the structure
        /// declares them. Fields may only ever be appended to a structure, so items beyond the
        /// ones the structure declares come from a newer definition and are ignored. A null is
        /// only accepted for a field declared nullable.
        /// </summary>
        static object DecodeStruct (CodedInputStream stream, Type type)
        {
            var items = ReadItems (stream, type);
            System.Collections.Generic.IList<PropertyInfo> fields;
            System.Collections.Generic.IList<TypeSpec> specs;
            TypeUtils.GetStructFieldsAndSpecs (type, out fields, out specs);
            if (items.Count < fields.Count)
                throw new ArgumentException (
                    "Value for " + type.Name + " has " + items.Count +
                    " fields; expected at least " + fields.Count);
            var value = Activator.CreateInstance (type);
            for (int i = 0; i < fields.Count; i++) {
                var field = fields [i];
                var spec = specs [i];
                var item = DecodeItem (items [i], spec);
                field.GetSetMethod ().Invoke (value, new [] { item });
            }
            return value;
        }

        static object DecodeList (CodedInputStream stream, TypeSpec spec)
        {
            var items = ReadItems (stream, spec.Type);
            var itemSpec = spec.Types [0];
            var list = (IList)Activator.CreateInstance (
                typeof(System.Collections.Generic.List<>).MakeGenericType (itemSpec.DeclaredType));
            foreach (var item in items)
                list.Add (DecodeItem (item, itemSpec));
            return list;
        }

        static object DecodeSet (CodedInputStream stream, TypeSpec spec)
        {
            var items = ReadItems (stream, spec.Type);
            var itemSpec = spec.Types [0];
            var set = Activator.CreateInstance (
                typeof(System.Collections.Generic.HashSet<>).MakeGenericType (itemSpec.DeclaredType));
            MethodInfo methodInfo = spec.Type.GetMethod ("Add");
            foreach (var item in items) {
                var decodedItem = Decode (item, itemSpec);
                methodInfo.Invoke (set, new [] { decodedItem });
            }
            return set;
        }

        static object DecodeDictionary (CodedInputStream stream, TypeSpec spec)
        {
            var entries = ReadItems (stream, spec.Type);
            var keySpec = spec.Types [0];
            var valueSpec = spec.Types [1];
            var dictionary = (IDictionary)Activator.CreateInstance (
                typeof(System.Collections.Generic.Dictionary<,>).MakeGenericType (keySpec.DeclaredType, valueSpec.DeclaredType));
            foreach (var entry in entries) {
                var entryStream = entry.CreateCodedInput ();
                var encodedKey = ByteString.Empty;
                var encodedValue = ByteString.Empty;
                uint tag;
                while ((tag = entryStream.ReadTag ()) != 0) {
                    if (tag == Field1Tag)
                        encodedKey = entryStream.ReadBytes ();
                    else if (tag == Field2Tag)
                        encodedValue = entryStream.ReadBytes ();
                    else
                        throw UnknownField (tag, spec.Type);
                }
                var key = Decode (encodedKey, keySpec);
                dictionary [key] = DecodeItem (encodedValue, valueSpec);
            }
            return dictionary;
        }

        static object DecodeMessage (CodedInputStream stream, Type type)
        {
            if (type == typeof(ProcedureCall)) {
                var message = new Schema.KRPC.ProcedureCall ();
                message.MergeFrom (stream);
                return message.ToMessage ();
            }
            throw new ArgumentException ("Cannot decode protocol buffer messages of type " + type);
        }
    }
}
