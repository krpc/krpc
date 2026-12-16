package krpc.client;

import java.io.IOException;
import java.net.InetAddress;
import java.net.InetSocketAddress;
import java.nio.channels.SocketChannel;
import java.time.Duration;

/** A transport to a server over TCP/IP. */
@SuppressWarnings("checkstyle:abbreviationaswordinname")
final class TCPIPTransport extends Transport {
  /** Connect. A null timeout waits for as long as the operating system does. */
  TCPIPTransport(InetAddress address, int port, Duration timeout) throws IOException {
    super(open(address, port, timeout));
  }

  private static SocketChannel open(InetAddress address, int port, Duration timeout)
      throws IOException {
    if (timeout == null) {
      return SocketChannel.open(new InetSocketAddress(address, port));
    }
    // A network that drops a connection attempt instead of refusing it leaves the client
    // waiting, so bound the wait where one was asked for.
    SocketChannel channel = SocketChannel.open();
    try {
      channel.socket().connect(new InetSocketAddress(address, port), milliseconds(timeout));
    } catch (IOException exn) {
      channel.close();
      throw exn;
    }
    return channel;
  }

  /** A positive timeout in whole milliseconds, as a socket takes it, where zero is no limit. */
  private static int milliseconds(Duration timeout) {
    if (timeout.compareTo(Duration.ofMillis(Integer.MAX_VALUE)) >= 0) {
      return Integer.MAX_VALUE;
    }
    // Rounded up, so a timeout under a millisecond is not zero
    return (int) timeout.plusNanos(999999).toMillis();
  }
}
