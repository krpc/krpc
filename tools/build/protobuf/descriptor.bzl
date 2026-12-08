" The descriptor set of a .proto file "

# The attributes descriptor_set reads
DESCRIPTOR_ATTRS = {
    "_protoc": attr.label(default = Label("//tools/build/protobuf:protoc"), allow_single_file = True),
    "_runner": attr.label(
        default = Label("//tools/build/protobuf:run_protoc"),
        executable = True,
        cfg = "exec",
    ),
}

def descriptor_set(ctx, flags = []):
    """Declares the action that writes the descriptor set of the rule's src.

    Args:
        ctx: the rule's context, with the attributes of DESCRIPTOR_ATTRS.
        flags: protoc flags added to the descriptor set's.

    Returns:
        The descriptor set file.
    """
    descriptor = ctx.actions.declare_file(ctx.label.name + ".pb")
    args = ctx.actions.args()
    args.add("--protoc", ctx.file._protoc.path)
    args.add("--")
    args.add("--descriptor_set_out=" + descriptor.path)
    args.add_all(flags)
    args.add(ctx.file.src.path)
    ctx.actions.run(
        executable = ctx.executable._runner,
        arguments = [args],
        inputs = [ctx.file.src, ctx.file._protoc],
        outputs = [descriptor],
        mnemonic = "ProtobufDescriptor",
    )
    return descriptor
