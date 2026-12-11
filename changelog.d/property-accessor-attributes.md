## server

- Writing services
  - Add `GetterGameScene` and `SetterGameScene` to `KRPCProperty`, for an accessor available
    in other game scenes than its property (#1496)
  - Allow `KRPCRequiresMod` on a property accessor and on a `KRPCPropertySetter` method (#1496)
  - **Breaking:** Refuse `KRPCNullable` on a property accessor, and an extension property whose
    getter and setter differ in nullability (#1496)
  - Take the reason for a property accessor's deprecation from its own `Obsolete`, in place of
    the property's (#1496)

## experimental/ksa

- Mod
  - Add `GetterGameScene` and `SetterGameScene` to `KRPCProperty`, for an accessor available
    in other game scenes than its property (#1496)
  - Allow `KRPCRequiresMod` on a property accessor and on a `KRPCPropertySetter` method (#1496)
  - **Breaking:** Refuse `KRPCNullable` on a property accessor, and an extension property whose
    getter and setter differ in nullability (#1496)
  - Take the reason for a property accessor's deprecation from its own `Obsolete`, in place of
    the property's (#1496)

## tools/krpctools

- docgen
  - Show a property's deprecation and mods for each accessor when they differ, in place of the
    getter's alone (#1496)
- clientgen
  - Mark each deprecated property accessor with its own reason, in place of the getter's (#1496)
