--- The calls of remote procedures that KRPC.Expression.call and call_with_arguments take. Each
--- holds its KRPC.ProcedureCall message in _message, which only the client reads.
local class = require 'pl.class'

local call = {}

--- A call of a remote procedure, as a Call or a CallTemplate
local Procedure = class()
call.Procedure = Procedure

function Procedure:_init(message)
  self._message = message
end

--- A call of a remote procedure with its arguments, returned by Connection:get_call
local Call = class(Procedure)
call.Call = Call

--- A call of a remote procedure with no arguments, returned by Connection:get_call_template
local CallTemplate = class(Procedure)
call.CallTemplate = CallTemplate

return call
