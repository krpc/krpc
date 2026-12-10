package krpc.client;

import com.google.protobuf.ByteString;
import com.google.protobuf.CodedInputStream;
import com.google.protobuf.Message;
import java.io.IOException;
import java.lang.reflect.Constructor;
import java.lang.reflect.InvocationTargetException;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Iterator;
import java.util.List;
import java.util.Map;
import java.util.ServiceConfigurationError;
import java.util.ServiceLoader;
import java.util.Set;
import krpc.schema.KRPC;
import org.javatuples.Decade;
import org.javatuples.Ennead;
import org.javatuples.Octet;
import org.javatuples.Pair;
import org.javatuples.Quartet;
import org.javatuples.Quintet;
import org.javatuples.Septet;
import org.javatuples.Sextet;
import org.javatuples.Triplet;
import org.javatuples.Tuple;
import org.javatuples.Unit;

/**
 * Decodes values from kRPC procedure results.
 * For generated service code only, outside the client's compatibility guarantee.
 */
public class Decoder {

  // The classes the generated code nests: Bound in a class with static methods, and Classes in a
  // service. A type of one of these names takes a trailing underscore in the generated code
  private static final Set<String> GENERATED_TYPE_NAMES = Set.of("Bound", "Classes");

  /** The name of the generated class of a class, enumeration or structure the server names. */
  static String generatedClassName(KRPC.Type type) {
    String name = type.getName();
    if (GENERATED_TYPE_NAMES.contains(name)) {
      name += "_";
    }
    return "krpc.client.services." + type.getService() + "$" + name;
  }

  /**
   * Decode one of the values a collection or a structure holds, which encodeItem wrote.
   */
  static Object decodeItem(ByteString data, KRPC.Type type, Connection connection) {
    if (!type.getNullable()) {
      return decode(data, type, connection);
    }
    if (data.isEmpty()) {
      throw new EncodingException("A nullable value carries no presence bool");
    }
    // The presence bool is one byte, as a bool value always is, and is read from the data
    // directly
    if (data.byteAt(0) == 0) {
      if (data.size() > 1) {
        throw new EncodingException("A null value carries data");
      }
      return null;
    }
    if (data.byteAt(0) != 1) {
      throw new EncodingException("A presence bool is neither 0 nor 1");
    }
    return decode(data.substring(1), type, connection);
  }

  /** Decode an object. */
  public static Object decode(ByteString data, KRPC.Type type, Connection connection) {
    try {
      switch (type.getCode()) {
        case DOUBLE:
          return decodeDouble(data);
        case FLOAT:
          return decodeFloat(data);
        case SINT32:
          return decodeSint32(data);
        case SINT64:
          return decodeSint64(data);
        case UINT32:
          return decodeUint32(data);
        case UINT64:
          return decodeUint64(data);
        case BOOL:
          return decodeBoolean(data);
        case STRING:
          return decodeString(data);
        case BYTES:
          return decodeBytes(data);
        case CLASS:
          return decodeObject(data, type, connection);
        case ENUMERATION:
          return decodeEnum(data, type);
        case STRUCT:
          return decodeStruct(data, type, connection);
        case TUPLE:
          return decodeTuple(data, type.getTypesList(), connection);
        case LIST:
          return decodeList(data, type.getTypes(0), connection);
        case SET:
          return decodeSet(data, type.getTypes(0), connection);
        case DICTIONARY:
          return decodeDictionary(data, type.getTypes(0), type.getTypes(1), connection);
        case PROCEDURE_CALL:
          return decodeMessage(KRPC.ProcedureCall.newBuilder(), data);
        case SERVICES:
          return decodeMessage(KRPC.Services.newBuilder(), data);
        case STREAM:
          return decodeUint64(data);
        case EVENT:
          return new Event(connection, decodeUint64(data));
        default:
          throw new EncodingException("Failed to decode value");
      }
    } catch (IOException exn) {
      throw new EncodingException("Failed to decode value: " + exn.getMessage(), exn);
    }
  }

  /**
   * Fields are only ever appended to a structure, so a value from a newer server may carry
   * more items than this client knows about, and those are ignored.
   */
  @SuppressWarnings("unchecked")
  static <T> T decodeStruct(ByteString data, KRPC.Type type, Connection connection)
      throws IOException {
    StructInfo info = StructInfo.of(type);
    KRPC.Tuple structMessage = KRPC.Tuple.newBuilder().mergeFrom(data).build();
    if (structMessage.getItemsCount() < info.fieldTypes.size()) {
      throw new EncodingException("Failed to decode struct");
    }
    Object[] values = new Object[info.fieldTypes.size()];
    for (int i = 0; i < values.length; i++) {
      values[i] = decodeItem(structMessage.getItems(i), info.fieldTypes.get(i), connection);
    }
    try {
      return (T) info.fromFieldValues.invoke(null, (Object) values);
    } catch (IllegalAccessException exn) {
      throw new EncodingException("Failed to decode struct: " + exn.getMessage(), exn);
    } catch (InvocationTargetException exn) {
      Throwable cause = exn.getTargetException();
      throw new EncodingException("Failed to decode struct: " + cause.getMessage(), cause);
    }
  }

  static double decodeDouble(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readDouble();
  }

  static float decodeFloat(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readFloat();
  }

  static int decodeSint32(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readSInt32();
  }

  static long decodeSint64(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readSInt64();
  }

  static int decodeUint32(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readUInt32();
  }

  static long decodeUint64(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readUInt64();
  }

  static boolean decodeBoolean(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readBool();
  }

  static String decodeString(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readStringRequireUtf8();
  }

  static byte[] decodeBytes(ByteString data) throws IOException {
    CodedInputStream stream = CodedInputStream.newInstance(data.toByteArray());
    return stream.readByteArray();
  }

  // The class names of the generated code the program holds, found on first use
  static final class Classes {
    // Through the class loader that loaded the client, as Class.forName finds the declared
    // class
    static final Map<Long, String> BY_KEY = load(Decoder.class.getClassLoader());

    // An index that fails to load is skipped, so its objects keep their declared class
    static Map<Long, String> load(ClassLoader loader) {
      Map<Long, String> result = new HashMap<Long, String>();
      Iterator<ClassIndex> indexes = ServiceLoader.load(ClassIndex.class, loader).iterator();
      // Bounds the errors in case the iterator never moves past a broken entry
      int errors = 0;
      while (errors < 100) {
        try {
          if (!indexes.hasNext()) {
            break;
          }
          indexes.next().addClasses(result);
        } catch (ServiceConfigurationError | LinkageError exn) {
          errors++;
        }
      }
      return result;
    }
  }

  /** The class with the given ids, or null if no generated code the program holds has it. */
  private static Class<?> ownClass(int serviceId, int classId) {
    String name =
        Classes.BY_KEY.get(
            ClassIndex.key(Integer.toUnsignedLong(serviceId), Integer.toUnsignedLong(classId)));
    if (name == null) {
      return null;
    }
    // A class that fails to load is skipped, as its index would be
    try {
      return Class.forName(name);
    } catch (ClassNotFoundException | LinkageError exn) {
      return null;
    }
  }

  @SuppressWarnings("unchecked")
  static <T> T decodeObject(ByteString data, KRPC.Type type, Connection connection)
      throws IOException {
    try {
      KRPC.Object message = KRPC.Object.parseFrom(data);
      Class<?> classType = Class.forName(generatedClassName(type));
      if (message.getServiceId() != 0) {
        Class<?> own = ownClass(message.getServiceId(), message.getClassId());
        if (own != null) {
          // An object of a class unrelated to the declared one is an error
          if (!classType.isAssignableFrom(own)) {
            throw new EncodingException(
                "An object of " + own.getName() + " is not an object of " + classType.getName());
          }
          classType = own;
        }
      }
      long id = message.getId();
      Constructor<?> ctor = classType.getConstructor(Connection.class, long.class);
      return (T) ctor.newInstance(connection, id);
    } catch (ClassNotFoundException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (NoSuchMethodException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (InstantiationException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (IllegalAccessException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (InvocationTargetException exn) {
      Throwable cause = exn.getTargetException();
      throw new EncodingException("Failed to decode object: " + cause.getMessage(), cause);
    }
  }

  @SuppressWarnings("unchecked")
  static <T> T decodeEnum(ByteString data, KRPC.Type type) {
    try {
      int value = decodeSint32(data);
      Class<?> enumType = Class.forName(generatedClassName(type));
      // fromValue gives null for a number the enumeration does not declare
      Object result = enumType.getMethod("fromValue", int.class).invoke(null, value);
      if (result == null) {
        throw new EncodingException(value + " is not a value of " + type.getName());
      }
      return (T) result;
    } catch (IOException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (ClassNotFoundException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (NoSuchMethodException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (IllegalAccessException exn) {
      throw new EncodingException("Failed to decode object: " + exn.getMessage(), exn);
    } catch (InvocationTargetException exn) {
      Throwable cause = exn.getTargetException();
      throw new EncodingException("Failed to decode object: " + cause.getMessage(), cause);
    }
  }

  @SuppressWarnings({ "unchecked", "rawtypes" })
  static Tuple decodeTuple(ByteString data, List<KRPC.Type> valueTypes, Connection connection)
      throws IOException {
    KRPC.Tuple tupleMessage = KRPC.Tuple.newBuilder().mergeFrom(data).build();
    // Items past the type's are ignored, as for a structure
    int numElements = valueTypes.size();
    if (tupleMessage.getItemsCount() < numElements) {
      throw new EncodingException("Tuple has " + tupleMessage.getItemsCount()
          + " items; expected at least " + numElements);
    }
    Object[] es = new Object[numElements];
    for (int i = 0; i < numElements; i++) {
      es[i] = decodeItem(tupleMessage.getItems(i), valueTypes.get(i), connection);
    }
    switch (numElements) {
      case 1:
        return new Unit(es[0]);
      case 2:
        return new Pair(es[0], es[1]);
      case 3:
        return new Triplet(es[0], es[1], es[2]);
      case 4:
        return new Quartet(es[0], es[1], es[2], es[3]);
      case 5:
        return new Quintet(es[0], es[1], es[2], es[3], es[4]);
      case 6:
        return new Sextet(es[0], es[1], es[2], es[3], es[4], es[5]);
      case 7:
        return new Septet(es[0], es[1], es[2], es[3], es[4], es[5], es[6]);
      case 8:
        return new Octet(es[0], es[1], es[2], es[3], es[4], es[5], es[6], es[7]);
      case 9:
        return new Ennead(es[0], es[1], es[2], es[3], es[4], es[5], es[6], es[7], es[8]);
      case 10:
        return new Decade(es[0], es[1], es[2], es[3], es[4], es[5], es[6], es[7], es[8], es[9]);
      default:
        throw new EncodingException("Failed to decode tuple");
    }
  }

  @SuppressWarnings("unchecked")
  static <T> List<T> decodeList(ByteString data, KRPC.Type valueType, Connection connection)
      throws IOException {
    KRPC.List listMessage = KRPC.List.newBuilder().mergeFrom(data).build();
    List<T> list = new ArrayList<T>(listMessage.getItemsCount());
    for (ByteString item : listMessage.getItemsList()) {
      list.add((T) decodeItem(item, valueType, connection));
    }
    return list;
  }

  @SuppressWarnings("unchecked")
  static <T> Set<T> decodeSet(ByteString data, KRPC.Type valueType, Connection connection)
      throws IOException {
    KRPC.Set setMessage = KRPC.Set.newBuilder().mergeFrom(data).build();
    Set<T> set = new HashSet<T>(setMessage.getItemsCount());
    for (ByteString item : setMessage.getItemsList()) {
      set.add((T) decodeItem(item, valueType, connection));
    }
    return set;
  }

  @SuppressWarnings("unchecked")
  static <K, V> Map<K, V> decodeDictionary(ByteString data, KRPC.Type keyType, KRPC.Type valueType,
                                           Connection connection) throws IOException {
    KRPC.Dictionary dictionaryMessage = KRPC.Dictionary.newBuilder().mergeFrom(data).build();
    Map<K, V> dictionary = new HashMap<K, V>(dictionaryMessage.getEntriesCount());
    for (KRPC.DictionaryEntry entry : dictionaryMessage.getEntriesList()) {
      K key = (K) decodeItem(entry.getKey(), keyType, connection);
      V value = (V) decodeItem(entry.getValue(), valueType, connection);
      dictionary.put(key, value);
    }
    return dictionary;
  }

  static Message decodeMessage(Message.Builder builder, ByteString data) throws IOException {
    builder.mergeFrom(data);
    return builder.build();
  }
}
