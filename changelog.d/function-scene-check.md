## server

- Server side functions
  - **Breaking:** Throw `KRPC.UnsupportedSceneException` for a call outside its game scenes, which a
    function can now catch by name (#1508)

## experimental/ksa

- Mod
  - **Breaking:** Throw `KRPC.UnsupportedSceneException` for a call outside its game scenes in a
    server side function, which the function can now catch by name (#1508)
