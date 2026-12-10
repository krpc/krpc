local class = require 'pl.class'
local List = require 'pl.List'
local Set = require 'pl.Set'
local Map = require 'pl.Map'
local seq = require 'pl.seq'
local stringx = require 'pl.stringx'
local utils = require 'pl.utils'
local compat = require 'krpc.compat'
local protobuf = require 'krpc.protobuf'
local calls = require 'krpc.call'

local Types = class()

-- The type codes, copied out of the schema once
local function _type_code(name)
  return protobuf.enum('Type.TypeCode', name)
end

Types.NONE = _type_code('NONE')
Types.DOUBLE = _type_code('DOUBLE')
Types.FLOAT = _type_code('FLOAT')
Types.SINT32 = _type_code('SINT32')
Types.SINT64 = _type_code('SINT64')
Types.UINT32 = _type_code('UINT32')
Types.UINT64 = _type_code('UINT64')
Types.BOOL = _type_code('BOOL')
Types.STRING = _type_code('STRING')
Types.BYTES = _type_code('BYTES')
Types.CLASS = _type_code('CLASS')
Types.ENUMERATION = _type_code('ENUMERATION')
Types.STRUCT = _type_code('STRUCT')
Types.TUPLE = _type_code('TUPLE')
Types.LIST = _type_code('LIST')
Types.SET = _type_code('SET')
Types.DICTIONARY = _type_code('DICTIONARY')
Types.EVENT = _type_code('EVENT')
Types.PROCEDURE_CALL = _type_code('PROCEDURE_CALL')
Types.STREAM = _type_code('STREAM')
Types.SERVICES = _type_code('SERVICES')

local VALUE_TYPES = Map{}
VALUE_TYPES:set(Types.DOUBLE, 'number')
VALUE_TYPES:set(Types.FLOAT, 'number')
VALUE_TYPES:set(Types.SINT32, 'number')
VALUE_TYPES:set(Types.SINT64, 'number')
VALUE_TYPES:set(Types.UINT32, 'number')
VALUE_TYPES:set(Types.UINT64, 'number')
VALUE_TYPES:set(Types.BOOL, 'boolean')
VALUE_TYPES:set(Types.STRING, 'string')
VALUE_TYPES:set(Types.BYTES, 'string')

-- The name of the message each message type code is carried as, in the krpc.schema package
local MESSAGE_TYPES = Map{}
MESSAGE_TYPES:set(Types.PROCEDURE_CALL, 'ProcedureCall')
MESSAGE_TYPES:set(Types.SERVICES, 'Services')

-- Every type code a type object can be built for. A definition from a newer server may name a
-- type code that is not among them, which is what makes a definition partly unusable rather
-- than malformed
local KNOWN_TYPE_CODES = Set{
  Types.CLASS, Types.ENUMERATION, Types.STRUCT, Types.STREAM, Types.EVENT,
  Types.TUPLE, Types.LIST, Types.SET, Types.DICTIONARY
}
for code in VALUE_TYPES:iter() do
  KNOWN_TYPE_CODES[code] = true
end
for code in MESSAGE_TYPES:iter() do
  KNOWN_TYPE_CODES[code] = true
end

--- The start of the error raised for a type this client cannot use. What names such a type is
--- skipped rather than failing the whole service, so the error has to be recognizable.
Types.UNKNOWN_TYPE_ERROR = 'Unknown type'

local CODE_TO_STRING = Map{}
CODE_TO_STRING:set(Types.DOUBLE, 'double')
CODE_TO_STRING:set(Types.FLOAT, 'float')
CODE_TO_STRING:set(Types.SINT32, 'sint32')
CODE_TO_STRING:set(Types.SINT64, 'sint64')
CODE_TO_STRING:set(Types.UINT32, 'uint32')
CODE_TO_STRING:set(Types.UINT64, 'uint64')
CODE_TO_STRING:set(Types.BOOL, 'bool')
CODE_TO_STRING:set(Types.STRING, 'string')
CODE_TO_STRING:set(Types.BYTES, 'bytes')
CODE_TO_STRING:set(Types.EVENT, 'Event')
CODE_TO_STRING:set(Types.PROCEDURE_CALL, 'ProcedureCall')
CODE_TO_STRING:set(Types.STREAM, 'Stream')
CODE_TO_STRING:set(Types.SERVICES, 'Services')

function Types:_init()
  self._types = Map{}
  self._warned_deprecated = {}
  -- The class types, by the service id and class id the server sends with an object
  self._classes_by_id = {}
end

-- A key for a class by its service id and class id, each 32 bits, exact in a double
local function _class_key(service_id, class_id)
  return service_id * 4294967296 + class_id
end

--- Record the ids of a class type, by which the server names the class of an object
function Types:register_class_id(service_id, class_id, typ)
  self._classes_by_id[_class_key(service_id, class_id)] = typ
  typ._classes_by_id = self._classes_by_id
end

-- Declared ahead of _protobuf_type, which calls it
local _copy_protobuf_type

-- A protocol buffer type, as the table a decoded krpc.schema.Type message is: every scalar
-- field set, to its zero value if nothing else
local function _protobuf_type(code, service, name, types)
  local protobuf_type = { code = code, service = service or '', name = name or '',
                          types = {}, nullable = false }
  if types ~= nil then
    for i, typ in ipairs(types) do
      protobuf_type.types[i] = _copy_protobuf_type(typ)
    end
  end
  return protobuf_type
end

function _copy_protobuf_type(src)
  local copy = _protobuf_type(src.code, src.service, src.name, src.types)
  copy.nullable = src.nullable == true
  return copy
end

-- A copy of the given protocol buffer type, marked as the given nullability
local function _nullable_protobuf_type(protobuf_type, nullable)
  local result = _copy_protobuf_type(protobuf_type)
  result.nullable = nullable
  return result
end

-- The key a type is cached under, built from the type code, the names, whether the position
-- holding it can be null and the types nested inside it in turn
local function _type_key(protobuf_type)
  local parts = { protobuf_type.code, protobuf_type.service, protobuf_type.name,
                  protobuf_type.nullable and 'null' or '' }
  for _, typ in ipairs(protobuf_type.types) do
    parts[#parts + 1] = '(' .. _type_key(typ) .. ')'
  end
  return table.concat(parts, ',')
end

function Types:as_type(protobuf_type)
  -- Return a type object given a protocol buffer type

  -- Get cached type
  local key = _type_key(protobuf_type)
  if self._types:get(key) then
    return self._types:get(key)
  end

  -- A nullable type is built from the type it is the nullable form of, so that the two share
  -- a lua type
  if protobuf_type.nullable then
    local typ = self:as_type(_nullable_protobuf_type(protobuf_type, false)):_as_nullable()
    self._types:set(key, typ)
    return typ
  end

  local typ
  if VALUE_TYPES:get(protobuf_type.code) then
    typ = Types.ValueType(protobuf_type)
  elseif protobuf_type.code == Types.CLASS then
    typ = Types.ClassType(protobuf_type)
  elseif protobuf_type.code == Types.ENUMERATION then
    typ = Types.EnumerationType(protobuf_type)
  elseif protobuf_type.code == Types.STRUCT then
    typ = Types.StructType(protobuf_type)
  elseif protobuf_type.code == Types.TUPLE then
    typ = Types.TupleType(protobuf_type, self)
  elseif protobuf_type.code == Types.LIST then
    typ = Types.ListType(protobuf_type, self)
  elseif protobuf_type.code == Types.SET then
    typ = Types.SetType(protobuf_type, self)
  elseif protobuf_type.code == Types.DICTIONARY then
    typ = Types.DictionaryType(protobuf_type, self)
  elseif protobuf_type.code == Types.STREAM or protobuf_type.code == Types.EVENT then
    typ = Types.StreamType(protobuf_type)
  elseif protobuf_type.code == Types.PROCEDURE_CALL then
    typ = Types.CallType(protobuf_type)
  elseif MESSAGE_TYPES:get(protobuf_type.code) then
    typ = Types.MessageType(protobuf_type)
  else
    error(Types.UNKNOWN_TYPE_ERROR .. ' code ' .. tostring(protobuf_type.code))
  end

  self._types:set(key, typ)
  return typ
end

function Types:double_type()
  -- Get a double value type
  return self:as_type(_protobuf_type(Types.DOUBLE))
end

function Types:float_type()
  -- Get a float value type
  return self:as_type(_protobuf_type(Types.FLOAT))
end

function Types:sint32_type()
  -- Get an sint32 value type
  return self:as_type(_protobuf_type(Types.SINT32))
end

function Types:sint64_type()
  -- Get an sint64 value type
  return self:as_type(_protobuf_type(Types.SINT64))
end

function Types:uint32_type()
  -- Get a uint32 value type
  return self:as_type(_protobuf_type(Types.UINT32))
end

function Types:uint64_type()
  -- Get a uint64 value type
  return self:as_type(_protobuf_type(Types.UINT64))
end

function Types:bool_type()
  -- Get a bool value type
  return self:as_type(_protobuf_type(Types.BOOL))
end

function Types:string_type()
  -- Get a string value type
  return self:as_type(_protobuf_type(Types.STRING))
end

function Types:bytes_type()
  -- Get a bytes value type
  return self:as_type(_protobuf_type(Types.BYTES))
end

function Types:class_type(service, name)
  -- Get a class type
  return self:as_type(_protobuf_type(Types.CLASS, service, name))
end

function Types:enumeration_type(service, name)
  -- Get an enumeration type
  return self:as_type(_protobuf_type(Types.ENUMERATION, service, name))
end

function Types:struct_type(service, name)
  -- Get a struct type
  return self:as_type(_protobuf_type(Types.STRUCT, service, name))
end

function Types:tuple_type(value_types)
  -- Get a tuple type
  local types = seq.copy(seq.map(function (x) return x.protobuf_type end, value_types))
  return self:as_type(_protobuf_type(Types.TUPLE, nil, nil, types))
end

function Types:list_type(value_type)
  -- Get a list type
  return self:as_type(_protobuf_type(Types.LIST, nil, nil,
                                     { value_type.protobuf_type }))
end

function Types:set_type(value_type)
  -- Get a set type
  return self:as_type(_protobuf_type(Types.SET, nil, nil,
                                     { value_type.protobuf_type }))
end

function Types:dictionary_type(key_type, value_type)
  -- Get a dictionary type
  return self:as_type(_protobuf_type(Types.DICTIONARY, nil, nil,
                                     { key_type.protobuf_type, value_type.protobuf_type }))
end

function Types:procedure_call_type()
  -- Get a StreamMessage message type
  return self:as_type(_protobuf_type(Types.PROCEDURE_CALL))
end

function Types:stream_type()
  -- Get a stream type
  return self:as_type(_protobuf_type(Types.STREAM))
end

function Types:services_type()
  -- Get a Services message type
  return self:as_type(_protobuf_type(Types.SERVICES))
end

function Types:nullable(typ)
  -- Get the given type at a position that can hold null
  if typ.nullable then
    return typ
  end
  local nullable_type = typ:_as_nullable()
  local key = _type_key(nullable_type.protobuf_type)
  if not self._types:get(key) then
    self._types:set(key, nullable_type)
  end
  return nullable_type
end

function Types:coerce_to(value, typ)
  -- Coerce a value to the specified type (specified by a type object).
  --        Raises an error if the coercion is not possible.
  -- A null stands at a position that can hold one, whatever the type there is
  if typ.nullable and rawequal(value, Types.none) then
    return Types.none
  end
  if type(value) == typ.lua_type then
    return value
  end
  -- Coerce identical class types from different client connections, or a class derived from it
  if typ:is_a(Types.ClassType) and Types.RemoteObject:class_of(value) then
    local cls = getmetatable(value)
    while cls ~= nil and cls ~= Types.RemoteObject do
      if typ.lua_type._service_name == rawget(cls, '_service_name') and
         typ.lua_type._class_name == rawget(cls, '_class_name') then
        return typ.lua_type(value._object_id)
      end
      cls = rawget(cls, '_base')
    end
  end
  -- Collection types
  -- Coerce tuples to lists
  if type(value) == 'table' and not rawequal(value, Types.none) and typ:is_a(Types.ListType) then
    local result = typ.lua_type()
    for _, x in ipairs(value) do
      result:append(self:coerce_to(x, typ.value_type))
    end
    return result
  end
  -- Coerce lists (with appropriate number of elements) to tuples
  if type(value) == 'table' and not rawequal(value, Types.none) and typ:is_a(Types.TupleType) and
     #(value) == #(typ.value_types) then
    local result = typ.lua_type()
    for i, x in ipairs(value) do
      result:append(self:coerce_to(x, typ.value_types[i]))
    end
    return result
  end
  -- Coerce lists (with one element per field) to structs, taking their elements as the
  -- fields in order
  if type(value) == 'table' and not rawequal(value, Types.none) and typ:is_a(Types.StructType) and
     #(value) == #(typ.field_types) then
    local values = {}
    for i, x in ipairs(value) do
      values[i] = self:coerce_to(x, typ.field_types[i])
    end
    return typ.lua_type(utils.unpack(values))
  end
  error('Failed to coerce value ' .. tostring(value) .. ' of type ' .. type(value) .. ' to type ' .. tostring(typ))
end

local function _create_class_type(service_name, class_name)
  local cls = class(Types.RemoteObject)
  cls['_service_name'] = service_name
  cls['_class_name'] = class_name
  return cls
end

Types.RemoteEnum = class()

function Types.RemoteEnum:_init(value)
  self.value = value
end

-- The decoder makes a new instance for each value, so values compare by enumeration and number.
-- Either operand may be a value of another kind, as for a structure.
function Types.RemoteEnum:__eq(other)
  if not (Types.RemoteEnum:class_of(self) and Types.RemoteEnum:class_of(other)) then
    return false
  end
  return getmetatable(self) == getmetatable(other) and self.value == other.value
end

--- A value of a flags enumeration: a combination of the values the enumeration declares.
Types.RemoteFlags = class(Types.RemoteEnum)

--- The combination of this value and another.
function Types.RemoteFlags:union(other)
  return self._class(compat.bor(self.value, other.value))
end

--- The flags this value shares with another.
function Types.RemoteFlags:intersection(other)
  return self._class(compat.band(self.value, other.value))
end

--- This value with the flags of another removed.
function Types.RemoteFlags:difference(other)
  return self._class(compat.bandnot(self.value, other.value))
end

--- Whether this value holds every flag of another.
function Types.RemoteFlags:contains(other)
  return compat.band(self.value, other.value) == other.value
end

local function _create_struct_type(service_name, struct_name, field_names)
  local cls = class(Types.RemoteStruct)
  cls['_service_name'] = service_name
  cls['_struct_name'] = struct_name
  cls['_field_names'] = field_names
  return cls
end

-- A deprecated value is left out of the class table, so that reading it reaches __index
local function _create_enum_type(_service_name, _class_name, values, flags, deprecated, warn)
  local cls = class(flags and Types.RemoteFlags or Types.RemoteEnum)
  local deprecated_values = {}
  for k, v in pairs(values) do
    if deprecated[k] then
      deprecated_values[k] = cls(v)
    else
      cls[k] = cls(v)
    end
  end
  if next(deprecated_values) ~= nil then
    cls._deprecated_members = deprecated_values
    getmetatable(cls).__index = function(_, k)
      if deprecated_values[k] ~= nil then
        warn(deprecated[k])
      end
      return deprecated_values[k]
    end
  end
  -- A value named after a method, such as union, would hide the method from the values
  if flags then
    cls.__index = function(_, key)
      local member = rawget(cls, key)
      if getmetatable(member) == cls and Types.RemoteFlags[key] ~= nil then
        return Types.RemoteFlags[key]
      end
      return member
    end
  end
  return cls
end

-- A shallow copy of a type object, of the same class as the one it was made from
local function _copy_type(typ)
  local copy = {}
  for name, value in pairs(typ) do
    copy[name] = value
  end
  return setmetatable(copy, getmetatable(typ))
end

Types.TypeBase = class()

function Types.TypeBase:_init(protobuf_type, lua_type, type_string)
  self.protobuf_type = protobuf_type
  -- The type code, which says everything the encoding needs to know about a type, and is read
  -- once for every value encoded or decoded
  self.code = protobuf_type.code
  -- Whether the position a value of this type sits in can hold null
  self.nullable = protobuf_type.nullable
  -- The nullable form of this type, built on demand by _as_nullable
  self._nullable_type = nil
  self.lua_type = lua_type
  self._string = type_string
end

function Types.TypeBase:__tostring()
  return '<type: ' .. self._string .. '>'
end

--- This type at a position that can hold null.
--
-- A copy of this type, so that the two share a lua type and a class has one metatable however
-- the position that holds it is declared.
function Types.TypeBase:_as_nullable()
  if self.nullable then
    return self
  end
  if self._nullable_type == nil then
    local typ = _copy_type(self)
    typ.protobuf_type = _nullable_protobuf_type(self.protobuf_type, true)
    typ.nullable = true
    typ._string = self._string .. '?'
    self._nullable_type = typ
  end
  return self._nullable_type
end

Types.ValueType = class(Types.TypeBase)

function Types.ValueType:_init(protobuf_type)
  if not VALUE_TYPES:get(protobuf_type.code) then
    error('Not a value type', 0)
  end
  self:super(protobuf_type, VALUE_TYPES:get(protobuf_type.code), CODE_TO_STRING:get(protobuf_type.code))
end

-- Record the name of an instance member of a class, which a derived class copies
local function _add_instance_member(cls, name)
  local members = rawget(cls, '_instance_members')
  if members == nil then
    members = {}
    rawset(cls, '_instance_members', members)
  end
  members[#members + 1] = name
end

Types.ClassType = class(Types.TypeBase)

function Types.ClassType:_init(protobuf_type)
  if protobuf_type.code ~= Types.CLASS then
    error('Not a class type', 0)
  end
  if protobuf_type.service == '' then
    error('Class type has no service name', 0)
  end
  if protobuf_type.name == '' then
    error('Class type has no class name', 0)
  end
  self._service_name = protobuf_type.service
  self._class_name = protobuf_type.name
  local typ = _create_class_type(self._service_name, self._class_name)
  local type_string = 'Class(' .. protobuf_type.service .. '.' .. protobuf_type.name .. ')'
  self:super(protobuf_type, typ, type_string)
end

--- Derive the class from a base class, once both have their members. The class copies the
--- instance members of its base, as Penlight copies the members of a base class when it creates
--- a class, so a member added to the base later is not copied. A deprecated class wraps each
--- copy so that it warns. A class below it copies the member the wrapper wraps, so that only the
--- deprecated class warns.
function Types.ClassType:set_base(base)
  local cls, base_cls = self.lua_type, base.lua_type
  rawset(cls, '_base', base_cls)
  local wrappers = rawget(cls, '_inherited_wrappers') or {}
  local base_unwrapped = rawget(base_cls, '_inherited_unwrapped') or {}
  local unwrapped = {}
  for _, name in ipairs(rawget(base_cls, '_instance_members') or {}) do
    if rawget(cls, name) == nil then
      local member = base_unwrapped[name] or base_cls[name]
      if wrappers[name] ~= nil then
        unwrapped[name] = member
        member = wrappers[name](member)
      end
      rawset(cls, name, member)
      _add_instance_member(cls, name)
    end
  end
  rawset(cls, '_inherited_unwrapped', unwrapped)
end

--- The class type with the given ids, among the classes of the connection that registered this
--- class type, or nil
function Types.ClassType:class_by_id(service_id, class_id)
  return self._classes_by_id and self._classes_by_id[_class_key(service_id, class_id)]
end

Types.EnumerationType = class(Types.TypeBase)

function Types.EnumerationType:_init(protobuf_type)
  if protobuf_type.code ~= Types.ENUMERATION then
    error('Not an enumeration type', 0)
  end
  if protobuf_type.service == '' then
    error('Enumeration type has no service name', 0)
  end
  if protobuf_type.name == '' then
    error('Enumeration type has no class name', 0)
  end
  self._service_name = protobuf_type.service
  self._class_name = protobuf_type.name
  local type_string = 'Enum(' .. protobuf_type.service .. '.' .. protobuf_type.name .. ')'
  self:super(protobuf_type, nil, type_string)
end

--- Set the values of the enumeration. Reading a value in deprecated calls warn with the message
--- it maps to.
function Types.EnumerationType:set_values(values, flags, deprecated, warn)
  self.lua_type = _create_enum_type(
    self._service_name, self._class_name, values, flags, deprecated or {}, warn)
  if self._nullable_type ~= nil then
    self._nullable_type.lua_type = self.lua_type
  end
end

Types.StructType = class(Types.TypeBase)

function Types.StructType:_init(protobuf_type)
  if protobuf_type.code ~= Types.STRUCT then
    error('Not a struct type', 0)
  end
  if protobuf_type.service == '' then
    error('Struct type has no service name', 0)
  end
  if protobuf_type.name == '' then
    error('Struct type has no struct name', 0)
  end
  self._service_name = protobuf_type.service
  self._struct_name = protobuf_type.name
  -- The names and types of the fields, in the order their values are encoded in. Empty until
  -- set_fields is called, as the field list is not carried by the type itself
  self.field_names = List{}
  self.field_types = List{}
  local type_string = 'Struct(' .. protobuf_type.service .. '.' .. protobuf_type.name .. ')'
  self:super(protobuf_type, nil, type_string)
end

--- Set the fields of the structure, as a list of {name, type} pairs in the order the structure
--- declares them. The nullable form of the structure takes the same fields and the same
--- metatable, so a structure value is one lua type however the position that holds it is
--- declared.
function Types.StructType:set_fields(fields, lua_type)
  self.field_names = List{}
  self.field_types = List{}
  for _, field in ipairs(fields) do
    self.field_names:append(field[1])
    self.field_types:append(field[2])
  end
  if lua_type == nil then
    lua_type = _create_struct_type(self._service_name, self._struct_name, self.field_names)
  end
  self.lua_type = lua_type
  if self._nullable_type ~= nil then
    self._nullable_type:set_fields(fields, lua_type)
  end
end

Types.TupleType = class(Types.TypeBase)

function Types.TupleType:_init(protobuf_type, types)
  if protobuf_type.code ~= Types.TUPLE then
    error('Not a tuple type', 0)
  end
  if #(protobuf_type.types) == 0 then
    error('Wrong number of sub-types for tuple type', 0)
  end
  self.value_types = List{}
  local parts = List{}
  for _, subtype in ipairs(protobuf_type.types) do
    local value_type = types:as_type(subtype)
    self.value_types:append(value_type)
    parts:append(value_type._string)
  end
  local type_string = 'Tuple(' .. stringx.join(',', parts) .. ')'
  self:super(protobuf_type, List, type_string)
end

Types.ListType = class(Types.TypeBase)

function Types.ListType:_init(protobuf_type, types)
  if protobuf_type.code ~= Types.LIST then
    error('Not a list type', 0)
  end
  if #(protobuf_type.types) ~= 1 then
    error('Wrong number of sub-types for list type', 0)
  end
  self.value_type = types:as_type(protobuf_type.types[1])
  local type_string = 'List(' .. self.value_type._string .. ')'
  self:super(protobuf_type, List, type_string)
end

Types.SetType = class(Types.TypeBase)

function Types.SetType:_init(protobuf_type, types)
  if protobuf_type.code ~= Types.SET then
    error('Not a set type', 0)
  end
  if #(protobuf_type.types) ~= 1 then
    error('Wrong number of sub-types for set type', 0)
  end
  self.value_type = types:as_type(protobuf_type.types[1])
  local type_string = 'Set(' .. self.value_type._string .. ')'
  self:super(protobuf_type, Set, type_string)
end

Types.DictionaryType = class(Types.TypeBase)

function Types.DictionaryType:_init(protobuf_type, types)
  if protobuf_type.code ~= Types.DICTIONARY then
    error('Not a dictionary type', 0)
  end
  if #(protobuf_type.types) ~= 2 then
    error('Wrong number of sub-types for dictionary type', 0)
  end
  self.key_type = types:as_type(protobuf_type.types[1])
  self.value_type = types:as_type(protobuf_type.types[2])
  local type_string = 'Dict(' .. self.key_type._string .. ',' .. self.value_type._string .. ')'
  self:super(protobuf_type, Map, type_string)
end

-- A stream, or an event, which is the uint64 id of its stream
Types.StreamType = class(Types.TypeBase)

function Types.StreamType:_init(protobuf_type)
  if protobuf_type.code ~= Types.STREAM and protobuf_type.code ~= Types.EVENT then
    error('Not a stream type', 0)
  end
  self:super(protobuf_type, 'number', CODE_TO_STRING:get(protobuf_type.code))
end

Types.MessageType = class(Types.TypeBase)

function Types.MessageType:_init(protobuf_type)
  if not MESSAGE_TYPES:get(protobuf_type.code) then
    error('Not a message type', 0)
  end
  -- A message is a table, of the named type in the krpc.schema package
  self.message_type = MESSAGE_TYPES:get(protobuf_type.code)
  self:super(protobuf_type, 'table', CODE_TO_STRING:get(protobuf_type.code))
end

--- A call, carried as a ProcedureCall message. The client passes it as a krpc.Procedure that
--- holds the message.
Types.CallType = class(Types.MessageType)

function Types.CallType:_init(protobuf_type)
  self:super(protobuf_type)
  self.lua_type = calls.Procedure
end

--- Whether a type object can be built for the given protocol buffer type. It cannot when the
--- type, or one it contains, has a type code this client does not know about.
function Types.is_a_known_type(protobuf_type)
  if not KNOWN_TYPE_CODES[protobuf_type.code] then
    return false
  end
  for _, typ in ipairs(protobuf_type.types) do
    if not Types.is_a_known_type(typ) then
      return false
    end
  end
  return true
end

--- Raise an error if the given type, or a type it contains, is a structure whose definition
--- was skipped and whose fields are therefore not known. Whatever names such a type cannot be
--- encoded or decoded, and is skipped in turn. seen holds the structures already checked, as a
--- structure can hold itself.
function Types.check_type_is_known(typ, seen)
  seen = seen or {}
  if typ:is_a(Types.StructType) then
    if typ.lua_type == nil then
      error(Types.UNKNOWN_TYPE_ERROR .. ': the definition of the struct ' ..
            typ._service_name .. '.' .. typ._struct_name .. ' was skipped')
    end
    if seen[typ] then
      return
    end
    seen[typ] = true
    for _, field_type in ipairs(typ.field_types) do
      Types.check_type_is_known(field_type, seen)
    end
  elseif typ:is_a(Types.TupleType) then
    for _, value_type in ipairs(typ.value_types) do
      Types.check_type_is_known(value_type, seen)
    end
  elseif typ:is_a(Types.ListType) or typ:is_a(Types.SetType) then
    Types.check_type_is_known(typ.value_type, seen)
  elseif typ:is_a(Types.DictionaryType) then
    Types.check_type_is_known(typ.key_type, seen)
    Types.check_type_is_known(typ.value_type, seen)
  end
end

--- Write a warning to standard error
function Types.warn(message)
  io.stderr:write(message .. '\n')
end

--- Warn of the use of a deprecated member, once per member on a connection
function Types:warn_deprecated(message)
  if not self._warned_deprecated[message] then
    self._warned_deprecated[message] = true
    Types.warn(message)
  end
end

Types.DynamicType = class(class.properties)

--- Add a method
function Types.DynamicType:_add_method(name, func)
  self[name] = func
  _add_instance_member(self, name)
  return self[name]
end

--- Add a static method
function Types.DynamicType:_add_static_method(name, func)
  self[name] = func
  return self[name]
end

--- Add a property
function Types.DynamicType:_add_property(name, getter, setter)
  if (not getter) and (not setter) then
    error('Either getter or setter must be provided')
  end
  if getter then
    self['get_' .. name] = getter
    _add_instance_member(self, 'get_' .. name)
  end
  if setter then
    self['set_' .. name] = setter
    _add_instance_member(self, 'set_' .. name)
  end
end

Types.RemoteStruct = class()

--- A structure value, built from the values of its fields in the order the structure
--- declares them
function Types.RemoteStruct:_init(...)
  local values = {...}
  for i, name in ipairs(self._field_names) do
    self[name] = values[i]
  end
end

-- From Lua 5.3 on, the comparison calls the metamethod of either operand, so either may be a
-- value of another kind
function Types.RemoteStruct:__eq(other)
  if not (Types.RemoteStruct:class_of(self) and Types.RemoteStruct:class_of(other)) then
    return false
  end
  for _, name in ipairs(self._field_names) do
    if self[name] ~= other[name] then
      return false
    end
  end
  return true
end

--- Ordered by the fields in turn, which is how a tuple of the same values would be ordered
--- if Lua ordered tables. A field whose type Lua does not order, such as a collection or an
--- enumeration value, raises when the two values differ. Two values that are unequal but
--- order neither way, as two NaNs are, move on to the next field.
function Types.RemoteStruct:__lt(other)
  for _, name in ipairs(self._field_names) do
    if self[name] ~= other[name] then
      if self[name] < other[name] then
        return true
      end
      if other[name] < self[name] then
        return false
      end
    end
  end
  return false
end

function Types.RemoteStruct:__le(other)
  -- Both sides are structures, which compare with __lt
  return not (other < self) -- luacheck: ignore 581
end

function Types.RemoteStruct:__tostring()
  local parts = {}
  for i, name in ipairs(self._field_names) do
    parts[i] = name .. ' = ' .. tostring(self[name])
  end
  return self._struct_name .. '{' .. stringx.join(', ', parts) .. '}'
end

Types.RemoteObject = class(Types.DynamicType)

function Types.RemoteObject:_init(object_id)
  self._object_id = object_id
end

-- Either operand may be a value of another kind, as for a structure
function Types.RemoteObject:__eq(other)
  if not (Types.RemoteObject:class_of(self) and Types.RemoteObject:class_of(other)) then
    return false
  end
  return self._object_id == other._object_id
end

-- Ordered by id, compared as unsigned, as an id past 2^63 - 1 is a negative Lua integer
local _unsigned_less = compat.ult

function Types.RemoteObject:__lt(other)
  return _unsigned_less(self._object_id, other._object_id)
end

function Types.RemoteObject:__le(other)
  return not _unsigned_less(other._object_id, self._object_id)
end

function Types.RemoteObject:__tostring()
  return string.format('<%s.%s remote object #%d>', self._service_name, self._class_name, self._object_id)
end

-- The value a null takes in lua, where nil in a table leaves a hole rather than an entry.
-- It stands for a null at any position, and is not an instance of any class
local None = class()

function None:__tostring()
  return 'none'
end

Types.none = None()

return Types
