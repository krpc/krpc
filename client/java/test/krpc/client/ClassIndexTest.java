package krpc.client;

import static org.junit.Assert.assertTrue;

import java.net.URL;
import java.net.URLClassLoader;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;
import krpc.client.services.TestService;
import org.junit.Test;

/** The class tables the decoder loads with java.util.ServiceLoader. */
public class ClassIndexTest {
  @Test
  public void testIndexThatFailsToLoadIsSkipped() throws Exception {
    // A jar's index that names a class the program does not have, beside the test's own index
    Path root = Files.createTempDirectory("class-index");
    Path services = Files.createDirectories(root.resolve("META-INF/services"));
    Files.write(
        services.resolve(ClassIndex.class.getName()),
        "krpc.client.services.Missing$Classes\n".getBytes(StandardCharsets.UTF_8));
    try (URLClassLoader loader =
        new URLClassLoader(new URL[] {root.toUri().toURL()}, getClass().getClassLoader())) {
      Map<Long, String> classes = Decoder.Classes.load(loader);
      assertTrue(classes.containsValue(TestService.Circle.class.getName()));
    }
  }
}
