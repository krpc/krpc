local luaunit = require 'luaunit'
local class = require 'pl.class'
local Types = require 'krpc.types'
local Service = require 'krpc.service'

local TestTypes = class()

function TestTypes:test_nullable_type_shares_its_lua_type()
  local types = Types()
  -- Nullability belongs to the position a value sits in, so a class has one metatable
  -- however the position that holds it is declared
  local cls = types:class_type('ServiceName', 'ClassName')
  luaunit.assertIs(cls.lua_type, types:nullable(cls).lua_type)
  local enumeration = types:enumeration_type('ServiceName', 'EnumName')
  local nullable_enumeration = types:nullable(enumeration)
  enumeration:set_values({a = 0})
  luaunit.assertIs(enumeration.lua_type, nullable_enumeration.lua_type)
  local struct = types:struct_type('ServiceName', 'StructName')
  local nullable_struct = types:nullable(struct)
  struct:set_fields({{'count', types:uint32_type()}})
  luaunit.assertIs(struct.lua_type, nullable_struct.lua_type)
  luaunit.assertEquals(struct.field_types, nullable_struct.field_types)
end

function TestTypes:test_flags_value_named_after_a_method()
  local types = Types()
  local typ = types:enumeration_type('ServiceName', 'FlagsName')
  typ:set_values({none = 0, union = 1, contains = 2}, true)
  local flags = typ.lua_type
  local value = flags.union:union(flags.contains)
  luaunit.assertEquals(value.value, 3)
  luaunit.assertTrue(value:contains(flags.union))
  luaunit.assertIs(value._class, flags)
end

function TestTypes:test_struct_and_class_compare_unequal_to_other_values()
  local types = Types()
  local struct_type = types:struct_type('ServiceName', 'EqualityStruct')
  struct_type:set_fields({{'count', types:uint32_type()}})
  local class_type = types:class_type('ServiceName', 'EqualityClass')
  for _, value in ipairs({struct_type.lua_type(1), class_type.lua_type(1)}) do
    luaunit.assertFalse(Types.none == value)
    luaunit.assertFalse(value == Types.none)
    luaunit.assertFalse({} == value)
    luaunit.assertFalse(value == {})
  end
end

function TestTypes:test_struct_ordering_of_a_field_that_orders_neither_way()
  local types = Types()
  local typ = types:struct_type('ServiceName', 'NanStruct')
  typ:set_fields({{'value', types:double_type()}, {'count', types:uint32_type()}})
  -- A NaN is unequal to itself and orders neither way, so ordering moves on to the next
  -- field rather than calling the two values ordered
  local nan = 0/0
  luaunit.assertTrue(typ.lua_type(nan, 1) < typ.lua_type(nan, 2))
  luaunit.assertFalse(typ.lua_type(nan, 2) < typ.lua_type(nan, 1))
end

function TestTypes:test_none()
  luaunit.assertEquals(tostring(Types.none), 'none')
  luaunit.assertTrue(Types.none == Types.none)
  luaunit.assertFalse(Types.none ~= Types.none)
  luaunit.assertTrue(Types.none ~= nil)
  luaunit.assertTrue(Types.none ~= true)
  luaunit.assertTrue(Types.none ~= false)
  luaunit.assertTrue(Types.none ~= 'foo')
  luaunit.assertTrue(Types.none ~= {'foo'})
  luaunit.assertTrue(Types.none ~= class()())
end

function TestTypes:test_class_that_derives_from_itself()
  local services = {
    { name = 'ServiceA', procedures = {}, classes = {
      { name = 'Shape', base = 'ServiceA.Circle' },
      { name = 'Circle', base = 'ServiceA.Shape' },
    } },
  }
  local ok, err = pcall(Service.class_hierarchy, services)
  luaunit.assertFalse(ok)
  luaunit.assertStrContains(err, 'derives from itself')
end

-- Shape <- Circle (deprecated) <- Ring, with Ring not deprecated, and Circle <- Oval
-- (deprecated) <- Ellipse, with Ellipse not deprecated
local function deprecated_hierarchy()
  local classes, procedures = {}, {}
  local function add(id, name, base, reason)
    classes[#classes + 1] = {
      id = id, name = name, base = base, deprecated = reason ~= nil, deprecated_reason = reason
    }
    procedures[#procedures + 1] = {
      name = name .. '_Describe',
      parameters = {{
        name = 'this', type = {code = Types.CLASS, service = 'ServiceA', name = name, types = {}}
      }},
      return_type = {code = Types.STRING, service = '', name = '', types = {}},
    }
  end
  add(1, 'Shape', '')
  add(2, 'Circle', 'ServiceA.Shape', 'Use Shape')
  add(3, 'Ring', 'ServiceA.Circle')
  add(4, 'Oval', 'ServiceA.Circle', 'Use Ellipse')
  add(5, 'Ellipse', 'ServiceA.Oval')
  local svc = {
    id = 1, name = 'ServiceA', classes = classes, procedures = procedures,
    enumerations = {}, structs = {}, exceptions = {},
  }
  local connection = {_types = Types(), _procedure_parameters = {}}
  connection._invoke = function() return 'value' end
  Service.create_services(connection, {svc})
  return connection._types
end

function TestTypes:test_member_a_deprecated_class_inherits()
  local warn = Types.warn
  -- Each class gets a connection of its own, as a message warns once per connection
  local function warnings_of(name)
    local types = deprecated_hierarchy()
    local caught = {}
    Types.warn = function(message) caught[#caught + 1] = message end
    types:class_type('ServiceA', name).lua_type(1):describe()
    Types.warn = warn
    return caught
  end
  luaunit.assertEquals(warnings_of('Circle'), {'ServiceA.Circle.describe is deprecated: Use Shape'})
  luaunit.assertEquals(warnings_of('Ring'), {})
  luaunit.assertEquals(warnings_of('Shape'), {})
  luaunit.assertEquals(warnings_of('Oval'), {'ServiceA.Oval.describe is deprecated: Use Ellipse'})
  luaunit.assertEquals(warnings_of('Ellipse'), {})
end

return TestTypes
