local class = require 'pl.class'
local List = require 'pl.List'
local Types = require 'krpc.types'
local encoder = require 'krpc.encoder'
local decoder = require 'krpc.decoder'
local Service = require 'krpc.service'
local to_snake_case = Service.to_snake_case

local protobuf = require 'krpc.protobuf'
local Transport = require 'krpc.transport'
local errors = require 'krpc.error'
local calls = require 'krpc.call'

local Connection = class()

-- The public members of a connection, which a service of the same name would replace. The
-- Penlight class adds is_a, class_of, cast and catch. A test checks the list against the class
Connection.MEMBERS = {
  'cast', 'catch', 'class_of', 'close', 'compile', 'get_call', 'get_call_template', 'is_a', 'run'
}
local members = {}
for _, name in ipairs(Connection.MEMBERS) do
  members[name] = true
end

--- The field of a connection that holds a service, with a trailing underscore where it is the
--- name of a member of the connection
function Connection._service_field(name)
  name = to_snake_case(name)
  if members[name] then
    name = name .. '_'
  end
  return name
end

function Connection:_init(transport)
  self._types = Types()
  self._transport = transport
  -- The id of the next request, which starts at 1
  self._next_id = 1
  -- The types of each server side function's parameters and value, by object id
  self._function_type_cache = {}
  -- The types of each procedure's parameters, and which have no default, by qualified name
  self._procedure_parameters = {}

  -- Set up the main KRPC service
  local services = self:_get_services()

  -- The exceptions the services define, by qualified name
  self._exceptions = {}
  for _, service in ipairs(services) do
    for _, exception in ipairs(service.exceptions) do
      self._exceptions[service.name .. '.' .. exception.name] = true
    end
  end
  self._deprecated_services = {}
  for i, svc in ipairs(Service.create_services(self, services)) do
    local service = services[i]
    local name = Connection._service_field(service.name)
    if service.deprecated then
      self._deprecated_services[name] = {
        value = svc,
        message = Service.deprecation_warning(service, service.name, service.name)
      }
    else
      self[name] = svc
    end
  end
end

-- A deprecated service is left out of the client's table, so that reading it reaches here and warns
Connection.__index = function(connection, key)
  local value = Connection[key]
  if value ~= nil then
    return value
  end
  local deprecated = rawget(connection, '_deprecated_services')
  local service = deprecated and deprecated[key]
  if service ~= nil then
    connection._types:warn_deprecated(service.message)
    return service.value
  end
end

--- Tell the server the connection is closing, then close it
function Connection:close()
  if self._error ~= nil then
    self._transport:close()
    return
  end
  self._error = errors.ConnectionError('Connection closed')
  pcall(function()
    self._transport:send(encoder.encode_in_message('Disconnect', {
      reason = protobuf.enum('Disconnect.Reason', 'CLOSED')
    }))
    self._transport:half_close_and_close()
  end)
  self._transport:close()
end

-- A to-be-closed variable, `local conn <close> = krpc.connect()` on Lua 5.4, closes the connection
Connection.__close = Connection.close

--- End the connection on a message the server should not have sent, or one that fails to
--- parse, sending the server a disconnect with the given reason, PROTOCOL_ERROR by default
function Connection:_protocol_error(text, reason)
  self._error = errors.ConnectionError(text)
  pcall(function()
    self._transport:send(encoder.encode_in_message('Disconnect', {
      reason = protobuf.enum('Disconnect.Reason', reason or 'PROTOCOL_ERROR'),
      message = text
    }))
    self._transport:half_close_and_close()
  end)
  self._transport:close()
  error(self._error, 0)
end

--- Read from or write to the connection. A failure ends the connection, and every later call
--- raises the same error.
function Connection:_io(operation, ...)
  local ok, result = pcall(operation, self._transport, ...)
  if not ok then
    self._error = errors.ConnectionError('Connection failed', result)
    self._transport:close()
    error(self._error, 0)
  end
  return result
end

--- Read messages until the response with the given id arrives, and return it and the value of
--- its result
function Connection:_receive_response(id, return_type)
  while true do
    local ok, data = pcall(self._transport.receive_message_data, self._transport)
    if not ok and data == Transport.MALFORMED_SIZE then
      self:_protocol_error(data, 'MALFORMED_MESSAGE')
    elseif not ok then
      self._error = errors.ConnectionError('Connection failed', data)
      self._transport:close()
      error(self._error, 0)
    end
    local message, value = decoder.decode_message_and_value(data, return_type)
    if message == nil then
      self:_protocol_error('Failed to parse a message from the server', 'MALFORMED_MESSAGE')
    end
    local response = message.response
    if response ~= nil then
      if response.id ~= id then
        self:_protocol_error('Response with an unknown id ' .. response.id .. ' from the server')
      end
      return response, value
    end
    local disconnect = message.disconnect
    if disconnect ~= nil then
      local reason = protobuf.enum('Disconnect.Reason', disconnect.reason)
      local text = 'The server ended the connection (' ..
        tostring(reason or disconnect.reason) .. ')'
      if disconnect.message ~= '' then
        text = text .. ': ' .. disconnect.message
      end
      self._error = errors.ConnectionError(text, nil, nil, reason)
      self._transport:close()
      error(self._error, 0)
    end
    -- A stream update can only be a firing of an event a call returned, as the client has no
    -- streams
    if message.request ~= nil or
       message.connection_request ~= nil or message.connection_response ~= nil then
      self:_protocol_error('Unexpected message from the server')
    end
    if not decoder.well_formed(data) then
      self:_protocol_error('Failed to parse a message from the server', 'MALFORMED_MESSAGE')
    end
    -- A case this client does not know is skipped
  end
end

--- The definitions of the services, from the internal KRPC.GetServices
function Connection:_get_services()
  local data = self:_invoke('KRPC', 'GetServices', nil, nil, self._types:bytes_type())
  local ok, message = pcall(decoder.decode_message, data, 'Services')
  if not ok then
    error(errors.ConnectionError("The server's service definitions are malformed", message), 0)
  end
  return message.services
end

--- Execute an RPC. A nil argument is left out, so that the parameter takes its default. At a
--- parameter with no default, a nil argument is a null if the parameter can be null, and an error
--- otherwise.
function Connection:_invoke(service, procedure, args, param_types, return_type, param_required)
  args = args or List{}
  param_types = param_types or List{}

  if self._error ~= nil then
    error(self._error, 0)
  end

  -- Build the request
  local id = self._next_id
  self._next_id = id + 1
  local request = self:_build_request(id, service, procedure, args, param_types, param_required)

  -- Send the request, which is already the bytes to send
  self:_io(self._transport.send, request)
  local response, value = self:_receive_response(id, return_type)

  -- Check for an error response
  if response.error ~= nil then
    error(self:_server_error(response.error), 0)
  end

  local result = response.results[1]
  if result.error ~= nil then
    error(self:_server_error(result.error), 0)
  end

  -- Return the (optional) result
  if return_type then
    -- A null result is signaled out-of-band by is_null; the value field is unset
    if result.is_null then
      if result.value ~= nil and result.value ~= '' then
        error(errors.EncodingError(string.format(
          '%s.%s() returned null with a value', service, procedure)), 0)
      end
      if not return_type.nullable then
        error(errors.EncodingError(string.format(
          '%s.%s() returned null, for a result that cannot be null', service, procedure)), 0)
      end
      return nil
    end
    return value
  end
  return nil
end

-- The name of a type in an error message, without the ? that marks a nullable type
local function type_name(typ)
  return (typ._string:gsub('%?$', ''))
end

--- Encode the arguments of a procedure call, coerced to the types of their parameters, with
--- Types.none for a null argument and nil for an argument left out
function Connection:_encode_arguments(service, procedure, args, param_types, param_required)
  local arguments = {}

  for i,typ in ipairs(param_types) do
    local value = args[i]
    -- A nil argument with no default is a null
    if value == nil and param_required and param_required[i] then
      value = Types.none
    end
    if rawequal(value, Types.none) and not typ.nullable then
      local given = args[i] == nil and 'nil' or 'null'
      error(string.format('%s.%s() argument %d must be a %s, got %s', service, procedure, i, type_name(typ), given))
    end
    -- A nil argument stays out of arguments, so the server uses the parameter's default
    if rawequal(value, Types.none) then
      -- A null argument is signaled out-of-band by is_null; the value field is left unset
      arguments[i] = Types.none
    elseif value ~= nil then
      -- A procedure of a class or service, passed for a call, is its call template
      if Service.procedures[value] ~= nil and typ:is_a(Types.CallType) then
        value = self:get_call_template(value)
      end
      local valid = false
      if type(typ.lua_type) == 'string' then
        valid = typ.lua_type == type(value)
      elseif type(typ.lua_type) == 'table' then
        valid = typ.lua_type:class_of(value)
      end
      if not valid then
        local given = type(value)
        -- Only ok is declared here, as the coerced value is read below, outside this block
        local ok
        ok,value = pcall(self._types.coerce_to, self._types, value, typ)
        if not ok then
          error(string.format('%s.%s() argument %d must be a %s, got a %s', service, procedure, i, type_name(typ), given))
        end
      end
      arguments[i] = encoder.encode(value, typ)
    end
  end

  return arguments
end

--- Build the bytes of the request carrying a procedure call, ready to send
function Connection:_build_request(id, service, procedure, args, param_types, param_required)
  local arguments = self:_encode_arguments(service, procedure, args, param_types, param_required)
  return encoder.encode_request(id, service, procedure, arguments, #param_types)
end

--- The call a procedure of a service or a class makes when called with the given arguments, as
--- a krpc.Call to pass to KRPC.Expression.call. A property is read through its
--- getter, get_<name>, and set through its setter, set_<name>, each given the object or the
--- service as its first argument.
function Connection:get_call(procedure, ...)
  local info = Service.procedures[procedure]
  if info == nil then
    error('get_call expects a procedure of a service or a class', 2)
  end
  if info.deprecation ~= nil then
    self._types:warn_deprecated(info.deprecation)
  end
  local parameters = self._procedure_parameters[info.service .. '.' .. info.procedure]
  if parameters == nil then
    error('The server has no procedure ' .. info.service .. '.' .. info.procedure, 2)
  end
  local given = {...}
  if info.skip > 0 and not Service.is_service(given[1], info.service) then
    error('get_call expects the service ' .. info.service .. ' as the first argument of ' .. info.procedure, 2)
  end
  local args = {}
  for i = info.skip + 1, select('#', ...) do
    args[i - info.skip] = given[i]
  end
  local encoded = self:_encode_arguments(info.service, info.procedure, args, parameters.types,
                                         parameters.required)
  local arguments = {}
  for i = 1, #parameters.types do
    local value = encoded[i]
    if rawequal(value, Types.none) then
      arguments[#arguments+1] = { position = i-1, is_null = true }
    elseif value ~= nil then
      arguments[#arguments+1] = { position = i-1, value = value }
    end
  end
  return calls.Call({ service = info.service, procedure = info.procedure, arguments = arguments })
end

--- The call template of a procedure of a service or a class, a krpc.CallTemplate that names the
--- procedure and carries no arguments, to pass to KRPC.Expression.call_with_arguments.
--- The procedure is reached through its class or service, such as Engine.get_has_fuel, with no
--- instance.
function Connection:get_call_template(procedure)
  local info = Service.procedures[procedure]
  if info == nil then
    error('get_call_template expects a procedure of a service or a class', 2)
  end
  if info.deprecation ~= nil then
    self._types:warn_deprecated(info.deprecation)
  end
  return calls.CallTemplate({ service = info.service, procedure = info.procedure, arguments = {} })
end

--- The type of a server side function, a KRPC.Expression object
function Connection:_expression_type()
  return self._types:class_type('KRPC', 'Expression')
end

--- Raise an error for a value that is not a KRPC.Expression object
function Connection:_check_function(func)
  if not (Types.RemoteObject:class_of(func) and func._service_name == 'KRPC' and
          func._class_name == 'Expression') then
    error('Expected a KRPC.Expression object, got ' .. tostring(func), 3)
  end
end

-- The type codes of the types that a service defines, and of those that hold other types
local _DEFINED_TYPES = { [Types.CLASS] = true, [Types.ENUMERATION] = true, [Types.STRUCT] = true }
local _COLLECTION_TYPES = { [Types.TUPLE] = true, [Types.LIST] = true, [Types.SET] = true,
                            [Types.DICTIONARY] = true }

--- The protocol buffer type described by a KRPC.Type object. Each property is a call, so only
--- those the type code needs are read.
local function _type_message(remote_type)
  local code = remote_type.code.value
  local service, name, types = '', '', {}
  if _DEFINED_TYPES[code] then
    service = remote_type.service
    name = remote_type.name
  elseif _COLLECTION_TYPES[code] then
    for i, typ in ipairs(remote_type.types) do
      types[i] = _type_message(typ)
    end
  end
  return { code = code, service = service, name = name, types = types,
           nullable = remote_type.nullable }
end

--- The types of a server side function's parameters, which of them are required, and the type of
--- its value or false for a function with no value. Each is introspected on the server once per
--- function.
function Connection:_function_types(func)
  local cached = self._function_type_cache[func._object_id]
  if cached ~= nil then
    return cached.param_types, cached.param_required, cached.return_type
  end
  local param_types = List{}
  local param_required = {}
  for i, typ in ipairs(func.parameter_types) do
    param_types:append(self._types:as_type(_type_message(typ)))
    -- A function's parameter has no default
    param_required[i] = true
  end
  local return_type = false
  if func.has_return_type then
    return_type = self._types:as_type(_type_message(func.return_type))
  end
  self._function_type_cache[func._object_id] = {
    param_types = param_types, param_required = param_required, return_type = return_type
  }
  return param_types, param_required, return_type
end

--- Compile a server side function built with the expression API, a KRPC.Expression object, on
--- the server, so that its first run does not compile it, and return it.
function Connection:compile(func)
  self:_check_function(func)
  self:_invoke('KRPC', 'CompileFunction', List{func}, List{self:_expression_type()})
  return func
end

--- Run a server side function, a KRPC.Expression object, in one game update, and return its value.
--- A function that waits spans several updates. The arguments are passed to the function's
--- parameters, in order. The value is nil when the function has no value or its value is null.
function Connection:run(func, ...)
  self:_check_function(func)
  -- A function from another connection reads its types through this one
  func = self._types:coerce_to(func, self:_expression_type())
  local param_types, param_required, return_type = self:_function_types(func)
  local count = select('#', ...)
  if count ~= #param_types then
    error(string.format('The function takes %d argument%s, got %d', #param_types,
                        #param_types == 1 and '' or 's', count), 2)
  end
  local arguments = List(self:_encode_arguments('Connection', 'run', {...}, param_types, param_required))
  local bytes = self._types:bytes_type()
  local data = self:_invoke('KRPC', 'RunFunction', List{func, arguments},
                            List{self:_expression_type(), self._types:list_type(self._types:nullable(bytes))},
                            self._types:nullable(bytes))
  -- A null value has no data
  if data == nil or not return_type then
    return nil
  end
  return decoder.decode(data, return_type)
end

--- The ServerError for a KRPC.Error object
function Connection:_server_error(err)
  local msg = err.description
  if err.stack_trace ~= '' then
    msg = msg .. '\nServer stack trace:\n' .. err.stack_trace
  end
  local service, name
  if err.service ~= '' and err.exception ~= '' then
    service, name = err.service, err.exception
    -- An exception the definitions leave out is named in the message too
    local qualified = service .. '.' .. name
    if self._exceptions == nil or not self._exceptions[qualified] then
      msg = qualified .. ': ' .. msg
    end
  end
  return errors.ServerError(msg, service, name)
end

return Connection
