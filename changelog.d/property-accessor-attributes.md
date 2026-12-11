## server

- Writing services
  - Add `GetterGameScene` and `SetterGameScene` to `KRPCProperty`, for an accessor available
    in other game scenes than its property
  - Allow `KRPCRequiresMod` on a property accessor and on a `KRPCPropertySetter` method
  - **Breaking:** Refuse `KRPCNullable` on a property accessor, and an extension property whose
    getter and setter differ in nullability

## experimental/ksa

- Mod
  - Add `GetterGameScene` and `SetterGameScene` to `KRPCProperty`, for an accessor available
    in other game scenes than its property
  - Allow `KRPCRequiresMod` on a property accessor and on a `KRPCPropertySetter` method
  - **Breaking:** Refuse `KRPCNullable` on a property accessor, and an extension property whose
    getter and setter differ in nullability
