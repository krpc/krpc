package krpc.client;

/** Thrown when failing to connect to the server, or when the connection fails or ends. */
public class ConnectionException extends RemoteException {
  private static final long serialVersionUID = 16427533217488326L;

  private final ConnectionStatus status;
  private final DisconnectReason reason;

  /** Creates a new ConnectionException with the given message. */
  public ConnectionException(String message) {
    this(message, null, null);
  }

  /** Creates a new ConnectionException with the given message and cause. */
  public ConnectionException(String message, Exception innerException) {
    super(message, innerException);
    this.status = null;
    this.reason = null;
  }

  /** Creates a new ConnectionException for a refused or ended connection. */
  ConnectionException(String message, ConnectionStatus status, DisconnectReason reason) {
    super(message);
    this.status = status;
    this.reason = reason;
  }

  /** Creates a new ConnectionException with every field given. */
  private ConnectionException(
      String message,
      Throwable cause,
      ConnectionStatus status,
      DisconnectReason reason) {
    super(message, cause);
    this.status = status;
    this.reason = reason;
  }

  /**
   * A copy of this exception, thrown in its place by each call after the connection fails or
   * closes. Each throw then has its own stack trace, and try-with-resources can suppress one in
   * another.
   */
  ConnectionException copy() {
    return new ConnectionException(getMessage(), getCause(), status, reason);
  }

  /**
   * The status of the server's response when it refused the connection, such as DENIED, or
   * null.
   */
  public ConnectionStatus getStatus() {
    return status;
  }

  /**
   * The reason the server gave when it ended the connection, such as SERVER_STOPPED, or null.
   */
  public DisconnectReason getReason() {
    return reason;
  }
}
