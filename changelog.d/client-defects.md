## server

- Fix the error for a null value in a server side function, such as a null condition, which said its type does not allow null (#1523)

## experimental/ksa

- Mod
  - Fix the error for a null value in a server side function, such as a null condition, which said its type does not allow null (#1523)

## client/cnano

- Fix the connection ending when an event that a call returned fires (#1523)
- Fix a crash in `krpc_connect` given a null name, which now connects with no name (#1523)
- Fix `krpc_disconnect` closing a connection a second time, after a failed `krpc_connect` or an
  earlier `krpc_disconnect` (#1523)

## client/java

- Fix the hash code of equal streams on two connections differing (#1523)

## client/lua

- Fix the connection ending when an event that a call returned fires (#1523)
- Raise an error when assigning to a property that has no setter, which stored the value in the client (#1523)
- Close a connection held in a to-be-closed variable, on Lua 5.4 (#1523)