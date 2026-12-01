package krpc.client;

import java.util.Map;

/**
 * The classes of the services in a set of generated code. The decoder finds each with {@link
 * java.util.ServiceLoader}, to give an object the class the server names it with. A class is
 * listed by its binary name, and loaded when an object of it is decoded.
 */
public interface ClassIndex {
  /**
   * Adds the binary name of the class of each service id and class id, keyed as {@link #key}
   * gives.
   *
   * @param classes The class names, by key.
   */
  void addClasses(Map<Long, String> classes);

  /**
   * The key of a class: its service id in the high 32 bits, and its class id in the low.
   *
   * @param serviceId The id of the service that defines the class, as an unsigned value.
   * @param classId The id of the class within its service, as an unsigned value.
   * @return The key.
   */
  static long key(long serviceId, long classId) {
    return (serviceId << 32) | classId;
  }
}
