" the Go packages of the services "

load("@rules_go//go:def.bzl", "go_library")
load("//tools/krpctools:services.bzl", "SERVICES")

# The import path of the client's module
GO_MODULE = "github.com/krpc/krpc-go"

# The services the client ships a package for. The KRPC service's stubs are in the runtime's
# package, and the test service's are for the tests only.
_SHIPPED = [service for service in SERVICES if service.name != "KRPC" and not service.test]

# The packages of the services the client ships, which a program can import
GO_SERVICE_LIBRARIES = [Label("//client/go:" + service.name.lower()) for service in _SHIPPED]

def _directory(service):
    """The directory of a service's package in the module.

    A game's services are under the game's directory, as in ksp/spacecenter.
    """
    name = service.name.lower()
    return service.game + "/" + name if service.game else name

# The path of the stubs of each service the client ships, where it is not clientgen's default
GO_SERVICE_OUTS = {
    service.name: "%s/%s.go" % (_directory(service), service.name.lower())
    for service in _SHIPPED
    if service.game
}

def go_services():
    """Declares a go_library per service the client ships, from its services-<name> stubs."""
    for service in _SHIPPED:
        name = service.name.lower()
        go_library(
            name = name,
            srcs = [":services-" + name],
            importpath = GO_MODULE + "/" + _directory(service),
            visibility = ["//visibility:public"],
            deps = [":krpc"] + [":" + dep.lower() for dep in service.deps if dep != "KRPC"],
        )
