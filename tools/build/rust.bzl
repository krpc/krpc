"""Rules for the Rust client's build"""

load("@bazel_skylib//rules:build_test.bzl", "build_test")
load("@rules_cc//cc:action_names.bzl", "CPP_LINK_EXECUTABLE_ACTION_NAME")
load("@rules_cc//cc:find_cc_toolchain.bzl", "find_cc_toolchain", "use_cc_toolchain")
load("@rules_cc//cc/common:cc_common.bzl", "cc_common")
load("@rules_rust//rust:rust_common.bzl", "CrateInfo", "DepInfo")
load(":package_check.bzl", "package_check", "package_check_attrs")

def _dirname(file):
    return file.dirname

def _extern(crate):
    return "--extern=%s=%s" % (crate.name, crate.output.path)

def _deprecation_signals_impl(ctx):
    toolchain = ctx.toolchains["@rules_rust//rust:toolchain_type"]
    crates = [d[CrateInfo] for d in ctx.attr.deps]
    outputs = depset(
        [c.output for c in crates],
        transitive = [d[DepInfo].transitive_crate_outputs for d in ctx.attr.deps],
    )
    args = ctx.actions.args()
    args.add(ctx.outputs.out)
    args.add(ctx.file.src)
    args.add("rustc")
    args.add(toolchain.rustc)
    args.add(ctx.file.src)
    args.add("--crate-type=lib")
    args.add("--edition=%s" % toolchain.default_edition)
    args.add("--target=%s" % toolchain.target_flag_value)
    args.add("--sysroot=%s" % toolchain.sysroot)
    args.add_all(crates, map_each = _extern)
    args.add_all(outputs, map_each = _dirname, format_each = "-Ldependency=%s", uniquify = True)
    ctx.actions.run(
        executable = ctx.executable._tool,
        arguments = [args],
        inputs = depset([ctx.file.src], transitive = [outputs, toolchain.all_files]),
        outputs = [ctx.outputs.out],
        mnemonic = "DeprecationSignals",
        progress_message = "Compiling the uses of deprecated members in %s" % ctx.label,
    )

rust_deprecation_signals = rule(
    implementation = _deprecation_signals_impl,
    doc = """A module holding the compiler's deprecation warnings for each use in a source, as
    described in deprecation_signals.py. The source compiles against the crates of its deps.""",
    attrs = {
        "src": attr.label(allow_single_file = [".rs"]),
        "deps": attr.label_list(providers = [CrateInfo]),
        "out": attr.output(mandatory = True),
        "_tool": attr.label(
            default = Label("//tools/build:deprecation_signals"),
            executable = True,
            cfg = "exec",
        ),
    },
    toolchains = ["@rules_rust//rust:toolchain_type"],
)

def _crate_check_impl(ctx):
    toolchain = ctx.toolchains["@rules_rust//rust:toolchain_type"]
    cc_toolchain = find_cc_toolchain(ctx)
    features = cc_common.configure_features(
        ctx = ctx,
        cc_toolchain = cc_toolchain,
        requested_features = ctx.features,
        unsupported_features = ctx.disabled_features,
    )
    return package_check(
        ctx,
        config = {
            "cargo": toolchain.cargo.path,
            "rustc": toolchain.rustc.path,
            "rustdoc": toolchain.rust_doc.path,
            "target": toolchain.target_flag_value,
            "linker": cc_common.get_tool_for_action(
                feature_configuration = features,
                action_name = CPP_LINK_EXECUTABLE_ACTION_NAME,
            ),
            "link_args": cc_common.get_memory_inefficient_command_line(
                feature_configuration = features,
                action_name = CPP_LINK_EXECUTABLE_ACTION_NAME,
                variables = cc_common.create_link_variables(
                    feature_configuration = features,
                    cc_toolchain = cc_toolchain,
                ),
            ),
            "crate": ctx.file.crate.path,
            "packages": [x.path for x in ctx.files._packages],
            "features": ctx.attr.crate_features,
        },
        inputs = depset(
            [ctx.file.crate, toolchain.cargo] + ctx.files._packages,
            transitive = [toolchain.all_files, cc_toolchain.all_files],
        ),
        mnemonic = "RustCrateCheck",
        progress_message = "Building the Rust crate %s" % ctx.label,
    )

_rust_crate_check = rule(
    implementation = _crate_check_impl,
    attrs = {
        "crate": attr.label(allow_single_file = [".crate"], mandatory = True),
        "crate_features": attr.string_list(),
        "_packages": attr.label(default = Label("@cargo_packages//:packages")),
    } | package_check_attrs("//tools/build:check_rust_crate"),
    fragments = ["cpp"],
    toolchains = ["@rules_rust//rust:toolchain_type"] + use_cc_toolchain(),
)

def rust_crate_build_test(name, crate, crate_features, **kwargs):
    """A test that a packaged crate builds with cargo, with no other file.

    Args:
        name: the target name.
        crate: the .crate file.
        crate_features: the features to build the crate with, each alone, in addition to its
            default features and to none.
        **kwargs: passed to the test.
    """
    check = name + ".check"
    _rust_crate_check(
        name = check,
        crate = crate,
        crate_features = crate_features,
        tags = ["manual"],
        testonly = True,
    )
    build_test(
        name = name,
        targets = [":" + check],
        **kwargs
    )
