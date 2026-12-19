local krpc = require 'krpc'
local conn = krpc.connect()
local vessel = conn.space_center.active_vessel
local Expression = conn.krpc.Expression

-- [docs]
-- updates = 0, kept from one evaluation to the next
local updates = Expression.state_variable(
  'updates', Expression.constant_int(0))
-- if vessel.thrust > 0 then updates = updates + 1 end
-- return updates
local thrust = Expression.call(conn:get_call(vessel.get_thrust, vessel))
local counter = Expression.block({
  Expression.if_then(
    Expression.greater_than(thrust, Expression.constant_float(0)),
    Expression.assign(
      updates, Expression.add(updates, Expression.constant_int(1)))),
  updates
})

-- Run the function in a loop, as this client has no streams
while true do
  print('Runs with the engines firing: ' .. conn:run(counter))
end
-- [/docs]
