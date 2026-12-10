local class = require 'pl.class'
local stringx = require 'pl.stringx'
local bind1 = require 'pl.func'.bind1
local List = require 'pl.List'
local Set = require 'pl.Set'
local compat = require 'pl.compat'
local Types = require 'krpc.types'

local service = {}

-- The service and procedure each function a service or class is built with calls, the number of
-- leading parameters it does not send, and the warning for a deprecated one, by function.
-- Connection:get_call reads it. The keys are weak
-- and the values hold no types, as Lua 5.1 and LuaJIT have no ephemeron tables.
service.procedures = setmetatable({}, { __mode = 'k' })

-- Lower case the ASCII letters in a string. string.lower goes through the C
-- library and so follows LC_CTYPE, which in Turkish locales maps I onto a
-- dotless i. These names have to match the identifiers the server sends
-- exactly, so the fold must not depend on the locale.
local function ascii_lower(str)
  return (str:gsub('[A-Z]', function(char)
    return string.char(string.byte(char) + 32)
  end))
end

-- The words of a name, by the rules on the client design page
local COMPOUND_WORDS = { 'UInt', 'ULong', 'SInt', 'FoV' }

local function is_upper(name, i)
  return name:sub(i, i):match('^[A-Z]$') ~= nil
end

local function is_lower(name, i)
  return name:sub(i, i):match('^[a-z]$') ~= nil
end

-- The index past the run of characters matching a pattern from i
local function skip(name, i, pattern)
  local _, last = name:find('^' .. pattern .. '*', i)
  return last + 1
end

-- The index past the acronym at i, or nil if there is none
local function acronym(name, i)
  local stop = skip(name, i, '[A-Z]')
  if stop > i and not is_lower(name, stop) then
    return stop
  end
  if stop > i + 1 then
    return stop - 1
  end
  return nil
end

-- The index past the digits at i and the lower case letters after them, which the word before takes
local function word_digits(name, i)
  local stop = skip(name, i, '[0-9]')
  if stop > i and acronym(name, stop) == nil then
    return skip(name, stop, '[a-z]')
  end
  return i
end

-- The index past the word at i, which is not past the end of the name
local function word_end(name, i)
  for _, word in ipairs(COMPOUND_WORDS) do
    if name:sub(i, i + #word - 1) == word and not is_lower(name, i + #word) then
      return word_digits(name, i + #word)
    end
  end
  local capitals = skip(name, i, '[A-Z]')
  if capitals > i + 1 and name:sub(capitals, capitals) == 's' and not is_lower(name, capitals + 1) then
    return word_digits(name, capitals + 1)
  end
  local stop = acronym(name, i)
  if stop then
    return word_digits(name, stop)
  end
  stop = skip(name, is_upper(name, i) and i + 1 or i, '[a-z]')
  if stop > i + 1 or (stop > i and not is_upper(name, i)) then
    return word_digits(name, stop)
  end
  stop = skip(name, i, '[0-9]')
  if stop > i then
    return acronym(name, stop) or skip(name, stop, '[a-z]')
  end
  return i + 1
end

-- The words of a name with no underscore, e.g. UInt64ToString -> UInt64, To, String
local function split_words(name)
  local words = {}
  local i = 1
  while i <= #name do
    local stop = word_end(name, i)
    table.insert(words, name:sub(i, stop - 1))
    i = stop
  end
  return words
end

--- Convert a name to snake case, e.g. GetServices -> get_services
function service.to_snake_case(name)
  local parts = {}
  for part in (name .. '_'):gmatch('([^_]*)_') do
    table.insert(parts, ascii_lower(table.concat(split_words(part), '_')))
  end
  return table.concat(parts, '__')
end

local KEYWORDS = Set{
  'and', 'break', 'do', 'else', 'elseif', 'end', 'false', 'for', 'function', 'if', 'in',
  'local', 'nil', 'not', 'or', 'repeat', 'return', 'then', 'true', 'until', 'while', 'goto'
}

-- The methods of a Penlight class that the library calls, which a member of the same name
-- would replace on the class
local RESERVED_MEMBER_NAMES = Set{'class_of', 'is_a'}

--- The name of a member of a service, class or enumeration
function service.member_name(name)
  name = service.to_snake_case(name)
  if RESERVED_MEMBER_NAMES[name] then
    name = name .. '_'
  end
  return name
end

-- Given a list of parameter names, append underscores to reserved keywords
-- without causing parameter names to clash
local function update_param_names(names)
  local newnames = List{}
  for name in names:iter() do
    if KEYWORDS[name] then
      name = name .. '_'
    end
    while Set(names)[name] do
      name = name .. '_'
    end
    newnames:append(name)
  end
  return newnames
end

local function _construct_func(svc, procedure_name, prefix_param_names, param_names,
                               param_types, param_required, return_type)
  local invoke, service_name = svc._invoke, svc._name
  prefix_param_names = prefix_param_names or List{}
  param_names = param_names or List{}
  param_types = param_types or List{}
  prefix_param_names = update_param_names(prefix_param_names)
  param_names = update_param_names(param_names)
  local body =
    'return invoke(' ..
    stringx.join(
      ',',
      {'service_name',
       'procedure_name',
       '{'..stringx.join(',', param_names)..'}',
       'param_types',
       'return_type',
       'param_required'
      }) ..
    ')'
  local func = 'return function (' .. stringx.join(',', prefix_param_names..param_names) .. ') ' .. body .. ' end'
  local wrapper =
    'return function (invoke,service_name,procedure_name,param_types,return_type,param_required) ' .. func .. ' end'
  local callable = assert(compat.load(wrapper, '_construct_func('..service_name..','..procedure_name..')'))()
  local result = callable(invoke,service_name,procedure_name,param_types,return_type,param_required)
  service.procedures[result] = {
    service = service_name, procedure = procedure_name, skip = #prefix_param_names
  }
  svc._connection._procedure_parameters[service_name .. '.' .. procedure_name] = {
    types = param_types, required = param_required
  }
  return result
end

--- The members of a service and of its classes, from one walk of the service's groups. Each
--- entry holds ``cls`` (nil for a member of the service), ``kind`` and ``definition``. The
--- passes that build the services at connect each read this list.
function service.members(svc)
  local members = {}
  local function add(cls, kind, group)
    for _, definition in ipairs(group or {}) do
      members[#members + 1] = { cls = cls, kind = kind, definition = definition }
    end
  end
  add(nil, 'procedure', svc.procedures)
  add(nil, 'property', svc.properties)
  for _, cls in ipairs(svc.classes) do
    add(cls, 'method', cls.methods)
    add(cls, 'static_method', cls.static_methods)
    add(cls, 'property', cls.properties)
  end
  return members
end

-- Whether a member is called on an object of its class
local function _is_instance(member)
  return member.cls ~= nil and member.kind ~= 'static_method'
end

-- The procedure of a method, or the accessors of a property
local function _procedures(member)
  local definition = member.definition
  if member.kind ~= 'property' then
    return { definition }
  end
  local result = {}
  result[#result + 1] = definition.getter
  result[#result + 1] = definition.setter
  return result
end

--- Flatten a deprecation reason to plain text. The reason may hold the see-cref markup of
--- documentation strings. A reference becomes a dotted name, with the prefix of the current
--- service dropped and a member's name in snake case.
local function _parse_deprecation_reason(reason, service_name)
  local function cref(kind, name)
    if name:sub(1, #service_name + 1) == service_name .. '.' then
      name = name:sub(#service_name + 2)
    end
    if kind == 'M' then
      local path, member = name:match('^(.*%.)([^.]*)$')
      return (path or '') .. service.member_name(member or name)
    end
    return name
  end
  reason = reason:gsub('<see cref=[\'"](%u):([^\'"]*)[\'"]%s*/>', cref)
  return (reason:gsub('<[^>]*>', ''))
end

--- The text of the warning for a use of a deprecated member
function service.deprecation_warning(member, service_name, qualified_name)
  local reason = _parse_deprecation_reason(member.deprecated_reason or '', service_name)
  if reason == '' then
    return qualified_name .. ' is deprecated'
  end
  return qualified_name .. ' is deprecated: ' .. reason
end

--- Deprecate each member of a deprecated service, class, enumeration or structure. A member
--- with no reason of its own takes the reason of its container.
function service.inherit_deprecation(svc, members)
  local function inherit(member, container)
    if container.deprecated then
      member.deprecated = true
      if (member.deprecated_reason or '') == '' then
        member.deprecated_reason = container.deprecated_reason
      end
    end
  end
  -- A class's reason comes before its service's
  for _,member in ipairs(members) do
    for _,procedure in ipairs(_procedures(member)) do
      if member.cls ~= nil then
        inherit(procedure, member.cls)
      end
      inherit(procedure, svc)
    end
  end
  for _,group in ipairs{svc.classes, svc.enumerations, svc.structs, svc.exceptions} do
    for _,definition in ipairs(group) do
      inherit(definition, svc)
    end
  end
  for _,enum in ipairs(svc.enumerations) do
    for _,value in ipairs(enum.values) do
      inherit(value, enum)
    end
  end
  for _,struct in ipairs(svc.structs) do
    for _,field in ipairs(struct.fields) do
      inherit(field, struct)
    end
  end
end

local RemoteService = class(Types.DynamicType)

--- Whether a value is the service of the given name, from any connection
function service.is_service(value, name)
  return RemoteService:class_of(value) and value._name == name
end

--- A function that warns of the use of a member, if it is deprecated, then calls the given one
function RemoteService:_deprecating(member, qualified_name, func)
  if not member.deprecated then
    return func
  end
  local types = self._connection._types
  local message = service.deprecation_warning(member, self._name, self._name .. '.' .. qualified_name)
  local deprecating = function(...)
    types:warn_deprecated(message)
    return func(...)
  end
  -- So that get_call accepts the wrapper, and warns as the wrapper does
  local info = {}
  for k, v in pairs(service.procedures[func]) do
    info[k] = v
  end
  info.deprecation = message
  -- The function it wraps, which the wrapper of a deprecated derived class wraps in its place
  info.wrapped = info.wrapped or func
  service.procedures[deprecating] = info
  return deprecating
end

--- Add a class, enumeration or structure type. A deprecated type is left out of the service's
--- class table, so that reading it reaches __index, set up by create_service
function RemoteService:_add_service_type(member, lua_type)
  if member.deprecated then
    self._deprecated_members[member.name] = {
      value = lua_type,
      message = service.deprecation_warning(member, self._name, self._name .. '.' .. member.name)
    }
  else
    self[member.name] = lua_type
  end
end

--- The type of a parameter, return value or property. Raises an error before anything is
--- built from the type, so that a member naming a structure whose definition was skipped is
--- skipped along with it.
function RemoteService:_known_type(protobuf_type)
  local typ = self._connection._types:as_type(protobuf_type)
  Types.check_type_is_known(typ)
  return typ
end

--- The names, types and whether required of the parameters a call of a method takes, and its
--- return type. A class member takes the instance first.
function RemoteService:_parse_procedure(method, instance)
  local param_names = List{}
  local param_types = List{}
  local param_required = List{}
  if instance ~= nil then
    param_names:append('this')
    param_types:append(self:_known_type(instance))
    param_required:append(true)
  end
  for _, param in ipairs(method.parameters or {}) do
    param_names:append(service.to_snake_case(param.name))
    param_types:append(self:_known_type(param.type))
    param_required:append(not param.has_default_value)
  end
  local return_type = nil
  if method.return_type ~= nil then
    return_type = self:_known_type(method.return_type)
  end
  return param_names, param_types, param_required, return_type
end

--- Register the types that a service defines in the given type registry
function service.register_definitions(types, svc)
  for _,cls in ipairs(svc.classes) do
    types:register_class_id(svc.id, cls.id, types:class_type(svc.name, cls.name))
  end
  for _,enum in ipairs(svc.enumerations) do
    local values = {}
    local deprecated = {}
    for _,value in ipairs(enum.values) do
      local name = service.member_name(value.name)
      values[name] = value.value
      if value.deprecated then
        deprecated[name] = service.deprecation_warning(value, svc.name, svc.name .. '.' .. enum.name .. '.' .. name)
      end
    end
    types:enumeration_type(svc.name, enum.name):set_values(values, enum.flags, deprecated, function(message)
      types:warn_deprecated(message)
    end)
  end
  local structs = {}
  for _,struct in ipairs(svc.structs) do
    if structs[struct.name] then
      error('The structure ' .. svc.name .. '.' .. struct.name .. ' is defined twice', 0)
    end
    structs[struct.name] = true
    -- A structure whose fields cannot all be resolved is left without any, so that whatever
    -- names it is skipped and the service still builds
    local known = true
    for _,field in ipairs(struct.fields) do
      known = known and Types.is_a_known_type(field.type)
    end
    if known then
      local fields = {}
      for i,field in ipairs(struct.fields) do
        fields[i] = { service.to_snake_case(field.name), types:as_type(field.type) }
      end
      types:struct_type(svc.name, struct.name):set_fields(fields)
    else
      io.stderr:write('Skipping the struct ' .. svc.name .. '.' .. struct.name .. ', as the ' ..
                      'type of one of its fields is not a type this client knows about\n')
    end
  end
end

-- The types a service defines are registered from its definitions, before any service is
-- created, so the following two take the types they were registered as and make them members
-- of the service

--- Add a class type
function RemoteService:_add_service_class(cls)
  self:_add_service_type(cls, self._connection._types:class_type(self._name, cls.name).lua_type)
end

--- Add an enumeration type
function RemoteService:_add_service_enumeration(enum)
  self:_add_service_type(enum, self._connection._types:enumeration_type(self._name, enum.name).lua_type)
end

--- Add a structure type
function RemoteService:_add_service_struct(struct)
  self:_add_service_type(struct, self._connection._types:struct_type(self._name, struct.name).lua_type)
end

--- Add a procedure
function RemoteService:_add_service_procedure(method)
  local param_names, param_types, param_required, return_type = self:_parse_procedure(method)
  local func = _construct_func(self, method.procedure, List{}, param_names, param_types, param_required, return_type)
  local name = service.member_name(method.name)
  return self:_add_static_method(name, self:_deprecating(method, name, func))
end

function RemoteService:_add_service_property(prop)
  local name = service.member_name(prop.name)
  local value_type = self:_known_type(prop.type)
  local getter, setter
  if prop.getter ~= nil then
    getter = self:_deprecating(prop.getter, name,
      _construct_func(self, prop.getter.procedure, List{'self'}, nil, nil, nil, value_type))
  end
  if prop.setter ~= nil then
    setter = self:_deprecating(prop.setter, name,
      _construct_func(self, prop.setter.procedure, List{'self'}, List{'value'}, List{value_type}, List{true}, nil))
  end
  return self:_add_property(name, getter, setter)
end

--- Add a method to a class
function RemoteService:_add_service_class_method(class_name, method, instance)
  local class_cls = self._connection._types:class_type(self._name, class_name).lua_type
  local param_names, param_types, param_required, return_type = self:_parse_procedure(method, instance)
  local func = _construct_func(self, method.procedure, nil, param_names, param_types, param_required, return_type)
  local name = service.member_name(method.name)
  class_cls:_add_method(name, self:_deprecating(method, class_name .. '.' .. name, func))
end

--- Add a static method to a class
function RemoteService:_add_service_class_static_method(class_name, method)
  local class_cls = self._connection._types:class_type(self._name, class_name).lua_type
  local param_names, param_types, param_required, return_type = self:_parse_procedure(method)
  local func = _construct_func(self, method.procedure, nil, param_names, param_types, param_required, return_type)
  local name = service.member_name(method.name)
  class_cls:_add_static_method(name, self:_deprecating(method, class_name .. '.' .. name, func))
end

--- Add a property to a class
function RemoteService:_add_service_class_property(class_name, prop, instance)
  local class_cls = self._connection._types:class_type(self._name, class_name).lua_type
  local name = service.member_name(prop.name)
  local qualified_name = class_name .. '.' .. name
  local instance_type = self:_known_type(instance)
  local value_type = self:_known_type(prop.type)
  local getter, setter
  if prop.getter ~= nil then
    getter = self:_deprecating(prop.getter, qualified_name,
      _construct_func(self, prop.getter.procedure, nil, List{'this'}, List{instance_type}, List{true}, value_type))
  end
  if prop.setter ~= nil then
    setter = self:_deprecating(prop.setter, qualified_name,
      _construct_func(self, prop.setter.procedure, nil, List{'this', 'value'}, List{instance_type, value_type},
                      List{true, true}, nil))
  end
  return class_cls:_add_property(name, getter, setter)
end

--- Warn of a use of an instance member that a deprecated class inherits. The class copies the
--- member from its base, wrapped by the function this records. The member is the member's name,
--- the name is the name of its function in the class, and the procedure is its method or property
--- accessor.
function RemoteService:_deprecate_inherited(class_name, member, name, procedure)
  local class_cls = self._connection._types:class_type(self._name, class_name).lua_type
  local wrappers = rawget(class_cls, '_inherited_wrappers')
  if wrappers == nil then
    wrappers = {}
    rawset(class_cls, '_inherited_wrappers', wrappers)
  end
  wrappers[name] = function(func)
    -- A member of a deprecated base warns once, as a member of this class
    local info = service.procedures[func]
    return self:_deprecating(procedure, class_name .. '.' .. member, info and info.wrapped or func)
  end
end

--- Run one step of building a service, skipping it with a warning if it names a type this
--- client does not know about, so that the service is still created. A definition from a
--- newer server carries such a type where a member has been added from a later version of
--- the protocol.
local function _skipping_unknown_types(what, build)
  local ok, err = pcall(build)
  if not ok then
    if type(err) ~= 'string' or not err:find(Types.UNKNOWN_TYPE_ERROR, 1, true) then
      error(err, 0)
    end
    io.stderr:write('Skipping ' .. what .. ': ' .. tostring(err) .. '\n')
  end
end

--- The classes of the services and their bases, from the members of each service by service
--- name. A base that no service defines is left out. A class that derives from itself raises an
--- error.
function service.class_hierarchy(services, service_members)
  local defined = {}
  -- The names of the instance members of each class
  local members = {}
  for _, svc in ipairs(services) do
    for _, cls in ipairs(svc.classes) do
      defined[svc.name .. '.' .. cls.name] = true
      members[svc.name .. '.' .. cls.name] = {}
    end
    for _, member in ipairs(service_members[svc.name]) do
      if _is_instance(member) then
        members[svc.name .. '.' .. member.cls.name][member.definition.name] = true
      end
    end
  end
  local bases = {}
  for _, svc in ipairs(services) do
    for _, cls in ipairs(svc.classes) do
      local base = cls.base
      if base ~= nil and defined[base.service .. '.' .. base.name] then
        bases[svc.name .. '.' .. cls.name] = base.service .. '.' .. base.name
      end
    end
  end
  for name in pairs(bases) do
    local seen = { [name] = true }
    local base = bases[name]
    while base ~= nil do
      if seen[base] then
        error('Class ' .. name .. ' derives from itself', 0)
      end
      seen[base] = true
      base = bases[base]
    end
  end
  return { bases = bases, members = members }
end

--- Whether a base of a class declares an instance member of the given name
local function _is_inherited(hierarchy, service_name, class_name, member)
  local base = hierarchy.bases[service_name .. '.' .. class_name]
  while base ~= nil do
    if hierarchy.members[base][member] then
      return true
    end
    base = hierarchy.bases[base]
  end
  return false
end

--- Derive each class from its base, once every service has its members, a base before the
--- classes derived from it
function service.derive_classes(types, hierarchy)
  local done = {}
  local function derive(name)
    if done[name] then
      return
    end
    done[name] = true
    local base = hierarchy.bases[name]
    if base == nil then
      return
    end
    derive(base)
    local service_name, _, class_name = stringx.partition(name, '.')
    local base_service, _, base_class = stringx.partition(base, '.')
    types:class_type(service_name, class_name):set_base(types:class_type(base_service, base_class))
  end
  for name in pairs(hierarchy.bases) do
    derive(name)
  end
end

--- Add a member of a class of a service. An instance member a base class declares is left to
--- the base class, which calls it through its own procedure. A deprecated class warns of a use
--- of a member it inherits. ``instance_type`` gives, for a class, the type of the object an
--- instance member is called on.
local function _add_class_member(svc_cls, svc, member, hierarchy, instance_type)
  local cls, definition, kind = member.cls, member.definition, member.kind
  local function add(build)
    _skipping_unknown_types(svc.name .. '.' .. cls.name .. '.' .. definition.name, build)
  end
  if kind == 'static_method' then
    add(function () svc_cls:_add_service_class_static_method(cls.name, definition) end)
  elseif not _is_inherited(hierarchy, svc.name, cls.name, definition.name) then
    local this = instance_type(cls)
    if kind == 'method' then
      add(function () svc_cls:_add_service_class_method(cls.name, definition, this) end)
    else
      add(function () svc_cls:_add_service_class_property(cls.name, definition, this) end)
    end
  elseif cls.deprecated then
    local name = service.member_name(definition.name)
    if kind == 'method' then
      svc_cls:_deprecate_inherited(cls.name, name, name, definition)
      return
    end
    if definition.getter ~= nil then
      svc_cls:_deprecate_inherited(cls.name, name, 'get_' .. name, definition.getter)
    end
    if definition.setter ~= nil then
      svc_cls:_deprecate_inherited(cls.name, name, 'set_' .. name, definition.setter)
    end
  end
end

--- Create a new service type
function service.create_service(connection, svc, members, hierarchy)
  local cls = class(RemoteService)
  cls._connection = connection
  cls._name = svc.name
  cls._invoke = bind1(connection._invoke, connection)

  -- The deprecated types of the service, which warn when read
  local deprecated_members = {}
  cls._deprecated_members = deprecated_members
  local index = cls.__index
  cls.__index = function(t, key)
    local member = deprecated_members[key]
    if member ~= nil then
      connection._types:warn_deprecated(member.message)
      return member.value
    end
    return index(t, key)
  end

  -- Add class types to svc
  for _,cls2 in ipairs(svc.classes) do
    cls:_add_service_class(cls2)
  end

  -- Add enumeration types to svc
  for _,enum in ipairs(svc.enumerations) do
    cls:_add_service_enumeration(enum)
  end

  -- Add structure types to svc
  for _,struct in ipairs(svc.structs) do
    if connection._types:struct_type(svc.name, struct.name).lua_type ~= nil then
      cls:_add_service_struct(struct)
    end
  end

  -- Add the members. An internal procedure is for client libraries only
  local instance_types = {}
  local function instance_type(cls2)
    if instance_types[cls2.name] == nil then
      instance_types[cls2.name] = {
        code = Types.CLASS, service = svc.name, name = cls2.name, types = {}, nullable = false
      }
    end
    return instance_types[cls2.name]
  end
  for _,member in ipairs(members) do
    local definition = member.definition
    if member.cls ~= nil then
      _add_class_member(cls, svc, member, hierarchy, instance_type)
    elseif member.kind == 'property' then
      _skipping_unknown_types(svc.name .. '.' .. definition.name, function ()
        cls:_add_service_property(definition)
      end)
    elseif not definition.internal then
      _skipping_unknown_types(svc.name .. '.' .. definition.name, function ()
        cls:_add_service_procedure(definition)
      end)
    end
  end

  return cls()
end

--- Create the services of a connection, in the order given. The types of every service are
--- registered before any service is created, as a service's procedures are built from types
--- that any service may define.
function service.create_services(connection, services)
  local members = {}
  for _, svc in ipairs(services) do
    members[svc.name] = service.members(svc)
    service.inherit_deprecation(svc, members[svc.name])
    service.register_definitions(connection._types, svc)
  end
  local hierarchy = service.class_hierarchy(services, members)
  local created = {}
  for i, svc in ipairs(services) do
    created[i] = service.create_service(connection, svc, members[svc.name], hierarchy)
  end
  service.derive_classes(connection._types, hierarchy)
  return created
end

return service
