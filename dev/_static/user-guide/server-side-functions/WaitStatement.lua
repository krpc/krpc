local krpc = require 'krpc'
local conn = krpc.connect()
local Expression = conn.krpc.Expression
local flight = conn.space_center.active_vessel:flight()
local mean_altitude = conn:get_call(flight.get_mean_altitude, flight)
-- [docs]
-- Wait until the vessel climbs past 1000 m, then read its altitude
local altitude = Expression.call(mean_altitude)
local expr = Expression.block({
  Expression.wait_until(
    Expression.greater_than(altitude, Expression.constant_double(1000)),
    Expression.constant_int(0)),
  altitude
})
print(conn:run(expr))
-- [/docs]
