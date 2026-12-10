local luaunit = require 'luaunit'
local class = require 'pl.class'
local tablex = require 'pl.tablex'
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
    { name = 'ServiceA', classes = {
      { name = 'Shape', base = { service = 'ServiceA', name = 'Circle' } },
      { name = 'Circle', base = { service = 'ServiceA', name = 'Shape' } },
    } },
  }
  local ok, err = pcall(Service.class_hierarchy, services, {ServiceA = {}})
  luaunit.assertFalse(ok)
  luaunit.assertStrContains(err, 'derives from itself')
end

-- Shape <- Circle (deprecated) <- Ring, with Ring not deprecated, and Circle <- Oval
-- (deprecated) <- Ellipse, with Ellipse not deprecated
local function deprecated_hierarchy()
  local classes = {}
  local function add(id, name, base, reason)
    classes[#classes + 1] = {
      id = id, name = name, deprecated = reason ~= nil, deprecated_reason = reason,
      base = base and { code = Types.CLASS, service = 'ServiceA', name = base, types = {} },
      methods = {{
        name = 'Describe', procedure = name .. '_Describe', parameters = {},
        return_type = {code = Types.STRING, service = '', name = '', types = {}},
      }},
    }
  end
  add(1, 'Shape')
  add(2, 'Circle', 'Shape', 'Use Shape')
  add(3, 'Ring', 'Circle')
  add(4, 'Oval', 'Circle', 'Use Ellipse')
  add(5, 'Ellipse', 'Oval')
  local svc = {
    id = 1, name = 'ServiceA', classes = classes,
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

-- A definition that counts the reads of the given member groups, by the name of the definition
-- and the group
local function counting(definition, groups, counts, path)
  local hidden = {}
  for _, group in ipairs(groups) do
    hidden[group] = definition[group]
    definition[group] = nil
  end
  return setmetatable(definition, { __index = function(_, key)
    if tablex.find(groups, key) then
      counts[path .. '.' .. key] = (counts[path .. '.' .. key] or 0) + 1
      return hidden[key]
    end
  end })
end

function TestTypes:test_one_walk_of_each_group_at_connect()
  -- Circle (deprecated, so its inherited members are wrapped) derives from Shape, in another
  -- service that also has a procedure and a property
  local string_type = {code = Types.STRING, service = '', name = '', types = {}}
  local function class_definition(id, name, base)
    return {
      id = id, name = name, deprecated = base ~= nil,
      base = base and { code = Types.CLASS, service = 'ServiceB', name = base, types = {} },
      methods = {{
        name = 'Describe', procedure = name .. '_Describe', parameters = {},
        return_type = string_type,
      }},
      static_methods = {{
        name = 'Make', procedure = name .. '_static_Make', parameters = {},
      }},
      properties = {{
        name = 'Name', type = string_type, getter = { procedure = name .. '_get_Name' },
      }},
    }
  end
  local counts = {}
  local class_groups = {'methods', 'static_methods', 'properties'}
  local service_groups = {'procedures', 'properties'}
  local function service_definition(name, cls, extra)
    local svc = {
      id = 1, name = name, enumerations = {}, structs = {}, exceptions = {},
      classes = { counting(cls, class_groups, counts, name .. '.' .. cls.name) },
    }
    for key, value in pairs(extra) do
      svc[key] = value
    end
    return counting(svc, service_groups, counts, name)
  end
  local derived = service_definition('ServiceA', class_definition(1, 'Circle', 'Shape'), {})
  local base = service_definition('ServiceB', class_definition(2, 'Shape'), {
    procedures = {{ name = 'Run', procedure = 'Run', parameters = {} }},
    properties = {{
      name = 'Size', type = string_type, getter = { procedure = 'get_Size' },
    }},
  })
  local connection = {_types = Types(), _procedure_parameters = {}}
  connection._invoke = function() return 'value' end
  Service.create_services(connection, {derived, base})
  luaunit.assertEquals(counts, {
    ['ServiceA.procedures'] = 1,
    ['ServiceA.properties'] = 1,
    ['ServiceA.Circle.methods'] = 1,
    ['ServiceA.Circle.static_methods'] = 1,
    ['ServiceA.Circle.properties'] = 1,
    ['ServiceB.procedures'] = 1,
    ['ServiceB.properties'] = 1,
    ['ServiceB.Shape.methods'] = 1,
    ['ServiceB.Shape.static_methods'] = 1,
    ['ServiceB.Shape.properties'] = 1,
  })
end

return TestTypes
