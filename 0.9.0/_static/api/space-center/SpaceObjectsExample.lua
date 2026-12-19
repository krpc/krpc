local krpc = require 'krpc'

local conn = krpc.connect('Space Objects Example')
for _, vessel in ipairs(conn.space_center.space_objects) do
  local space_object = vessel.space_object
  if not space_object.tracked then
    space_object:start_tracking()
    print('Tracking ' .. vessel.name)
  end
end
