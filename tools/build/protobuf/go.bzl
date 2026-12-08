" Go protobuf tools "

def _impl(ctx):
    output = ctx.outputs.out
    protoc_output = output.path + ".tmp-proto-go"

    args = ctx.actions.args()
    args.add("--protoc", ctx.file._protoc.path)
    args.add("--mkdir", protoc_output)
    args.add("--copy", protoc_output + "/**/*.pb.go=" + output.path)
    args.add("--")
    args.add("--plugin=protoc-gen-go=" + ctx.executable._plugin.path)
    args.add("--go_out=" + protoc_output)
    args.add("--go_opt=paths=source_relative")
    args.add("--go_opt=M%s=%s" % (ctx.file.src.path, ctx.attr.importpath))
    args.add(ctx.file.src.path)

    ctx.actions.run(
        executable = ctx.executable._runner,
        arguments = [args],
        inputs = [ctx.file.src, ctx.file._protoc],
        tools = [ctx.attr._plugin[DefaultInfo].files_to_run],
        outputs = [output],
        mnemonic = "ProtobufGo",
    )

protobuf_go = rule(
    doc = "The Go source protoc-gen-go generates for the messages of a .proto file.",
    implementation = _impl,
    attrs = {
        "src": attr.label(allow_single_file = [".proto"]),
        "out": attr.output(mandatory = True),
        # The import path of the package the source is compiled into
        "importpath": attr.string(mandatory = True),
        "_protoc": attr.label(default = Label("//tools/build/protobuf:protoc"), allow_single_file = True),
        "_plugin": attr.label(
            default = Label("@org_golang_google_protobuf//cmd/protoc-gen-go"),
            executable = True,
            cfg = "exec",
        ),
        "_runner": attr.label(
            default = Label("//tools/build/protobuf:run_protoc"),
            executable = True,
            cfg = "exec",
        ),
    },
)
