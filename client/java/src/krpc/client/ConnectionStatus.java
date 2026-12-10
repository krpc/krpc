package krpc.client;

/** The status of the server's response to a connection request. */
public enum ConnectionStatus {
  /** The server accepted the connection. */
  OK(0),
  /** The server failed to parse the connection request. */
  MALFORMED_MESSAGE(1),
  /** The connection request did not arrive in time. */
  TIMEOUT(2),
  /** The server does not support the client's protocol version. */
  WRONG_PROTOCOL_VERSION(4),
  /** The server denied the connection. */
  DENIED(5);

  // The number of the member on the wire
  private final int number;

  ConnectionStatus(int number) {
    this.number = number;
  }

  /** The member with the given wire number, or null for an unknown number. */
  static ConnectionStatus forNumber(int number) {
    for (ConnectionStatus status : values()) {
      if (status.number == number) {
        return status;
      }
    }
    return null;
  }
}
