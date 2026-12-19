local krpc = require 'krpc'
local conn = krpc.connect()
local space_center = conn.space_center
-- [docs]
local parts = space_center.editor.vessel.parts
for _, bay in ipairs(parts.cargo_bays) do
  bay.open = true
  print(bay.part.title)
end
-- [/docs]
