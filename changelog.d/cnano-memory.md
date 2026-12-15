## client/cnano

- Fix a crash when an allocation for a returned string or collection fails, which now returns
  `KRPC_ERROR_NO_MEMORY` (#1517)
- Fix a memory leak when a call fails after its result arrives, such as with
  `KRPC_ERROR_BUFFER_TOO_SMALL` (#1517)
