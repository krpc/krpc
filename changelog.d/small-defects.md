## server

- Fix rate limiting of a stream whose rate was once set close to zero (#1514)

## experimental/ksa

- Mod
  - Fix rate limiting of a stream whose rate was once set close to zero (#1514)

## client/python

- Raise `TypeError` when ordering a remote object against another type, in place of
  `NotImplementedError` (#1514)

## client/cnano

- Fix a build error with `KRPC_ERROR_CHECK_ASSERT` or `KRPC_ERROR_CHECK_EXIT` defined and
  no include of `assert.h` or `stdlib.h` (#1514)
