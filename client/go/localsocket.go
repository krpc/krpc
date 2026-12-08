package krpc

import (
	"os"
	"os/user"
	"path/filepath"
	"runtime"
	"strings"
)

// The size of the path of a socket address, with its terminating NUL
var socketPathSize = func() int {
	switch runtime.GOOS {
	case "darwin", "ios", "freebsd", "netbsd", "openbsd", "dragonfly":
		return 104
	}
	return 108
}()

// Fails for a path too long for a socket address. The operating system copies the path into
// a fixed size address, with a terminating NUL, apart from a Linux abstract socket, whose
// name starts with @ or NUL.
func checkSocketPath(path string) error {
	limit := socketPathSize - 1
	if runtime.GOOS == "linux" && (strings.HasPrefix(path, "@") || strings.HasPrefix(path, "\x00")) {
		limit = socketPathSize
	}
	if len(path) > limit {
		return usageError("the socket path is %d bytes, where the limit is %d", len(path), limit)
	}
	return nil
}

// DefaultSocketPath is the path ConnectLocal connects to when Options.Path is empty. It is
// krpc.sock in XDG_RUNTIME_DIR, or in LOCALAPPDATA on Windows, and otherwise
// krpc-<user>.sock in /tmp, or in the temporary directory on Windows.
func DefaultSocketPath() (string, error) {
	variable := "XDG_RUNTIME_DIR"
	if runtime.GOOS == "windows" {
		variable = "LOCALAPPDATA"
	}
	if dir := os.Getenv(variable); dir != "" {
		return filepath.Join(dir, "krpc.sock"), nil
	}
	// The account database, as USER is unset in a process started without a login shell
	account, err := user.Current()
	if err != nil {
		return "", &ConnectionError{Message: "no user name for the default socket path", Err: err}
	}
	temporary, name := "/tmp", account.Username
	if runtime.GOOS == "windows" {
		// The user name without its DOMAIN\ prefix, as the server names it
		temporary = os.TempDir()
		name = name[strings.LastIndex(name, `\`)+1:]
	}
	return filepath.Join(temporary, "krpc-"+name+".sock"), nil
}
