-- The conformance testee for the Lua client. Reads commands from the conformance driver on
-- standard input, runs them against the client in order, and writes the replies to standard
-- output. See conformance/testee.proto for the protocol.
--
-- Calls go through the service objects the client builds from the server's definitions.

local pb = require 'pb'
local protojson = require 'conformance.protojson'
local List = require 'pl.List'
local Set = require 'pl.Set'
local Map = require 'pl.Map'
local krpc = require 'krpc.init'
local Service = require 'krpc.service'
local Connection = require 'krpc.connection'
local Types = require 'krpc.types'
local encoder = require 'krpc.encoder'
local decoder = require 'krpc.decoder'
local TCPIPTransport = require 'krpc.tcpiptransport'
local LocalTransport = require 'krpc.localtransport'

local member_name = Service.member_name
local service_name = Connection._service_field

assert(pb.load(require 'conformance.testee_schema'))

-- Each message is its JSON form on a line of its own
local function write(message)
  io.stdout:write(protojson.encode('krpc.conformance.Output', message), '\n')
  io.stdout:flush()
end

-- The next command from the driver, or nil at the end of the input
local function read_command()
  local line = io.stdin:read('l')
  if line == nil then
    return nil
  end
  -- A carriage return before the newline, written in text mode
  return protojson.decode('krpc.conformance.Command', (line:gsub('\r$', '')))
end

-- The open connections, by the name the driver gives them, and the one the current command
-- runs on. The default connection has the empty name.
local connections = {}
local conn = nil
-- The objects the testee holds, by handle. Each object a call returns gets a new handle, so two
-- handles can refer to one server object.
local objects = {}
local next_handle = 1

-- An enum, struct or class type of a service
local function service_type(value)
  return conn[service_name(value.service)][value.name]
end

-- A failure the driver reports as a test the language cannot carry out
local function unsupported(message)
  error({ unsupported = message }, 0)
end

-- A Lua integer is a signed 64-bit integer, so a uint64 above the sint64 range reads as negative
local UINT64_LIMIT = 'A Lua integer is signed, so a uint64 above the sint64 range reads as negative'

local function from_value(value)
  local case = value.value
  if case == nil or case == 'null' then
    return Types.none
  end
  if case == 'skipped' then
    return nil
  end
  if case == 'object' then
    if (value.object.handle or 0) == 0 then
      return service_type(value.object)(value.object.id)
    end
    return objects[value.object.handle]
  elseif case == 'enum' then
    local typ = service_type(value.enum)
    if (value.enum.member or '') ~= '' then
      return typ[member_name(value.enum.member)]
    end
    return typ(value.enum.value or 0)
  elseif case == 'list' or case == 'tuple' then
    local result = List{}
    for i, x in ipairs(value[case].items or {}) do
      result[i] = from_value(x)
    end
    return result
  elseif case == 'set' then
    local result = Set{}
    for _, x in ipairs(value.set.items or {}) do
      result[from_value(x)] = true
    end
    return result
  elseif case == 'dictionary' then
    local result = Map{}
    for _, x in ipairs(value.dictionary.entries or {}) do
      result[from_value(x.key)] = from_value(x.value)
    end
    return result
  elseif case == 'struct' then
    local fields = {}
    for i, x in ipairs(value.struct.fields or {}) do
      fields[i] = from_value(x)
    end
    return service_type(value.struct)(table.unpack(fields, 1, #(value.struct.fields or {})))
  elseif case == 'uint64' and value.uint64 < 0 then
    unsupported(UINT64_LIMIT)
  end
  return value[case]
end

local function to_value(value)
  if value == nil or rawequal(value, Types.none) then
    return { null = true }
  end
  local kind = type(value)
  if kind == 'boolean' then
    return { bool = value }
  elseif kind == 'string' then
    -- Bytes are a string too, so a string that is not UTF-8 goes as bytes
    if utf8.len(value) == nil then
      return { bytes = value }
    end
    return { string = value }
  elseif kind == 'number' then
    -- The driver compares numbers by value, whatever their type
    if math.type(value) == 'integer' then
      return { sint64 = value }
    end
    return { double = value }
  elseif kind == 'table' and value._object_id ~= nil then
    local handle = next_handle
    next_handle = next_handle + 1
    objects[handle] = value
    -- The class the client gave the object
    local cls = getmetatable(value)
    return { object = { handle = handle, id = value._object_id,
                        service = rawget(cls, '_service_name'), name = rawget(cls, '_class_name') } }
  elseif Types.RemoteEnum:class_of(value) then
    return { enum = { value = value.value } }
  elseif Types.RemoteStruct:class_of(value) then
    local fields = {}
    for i, name in ipairs(value._field_names) do
      fields[i] = to_value(value[name])
    end
    return { struct = { name = value._struct_name, fields = fields } }
  elseif Set:class_of(value) then
    local items = {}
    for _, x in ipairs(Set.values(value)) do
      items[#items + 1] = to_value(x)
    end
    return { set = { items = items } }
  elseif Map:class_of(value) then
    local entries = {}
    for k, v in pairs(value) do
      entries[#entries + 1] = { key = to_value(k), value = to_value(v) }
    end
    return { dictionary = { entries = entries } }
  elseif List:class_of(value) then
    -- A tuple is a List as well
    local items = {}
    for i, x in ipairs(value) do
      items[i] = to_value(x)
    end
    return { list = { items = items } }
  end
  error('No conformance value for a ' .. kind, 0)
end

-- The public names of an object, including those on the class tables it inherits from, without
-- the class library's own
local CLASS_LIB_MEMBERS = { is_a = true, class_of = true, cast = true, catch = true, lineinfo = true }
local function public_members(obj)
  local members = {}
  local function add(t)
    for k, _ in pairs(t) do
      if type(k) == 'string' and k:sub(1, 1) ~= '_' and not CLASS_LIB_MEMBERS[k] then
        members[k] = true
      end
    end
    -- A deprecated member is left out of the class table, so that reading it warns
    for k, _ in pairs(rawget(t, '_deprecated_members') or {}) do
      members[k] = true
    end
  end
  add(obj)
  local cls = getmetatable(obj)
  if rawget(obj, '_init') ~= nil then
    cls = obj
  end
  while type(cls) == 'table' do
    add(cls)
    cls = rawget(cls, '_base')
  end
  return members
end

-- The comma separated codec type names in a list of them, which may nest
local function split_codec_types(names)
  local result = {}
  local depth = 0
  local start = 1
  for i = 1, #names do
    local char = names:sub(i, i)
    if char == '(' then
      depth = depth + 1
    elseif char == ')' then
      depth = depth - 1
    elseif char == ',' and depth == 0 then
      result[#result + 1] = names:sub(start, i - 1)
      start = i + 1
    end
  end
  result[#result + 1] = names:sub(start)
  return result
end

-- The client's type for a codec type name, such as "list(nullable uint32)"
local function codec_type(name)
  local types = conn._types
  if name:sub(1, 9) == 'nullable ' then
    return types:nullable(codec_type(name:sub(10)))
  end
  local kind, rest = name:match('^(%a+)%((.*)%)$')
  if kind ~= nil then
    local items = {}
    for i, x in ipairs(split_codec_types(rest)) do
      items[i] = codec_type(x)
    end
    if kind == 'list' then
      return types:list_type(items[1])
    elseif kind == 'set' then
      return types:set_type(items[1])
    elseif kind == 'dictionary' then
      return types:dictionary_type(items[1], items[2])
    end
    return types:tuple_type(items)
  end
  if name == 'TestClass' then
    return types:class_type('TestService', name)
  elseif name == 'TestEnum' or name == 'TestFlags' then
    return types:enumeration_type('TestService', name)
  elseif name:sub(1, 4) == 'Test' then
    return types:struct_type('TestService', name)
  end
  return types[name .. '_type'](types)
end

local function members(command)
  local names = {}
  if (command.service or '') == '' then
    -- The services are the connection's own public keys, and its deprecated services
    for k, v in pairs(conn) do
      if type(k) == 'string' and k:sub(1, 1) ~= '_' and type(v) == 'table' then
        names[#names + 1] = k
      end
    end
    for k, _ in pairs(conn._deprecated_services) do
      names[#names + 1] = k
    end
  else
    local obj = conn[service_name(command.service)]
    if (command.name or '') ~= '' then
      obj = obj[command.name]
    end
    for k, _ in pairs(public_members(obj)) do
      names[#names + 1] = k
    end
  end
  table.sort(names)
  local items = {}
  for i, name in ipairs(names) do
    items[i] = { string = name }
  end
  return { list = { items = items } }
end

-- The kind, class name or nil, and name of the member a procedure name gives, by the naming
-- convention of procedures. A test can name a member the server has no procedure for, such as
-- a member a class inherits, which the client reaches through its base class.
local function parse_procedure(name)
  local prefix = name:sub(1, 4)
  if prefix == 'get_' or prefix == 'set_' then
    return name:sub(1, 3) .. 'ter', nil, name:sub(5)
  end
  local class_name = name:match('^([^_]*)_')
  if class_name == nil then
    return 'method', nil, name
  end
  local member = name:match('([^_]*)$')
  if name:find('_static_', 1, true) then
    return 'static_method', class_name, member
  elseif name:find('_get_', 1, true) then
    return 'getter', class_name, member
  elseif name:find('_set_', 1, true) then
    return 'setter', class_name, member
  end
  return 'method', class_name, member
end

-- The service of a procedure, or its class
local function owner(command, class_name)
  local svc = conn[service_name(command.service)]
  if svc == nil then
    error('The testee cannot call service ' .. command.service, 0)
  end
  if class_name ~= nil then
    return svc[class_name]
  end
  return svc
end

-- The function the client builds for a procedure, then the arguments to call it with and their
-- number, as an argument can be nil. A property's getter or setter takes the object or the
-- service as its first argument.
local function resolve(command)
  local kind, class_name, name = parse_procedure(command.procedure)
  local member = member_name(name)
  local args = {}
  local count = #(command.arguments or {})
  for i, arg in ipairs(command.arguments or {}) do
    args[i] = from_value(arg)
  end
  if kind == 'static_method' and command.through ~= nil then
    return from_value(command.through)[member], args, count
  end
  -- An instance member is called through its instance, so only the other members need the
  -- service object
  if class_name ~= nil and kind ~= 'static_method' then
    if kind == 'getter' then
      return args[1]['get_' .. member], args, count
    elseif kind == 'setter' then
      return args[1]['set_' .. member], args, count
    end
    return args[1][member], args, count
  end
  local obj = owner(command, class_name)
  if kind == 'getter' then
    return obj['get_' .. member], { obj }, 1
  elseif kind == 'setter' then
    return obj['set_' .. member], { obj, args[1] }, 2
  end
  return obj[member], args, count
end

-- The procedure of a call template, reached through its class or service
local function resolve_template(command)
  local kind, class_name, name = parse_procedure(command.procedure)
  local member = member_name(name)
  local obj = owner(command, class_name)
  if kind == 'getter' then
    return obj['get_' .. member]
  elseif kind == 'setter' then
    return obj['set_' .. member]
  end
  return obj[member]
end

-- Call a procedure, given the name the server gives it
local function invoke(command)
  local func, args, count = resolve(command)
  return func(table.unpack(args, 1, count))
end

-- Use a member of a service: a call of a procedure or the building of its call, or a read of the
-- service, a type or an enumeration value
local function use_member(command)
  if command.invoke ~= nil then
    if command.use == 'call' then
      local func, args, count = resolve(command.invoke)
      conn:get_call(func, table.unpack(args, 1, count))
    elseif command.use == 'template' then
      conn:get_call_template(resolve_template(command.invoke))
    else
      invoke(command.invoke)
    end
    return
  end
  if command.member == '' then
    local _ = conn[service_name(command.service)]
    return
  end
  local type_name, name = command.member:match('^([^.]*)%.?(.*)$')
  local typ = conn[service_name(command.service)][type_name]
  if typ == nil then
    unsupported('The client has no ' .. type_name)
  end
  if name ~= '' then
    if typ._field_names ~= nil then
      unsupported('A field of a structure is a table entry, which cannot warn when read')
    end
    local _ = typ[member_name(name)]
  end
end

-- The warnings a use of a member raises
local function deprecation_signals(command)
  local warn = Types.warn
  -- Reaching a member is not part of its use, and the client warns of each member once
  Types.warn = function() end
  if command.member ~= '' then
    local service = conn[service_name(command.service)]
    local type_name = command.member:match('^([^.]*)%.')
    if type_name ~= nil then
      local _ = service[type_name]
    end
  end
  local signals = {}
  Types.warn = function(message)
    signals[#signals + 1] = { string = message }
  end
  local ok, err = pcall(use_member, command)
  Types.warn = warn
  if not ok then
    error(err, 0)
  end
  return { list = { items = signals } }
end

-- Connecting the default connection closes every connection, and connecting a named one
-- closes only the connection of that name
local function connect(command, connection)
  if connection == '' then
    for _, x in pairs(connections) do
      x:close()
    end
    connections = {}
    objects = {}
  elseif connections[connection] ~= nil then
    connections[connection]:close()
  end
  connections[connection] = nil
  conn = nil
  if command._connect_timeout ~= nil then
    unsupported('No connect timeout')
  end
  local handshake_timeout = nil
  if command._handshake_timeout ~= nil then
    handshake_timeout = command.handshake_timeout
  end
  local name = command.name
  if command.protocol == 'localsocket' then
    conn = krpc.connect_local(name, command.path ~= '' and command.path or nil, handshake_timeout)
  elseif command.protocol == 'tcpip' then
    local address = command.address ~= '' and command.address or nil
    local port = command.port > 0 and command.port or nil
    conn = krpc.connect(name, address, port, handshake_timeout)
  else
    error('Unknown protocol ' .. command.protocol, 0)
  end
  connections[connection] = conn
end

local function connected()
  if conn == nil then
    error('Not connected', 0)
  end
  return conn
end

-- The return type of the procedure an invoke command calls, or nil
local function result_type(command)
  for _, service in ipairs(conn:_get_services()) do
    if service.name == command.service then
      local groups = { { service.procedures, service.properties } }
      for _, cls in ipairs(service.classes or {}) do
        groups[#groups + 1] = { cls.methods, cls.properties }
        groups[#groups + 1] = { cls.static_methods, {} }
      end
      for _, group in ipairs(groups) do
        for _, method in ipairs(group[1] or {}) do
          if method.procedure == command.procedure then
            return method.return_type and conn._types:as_type(method.return_type)
          end
        end
        for _, prop in ipairs(group[2] or {}) do
          if prop.getter ~= nil and prop.getter.procedure == command.procedure then
            return conn._types:as_type(prop.type)
          end
        end
      end
    end
  end
  return nil
end

-- Whether a value is a negative integer, or a list holding one
local function holds_negative_integer(value)
  if math.type(value) == 'integer' then
    return value < 0
  end
  if List:class_of(value) then
    for _, x in ipairs(value) do
      if holds_negative_integer(x) then
        return true
      end
    end
  end
  return false
end

-- Whether a value of a type holds a uint64 that reads as negative, directly or as a list item
local function negative_uint64(value, typ)
  if typ.protobuf_type.code == Types.UINT64 then
    return math.type(value) == 'integer' and value < 0
  end
  if typ:is_a(Types.ListType) and type(value) == 'table' then
    for _, x in ipairs(value) do
      if negative_uint64(x, typ.value_type) then
        return true
      end
    end
  end
  return false
end

local function dispatch(command)
  local case = command.command
  if case == 'connect' then
    connect(command.connect, command.connection or '')
    return {}
  elseif case == 'close' then
    connected():close()
    return {}
  elseif case == 'fail_write' then
    local message = command.fail_write.message
    -- Replaces each transport class's send for one write, which fails as a failed socket
    -- write does. A subclass holds a copy of its base's methods, so each class gets one.
    local classes = { TCPIPTransport, LocalTransport }
    local sends = { TCPIPTransport.send, LocalTransport.send }
    local function fail()
      for i, class in ipairs(classes) do
        class.send = sends[i]
      end
      error('Socket error: ' .. message, 0)
    end
    for _, class in ipairs(classes) do
      class.send = fail
    end
    return {}
  elseif case == 'invoke' then
    connected()
    local result = invoke(command.invoke)
    if result == nil then
      return {}
    end
    -- The types are looked up, at the cost of a call, only for a result that may need them
    if holds_negative_integer(result) then
      local typ = result_type(command.invoke)
      if typ ~= nil and negative_uint64(result, typ) then
        unsupported(UINT64_LIMIT)
      end
    end
    return to_value(result)
  elseif case == 'call' then
    connected()
    local func, args, count = resolve(command.call.invoke)
    return to_value(conn.krpc.Expression.call(conn:get_call(func, table.unpack(args, 1, count))))
  elseif case == 'call_with_arguments' then
    connected()
    local arguments = Map{}
    for position, value in pairs(command.call_with_arguments.arguments or {}) do
      arguments[position] = from_value(value)
    end
    local call
    if command.call_with_arguments.template then
      call = conn:get_call_template(resolve_template(command.call_with_arguments.invoke))
    else
      local func, args, count = resolve(command.call_with_arguments.invoke)
      call = conn:get_call(func, table.unpack(args, 1, count))
    end
    return to_value(conn.krpc.Expression.call_with_arguments(call, arguments))
  elseif case == 'compile_function' then
    connected():compile(from_value(command.compile_function['function']))
    return {}
  elseif case == 'run_function' then
    connected()
    local run_function = command.run_function
    local args = {}
    for i, x in ipairs(run_function.arguments or {}) do
      args[i] = from_value(x)
    end
    local value = conn:run(from_value(run_function['function']),
                           table.unpack(args, 1, #(run_function.arguments or {})))
    local typ = run_function.type or ''
    if value == nil and typ ~= '' and typ:sub(1, 9) ~= 'nullable ' then
      error({ unsupported = 'A Lua value can be nil' })
    end
    -- A tuple is a List, so the type tells it from a list
    local result = to_value(value)
    if typ:sub(1, 6) == 'tuple(' then
      return { tuple = result.list }
    end
    return result
  elseif case == 'hash' then
    -- Lua has no hash of a table's value
    return { null = true }
  elseif case == 'object_id' then
    return { uint64 = krpc.get_object_id(from_value(command.object_id.a)) }
  elseif case == 'encode' then
    connected()
    local typ = codec_type(command.encode.type)
    return { bytes = encoder.encode(from_value(command.encode.value), typ) }
  elseif case == 'decode' then
    connected()
    return to_value(decoder.decode(command.decode.data or '', codec_type(command.decode.type)))
  elseif case == 'members' then
    connected()
    return members(command.members)
  elseif case == 'deprecation_signals' then
    connected()
    return deprecation_signals(command.deprecation_signals)
  elseif case == 'order' then
    local a = from_value(command.order.a)
    local b = from_value(command.order.b)
    local sign = (b < a and 1 or 0) - (a < b and 1 or 0)
    if (a <= b) ~= (sign <= 0) or (a >= b) ~= (sign >= 0) or (a == b) ~= (sign == 0) or
       (a ~= b) ~= (sign ~= 0) then
      error('The comparison operators disagree on the order', 0)
    end
    return { sint32 = sign }
  elseif case == 'compare' then
    return { bool = from_value(command.compare.a) == from_value(command.compare.b) }
  elseif case == 'flags_union' then
    return to_value(from_value(command.flags_union.a):union(from_value(command.flags_union.b)))
  elseif case == 'flags_contains' then
    return { bool = from_value(command.flags_contains.a):contains(from_value(command.flags_contains.b)) }
  elseif case == 'flags_difference' then
    return to_value(
      from_value(command.flags_difference.a):difference(from_value(command.flags_difference.b)))
  end
  error('Unknown command ' .. tostring(case), 0)
end

-- The client's error classes, from the most derived, with their kinds and qualified names
local ERROR_CLASSES = {
  { krpc.ConnectionError, 'CONNECTION', 'krpc.ConnectionError' },
  { krpc.ServerError, 'SERVER', 'krpc.ServerError' },
  { krpc.EncodingError, 'ENCODING', 'krpc.EncodingError' },
  { krpc.RemoteError, nil, 'krpc.RemoteError' },
}

-- The error message for an error the client raised. A string is the language's own error, for
-- an argument or a call the client rejects.
local function to_error(err)
  if type(err) ~= 'table' or not krpc.RemoteError:class_of(err) then
    return { kind = 'ARGUMENT', message = tostring(err) }
  end
  local reply_error = { message = err.message, native_types = {} }
  for _, entry in ipairs(ERROR_CLASSES) do
    local cls, kind, name = entry[1], entry[2], entry[3]
    if cls:class_of(err) then
      table.insert(reply_error.native_types, name)
      reply_error.kind = reply_error.kind or kind
    end
  end
  if err.cause ~= nil then
    reply_error.cause = tostring(err.cause)
  end
  if err.status ~= nil then
    reply_error.status = tostring(err.status)
  end
  if err.reason ~= nil then
    reply_error.reason = tostring(err.reason)
  end
  reply_error.service = err.service
  reply_error.name = err.name
  return reply_error
end

local function run(command)
  conn = connections[command.connection or '']
  local ok, result = pcall(dispatch, command)
  local reply = { id = command.id }
  if ok then
    reply.value = result
  elseif type(result) == 'table' and result.unsupported ~= nil then
    reply.error = { kind = 'UNSUPPORTED', message = result.unsupported }
  else
    reply.error = to_error(result)
  end
  write({ reply = reply })
end

write({ hello = {
  client = 'lua',
  profiles = { 'core', 'error-types', 'dynamic', 'definitions', 'defaults', 'skipped-arguments', 'functions', 'connections',
    'inheritance', 'ordering' },
  protocols = { 'tcpip', 'localsocket' },
} })

while true do
  local command = read_command()
  if command == nil then
    break
  end
  run(command)
end
for _, x in pairs(connections) do
  x:close()
end
