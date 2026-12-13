"""The Rust client's crate on crates.io."""

import json
import urllib.error
import urllib.request

import lib

PACKAGE = "krpc-rust"
# The sparse index has a file per crate, with a line of json per version
INDEX = f"https://index.crates.io/{PACKAGE[:2]}/{PACKAGE[2:4]}/{PACKAGE}"


def published():
    """Whether this version of the crate is already on crates.io."""
    index = lib.fetch(INDEX) or ""
    return any(json.loads(line)["vers"] == lib.VERSION for line in index.splitlines())


def token_works(token):
    """Whether crates.io accepts an API token.

    No request checks a token alone. This one is for the website only, so
    crates.io refuses every token, with a reason that tells a good one from a
    bad one.
    """
    request = urllib.request.Request(
        "https://crates.io/api/v1/me",
        headers={"User-Agent": lib.USER_AGENT, "Authorization": token},
    )
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            reply = f"status {response.status}"
    except urllib.error.HTTPError as exception:
        reply = exception.read().decode()
        if "can only be performed on the crates.io website" in reply:
            return True
        if "authentication failed" in reply:
            return False
    except OSError as exception:
        raise lib.ReleaseError(f"could not reach crates.io: {exception}") from exception
    raise lib.ReleaseError(f"could not check the crates.io token, from: {reply}")
