""" The packages of a Cargo.lock, as cargo downloads them """

_URL = "https://static.crates.io/crates/{name}/{name}-{version}.crate"

def _field(package, name):
    prefix = name + ' = "'
    for line in package.splitlines():
        if line.startswith(prefix):
            return line[len(prefix):-1]
    return None

def _cargo_packages_impl(rctx):
    downloads = []
    for package in rctx.read(rctx.attr.lockfile).split("[[package]]")[1:]:
        # Only a package from a registry has a checksum
        checksum = _field(package, "checksum")
        if checksum:
            url = _URL.format(name = _field(package, "name"), version = _field(package, "version"))
            downloads.append(rctx.download(url, url.split("/")[-1], sha256 = checksum, block = False))
    for download in downloads:
        download.wait()
    rctx.file("BUILD.bazel", """
filegroup(
    name = "packages",
    srcs = glob(["*.crate"]),
    visibility = ["//visibility:public"],
)
""")
    return rctx.repo_metadata(reproducible = True)

cargo_packages = repository_rule(
    implementation = _cargo_packages_impl,
    doc = """The .crate file of each registry package in a Cargo.lock, those of every platform
    included. cargo needs them all to resolve a crate's dependencies offline.""",
    attrs = {"lockfile": attr.label(mandatory = True, allow_single_file = True)},
)
