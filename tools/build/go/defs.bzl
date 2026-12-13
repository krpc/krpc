" Go tools "

load("@bazel_skylib//rules:build_test.bzl", "build_test")
load("@rules_go//go:def.bzl", "GoArchive", "GoPath", "go_path")

def _gofmt_impl(ctx):
    stamp = ctx.actions.declare_file(ctx.label.name + ".stamp")
    args = ctx.actions.args()
    args.add(stamp.path)
    args.add(ctx.executable._gofmt.path)
    args.add("-check")
    if ctx.attr.max_width:
        args.add("-max-width=%d" % ctx.attr.max_width)
    args.add_all(ctx.files.srcs)
    ctx.actions.run(
        executable = ctx.executable._runner,
        arguments = [args],
        inputs = ctx.files.srcs,
        tools = [ctx.attr._gofmt[DefaultInfo].files_to_run],
        outputs = [stamp],
        mnemonic = "GoFmt",
        progress_message = "Checking gofmt on %s" % ctx.label,
    )
    return [DefaultInfo(files = depset([stamp]))]

_gofmt = rule(
    implementation = _gofmt_impl,
    attrs = {
        "srcs": attr.label_list(allow_files = [".go"]),
        "max_width": attr.int(doc = "The widest a line can be, with a tab 4 columns wide, or 0 for no limit."),
        "_runner": attr.label(
            default = Label("//tools/build:run_and_stamp"),
            executable = True,
            cfg = "exec",
        ),
        "_gofmt": attr.label(
            default = Label("//tools/build/go:gofmt"),
            executable = True,
            cfg = "exec",
        ),
    },
)

def go_fmt_test(name, srcs, max_width = 0, **kwargs):
    """A test that gofmt leaves the given sources unchanged.

    Args:
        name: the target name.
        srcs: the Go sources.
        max_width: the widest a line can be, with a tab 4 columns wide, or 0 for no limit.
        **kwargs: passed to the test.
    """
    check = name + ".check"
    _gofmt(
        name = check,
        srcs = srcs,
        max_width = max_width,
        tags = ["manual"],
        testonly = True,
    )
    build_test(
        name = name,
        targets = [":" + check],
        **kwargs
    )

def _deprecation_signals_impl(ctx):
    sdk = ctx.toolchains["@rules_go//go:toolchain"].sdk
    packages = depset(transitive = [dep[GoArchive].transitive for dep in ctx.attr.deps]).to_list()
    args = ctx.actions.args()
    args.add(ctx.outputs.out)
    args.add(ctx.file.src)
    args.add("go")
    args.add(ctx.executable._deprecations)
    args.add("-goroot", sdk.root_file.dirname)
    srcs = []
    for package in packages:
        files = [x for x in package.srcs if x.extension == "go"]
        srcs += files
        args.add("-pkg", "%s=%s" % (package.importpath, ",".join([x.path for x in files])))
    args.add(ctx.file.src)
    ctx.actions.run(
        executable = ctx.executable._tool,
        tools = [ctx.executable._deprecations],
        arguments = [args],
        inputs = depset([ctx.file.src] + srcs, transitive = [sdk.srcs]),
        outputs = [ctx.outputs.out],
        # The standard library is read from the SDK's sources, without the go command
        env = {"GO111MODULE": "off"},
        mnemonic = "GoDeprecationSignals",
        progress_message = "Recording the deprecation reports of %{label}",
    )
    return [DefaultInfo(files = depset([ctx.outputs.out]))]

go_deprecation_signals = rule(
    implementation = _deprecation_signals_impl,
    doc = "Runs staticcheck's deprecation check on a source that uses the members of a " +
          "service, and writes a Go source of package main holding its reports for each " +
          "use, as described in //tools/build:deprecation_signals.py.",
    attrs = {
        "src": attr.label(allow_single_file = [".go"], mandatory = True),
        "deps": attr.label_list(providers = [GoArchive]),
        "out": attr.output(mandatory = True),
        "_deprecations": attr.label(
            default = Label("//tools/build/go:deprecations"),
            executable = True,
            cfg = "exec",
        ),
        "_tool": attr.label(
            default = Label("//tools/build:deprecation_signals"),
            executable = True,
            cfg = "exec",
        ),
    },
    toolchains = ["@rules_go//go:toolchain"],
)

def _go_module_check_impl(ctx):
    sdk = ctx.toolchains["@rules_go//go:toolchain"].sdk
    root = ctx.label.package + "/"
    module = {}
    for src in ctx.files.srcs:
        if not src.short_path.startswith(root):
            fail("%s is outside the package of the module" % src.short_path)
        module[src.short_path[len(root):]] = src.path
    gopath = ctx.attr.gopath[GoPath]
    prefix = ctx.attr.importpath + "/"
    config = ctx.actions.declare_file(ctx.label.name + ".json")
    ctx.actions.write(config, json.encode({
        "go": sdk.go.path,
        "module": module,
        "packages": [
            x.importpath
            for x in gopath.packages
            if (x.importpath + "/").startswith(prefix)
        ],
        "gopath": gopath.gopath_file.path,
    }))
    stamp = ctx.actions.declare_file(ctx.label.name + ".stamp")
    ctx.actions.run(
        executable = ctx.executable._runner,
        arguments = [stamp.path, ctx.executable._check.path, config.path],
        inputs = depset(
            [config, sdk.go, gopath.gopath_file] + ctx.files.srcs,
            transitive = [sdk.srcs, sdk.tools, sdk.headers, sdk.libs],
        ),
        tools = [ctx.attr._check[DefaultInfo].files_to_run],
        outputs = [stamp],
        mnemonic = "GoModuleCheck",
        progress_message = "Building the Go module %s" % ctx.attr.importpath,
    )
    return [DefaultInfo(files = depset([stamp]))]

_go_module_check = rule(
    implementation = _go_module_check_impl,
    attrs = {
        "srcs": attr.label_list(allow_files = True),
        "importpath": attr.string(mandatory = True),
        "gopath": attr.label(providers = [GoPath], mandatory = True),
        "_runner": attr.label(
            default = Label("//tools/build:run_and_stamp"),
            executable = True,
            cfg = "exec",
        ),
        "_check": attr.label(
            default = Label("//tools/build:check_go_module"),
            executable = True,
            cfg = "exec",
        ),
    },
    toolchains = ["@rules_go//go:toolchain"],
)

def go_module_test(name, srcs, importpath, packages, **kwargs):
    """A test that the files of a Go module build with the go command, with no other file.

    Args:
        name: the target name.
        srcs: the files of the module, at their paths in this package.
        importpath: the path of the module.
        packages: the go_library targets of the packages the module should hold.
        **kwargs: passed to the test.
    """

    # The sources of the packages and of those they depend on
    gopath = name + ".gopath"
    go_path(
        name = gopath,
        include_data = False,
        tags = ["manual"],
        testonly = True,
        deps = packages,
    )
    check = name + ".check"
    _go_module_check(
        name = check,
        srcs = srcs,
        importpath = importpath,
        gopath = ":" + gopath,
        tags = ["manual"],
        testonly = True,
    )
    build_test(
        name = name,
        targets = [":" + check],
        **kwargs
    )
