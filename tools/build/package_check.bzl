"""The shared part of the rules that check that an assembled package builds with its own tool"""

def package_check_attrs(check):
    """The attributes package_check needs.

    Args:
        check: the program of the check, which calls package_check.main.
    """
    return {
        "_runner": attr.label(
            default = Label("//tools/build:run_and_stamp"),
            executable = True,
            cfg = "exec",
        ),
        "_check": attr.label(
            default = Label(check),
            executable = True,
            cfg = "exec",
        ),
    }

def package_check(ctx, config, inputs, mnemonic, progress_message):
    """Runs the check of a rule.

    Args:
        ctx: the context of the rule.
        config: the values the check reads, as a struct or dict.
        inputs: a depset of the files the check reads.
        mnemonic: the mnemonic of the action.
        progress_message: the progress message of the action.

    Returns:
        The providers of the rule, with a file that exists once the check passes.
    """
    config_file = ctx.actions.declare_file(ctx.label.name + ".json")
    ctx.actions.write(config_file, json.encode(config))
    stamp = ctx.actions.declare_file(ctx.label.name + ".stamp")
    ctx.actions.run(
        executable = ctx.executable._runner,
        arguments = [stamp.path, ctx.executable._check.path, config_file.path],
        inputs = depset([config_file], transitive = [inputs]),
        tools = [ctx.attr._check[DefaultInfo].files_to_run],
        outputs = [stamp],
        mnemonic = mnemonic,
        progress_message = progress_message,
    )
    return [DefaultInfo(files = depset([stamp]))]
