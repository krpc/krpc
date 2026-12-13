" Lua protobuf tools "

load(":descriptor.bzl", "DESCRIPTOR_ATTRS", "descriptor_set")

def _impl(ctx):
    output = ctx.outputs.out
    descriptor = descriptor_set(ctx)

    ctx.actions.run(
        executable = ctx.executable._wrapper,
        arguments = [descriptor.path, output.path],
        inputs = [descriptor],
        outputs = [output],
        mnemonic = "ProtobufLua",
    )

protobuf_lua = rule(
    doc = """A lua module returning the descriptor set of a .proto file, as a string.

    lua-protobuf loads a schema at run time with pb.load, from these bytes.""",
    implementation = _impl,
    attrs = DESCRIPTOR_ATTRS | {
        "src": attr.label(allow_single_file = [".proto"]),
        "out": attr.output(mandatory = True),
        "_wrapper": attr.label(
            default = Label("//tools/build/protobuf:lua_descriptor"),
            executable = True,
            cfg = "exec",
        ),
    },
)
