" Rust protobuf tools "

load(":descriptor.bzl", "DESCRIPTOR_ATTRS", "descriptor_set")

def _impl(ctx):
    output = ctx.outputs.out
    descriptor = descriptor_set(ctx, ["--include_imports", "--include_source_info"])

    args = ctx.actions.args()
    args.add("--descriptors", descriptor.path)
    args.add("--out", output.path)
    if ctx.attr.descriptors:
        args.add("--embed")
    ctx.actions.run(
        executable = ctx.executable._protogen,
        arguments = [args],
        inputs = [descriptor],
        outputs = [output],
        mnemonic = "ProtobufRust",
        progress_message = "Generating Rust code for %{label}",
    )

protobuf_rust = rule(
    doc = "The prost code of a protobuf file, and with descriptors its descriptor set.",
    implementation = _impl,
    attrs = DESCRIPTOR_ATTRS | {
        "src": attr.label(allow_single_file = [".proto"]),
        "out": attr.output(mandatory = True),
        "descriptors": attr.bool(default = False),
        "_protogen": attr.label(
            default = Label("//tools/build/rust:protogen"),
            executable = True,
            cfg = "exec",
        ),
    },
)
