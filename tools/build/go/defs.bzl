" Go tools "

load("@bazel_skylib//rules:build_test.bzl", "build_test")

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
