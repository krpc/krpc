## service/MechJeb

- **Breaking:** Remove `MJServiceException`. An invalid mode now throws `ArgumentException`,
  and a module or operation missing from the installed MechJeb throws the same error as any
  other missing member (#1435)
