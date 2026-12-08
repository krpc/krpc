package krpc

import (
	"os"
	"os/user"
	"path/filepath"
	"runtime"
	"strings"
)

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
