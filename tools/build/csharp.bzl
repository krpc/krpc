" C# rules that run the analyzers set in //tools/build/dotnet:analyzers.globalconfig, and optimize "

load(
    "@rules_dotnet//dotnet:defs.bzl",
    _csharp_binary = "csharp_binary",
    _csharp_library = "csharp_library",
    _csharp_nunit_test = "csharp_nunit_test",
)

def _with_defaults(kwargs):
    kwargs["deps"] = kwargs.get("deps", []) + ["@paket.main//microsoft.codeanalysis.netanalyzers"]
    kwargs["analyzer_configs"] = ["//tools/build/dotnet:analyzers.globalconfig"] + kwargs.get("analyzer_configs", [])

    # rules_dotnet compiles without optimization in fastbuild, Bazel's default mode, which
    # marks an assembly for the .NET JIT never to optimize. Every mode but dbg optimizes, so
    # the release, the tests and the benchmarks all run the code that ships.
    kwargs["compiler_options"] = select({
        "//tools/build:dbg": [],
        "//conditions:default": ["/optimize+"],
    }) + kwargs.get("compiler_options", [])
    return kwargs

def csharp_library(**kwargs):
    _csharp_library(**_with_defaults(kwargs))

def csharp_binary(**kwargs):
    _csharp_binary(**_with_defaults(kwargs))

def csharp_nunit_test(**kwargs):
    _csharp_nunit_test(**_with_defaults(kwargs))
