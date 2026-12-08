" the modules and cargo features of the services of the Rust client "

load("@bazel_skylib//rules:write_file.bzl", "write_file")
load("@rules_rust//rust:defs.bzl", "rust_library")
load("//tools/krpctools:clientgen.bzl", "snake_case")
load("//tools/krpctools:services.bzl", "SERVICES")

# The services the client ships. The core's are always built. Each of the game's is behind a
# cargo feature, named as its module in kebab case.
_SHIPPED = [s for s in SERVICES if not s.test]

def _feature(name):
    return snake_case(name).replace("_", "-")

_GAME = [s for s in _SHIPPED if s.game != None]

# The cargo features of the game's services
RUST_FEATURES = [_feature(s.name) for s in _GAME]

# The lines of the [features] table of the crate's Cargo.toml for the game's services. A
# feature turns on the features of the services it uses, and each is on by default.
RUST_FEATURES_TABLE = "\n".join(
    ["default = %s" % json.encode(RUST_FEATURES)] +
    ["%s = %s" % (_feature(s.name), json.encode([_feature(x) for x in s.deps if _feature(x) in RUST_FEATURES])) for s in _GAME],
)

def rust_services(name, out):
    """Writes the module of the client that declares the module of each service it ships.

    Args:
        name: the name of the target.
        out: the output path of the module.
    """
    lines = [
        "// Generated from the services clientgen generates. Do not edit.",
        "",
    ]
    for s in _SHIPPED:
        if s.game != None:
            lines.append('#[cfg(feature = "%s")]' % _feature(s.name))
        lines.append("pub mod %s;" % snake_case(s.name))
    write_file(
        name = name,
        out = out,
        content = lines + [""],
        newline = "unix",
    )

def rust_stubs_crate(name, dir, modules, doc, **kwargs):
    """Declares a crate of the stubs of services, with a module per service.

    Args:
        name: the name of the crate's rust_library.
        dir: the directory of the modules' sources, where the crate root goes.
        modules: the source of each service's module, by the service's name.
        doc: the crate's doc comment.
        **kwargs: passed to the rust_library.
    """
    write_file(
        name = name + "-lib",
        testonly = kwargs.get("testonly", False),
        out = dir + "/lib.rs",
        content = ["//! " + doc] +
                  ["pub mod %s;" % snake_case(x) for x in sorted(modules, key = snake_case)],
        newline = "unix",
    )
    rust_library(
        name = name,
        srcs = modules.values() + [":%s-lib" % name],
        crate_root = ":%s-lib" % name,
        **kwargs
    )
