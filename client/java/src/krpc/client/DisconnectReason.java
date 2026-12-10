package krpc.client;

/** The reason the server gave when it ended a connection. */
public enum DisconnectReason {
  /** The other end closed the connection. */
  CLOSED(0),
  /** The server stopped. */
  SERVER_STOPPED(1),
  /** The connection was removed from the server. */
  REMOVED(2),
  /** A message failed to parse. */
  MALFORMED_MESSAGE(3),
  /** A message broke the protocol. */
  PROTOCOL_ERROR(4),
  /** A message did not arrive in time. */
  TIMEOUT(5);

  // The number of the member on the wire
  private final int number;

  DisconnectReason(int number) {
    this.number = number;
  }

  /** The member with the given wire number, or null for an unknown number. */
  static DisconnectReason forNumber(int number) {
    for (DisconnectReason reason : values()) {
      if (reason.number == number) {
        return reason;
      }
    }
    return null;
  }
}
