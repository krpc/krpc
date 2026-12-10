package krpc.client;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertNull;

import krpc.schema.KRPC;
import org.junit.Test;

/** The client's status and reason enums have the members of the protocol's. */
public class ConnectionErrorsTest {
  @Test
  public void testConnectionStatus() {
    for (KRPC.ConnectionResponse.Status status : KRPC.ConnectionResponse.Status.values()) {
      if (status != KRPC.ConnectionResponse.Status.UNRECOGNIZED) {
        assertEquals(status.name(), ConnectionStatus.forNumber(status.getNumber()).name());
      }
    }
    assertEquals(
        KRPC.ConnectionResponse.Status.values().length - 1, ConnectionStatus.values().length);
    assertNull(ConnectionStatus.forNumber(-1));
  }

  @Test
  public void testDisconnectReason() {
    for (KRPC.Disconnect.Reason reason : KRPC.Disconnect.Reason.values()) {
      if (reason != KRPC.Disconnect.Reason.UNRECOGNIZED) {
        assertEquals(reason.name(), DisconnectReason.forNumber(reason.getNumber()).name());
      }
    }
    assertEquals(KRPC.Disconnect.Reason.values().length - 1, DisconnectReason.values().length);
    assertNull(DisconnectReason.forNumber(-1));
  }
}
