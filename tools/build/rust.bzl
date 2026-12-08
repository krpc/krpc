"""Rules for the Rust client's build"""

load("@rules_rust//rust:rust_common.bzl", "CrateInfo", "DepInfo")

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
