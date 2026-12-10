from __future__ import annotations

import struct
from collections.abc import Callable, Collection, Iterable, Mapping
from enum import Enum
from typing import Any, cast

import google.protobuf.message
from google.protobuf.internal import encoder as protobuf_encoder
from google.protobuf.internal import wire_format as protobuf_wire_format

import krpc.schema.KRPC_pb2 as KRPC
from krpc.call import Procedure
from krpc.error import EncodingError
from krpc.limits import (
    SINT32_MAX,
    SINT32_MIN,
    SINT64_MAX,
    SINT64_MIN,
    UINT32_MAX,
    UINT64_MAX,
)
from krpc.platform import bytelength
from krpc.types import (
    CallType,
    ClassType,
    DictionaryType,
    EnumerationType,
    ListType,
    MessageType,
    SetType,
    StructType,
    TupleType,
    TypeBase,
    Types,
    ValueType,
)

# The following unpacks the internal protobuf decoders, whose signature
# depends on the version of protobuf installed
_pb_VarintEncoder = protobuf_encoder._VarintEncoder()
_pb_SignedVarintEncoder = protobuf_encoder._SignedVarintEncoder()

# protobuf's zigzag encoder carries no types, so it is bound here with the type it does
# have. A call carrying a collection reaches it once per value, so this also saves looking
# it up on its module that many times
_pb_zigzag_encode: Callable[[int], int] = protobuf_wire_format.ZigZagEncode

# The one byte encoding of every value that fits in one. A varint below 128 is the byte
# itself, and message sizes and the length prefixes of strings and bytes almost always
# are, so the common case is a lookup
_SINGLE_BYTE_VARINTS = tuple(bytes((value,)) for value in range(128))


def encode_request_message(request: KRPC.Request) -> bytes:
    """Encode a Message holding a request, prepended with its size. The Message is
    written around the encoded request, which saves building one."""
    data = request.SerializeToString()
    length = len(data)
    if length < 126:
        return (
            _SINGLE_BYTE_VARINTS[length + 2]
            + b"\x0a"
            + _SINGLE_BYTE_VARINTS[length]
            + data
        )
    size: bytes = protobuf_encoder._VarintBytes(length)
    outer: bytes = protobuf_encoder._VarintBytes(1 + len(size) + length)
    return outer + b"\x0a" + size + data


def _encode_object(object_id: int) -> bytes:
    """An object as an Object message. A client sends the id alone, as the server knows the
    class of each object it holds"""
    return KRPC.Object(id=object_id).SerializeToString()


class Encoder:
    """Routines for encoding messages and values in
    the protocol buffer serialization format"""

    _types = Types()

    @classmethod
    def encode(cls, x: object, typ: TypeBase) -> bytes:
        """Encode a message or value of the given protocol buffer type.

        This encodes a value at a slot, where a null is carried by the is_null flag of the
        message around it. A value at a position inside another value carries its own
        presence bool, which _item_encoder writes."""
        # The value types come first, as most arguments are one, and this is on the hot
        # path of every remote procedure call
        if isinstance(typ, ValueType):
            return cls._encode_value(x, typ)
        if isinstance(typ, MessageType):
            if isinstance(typ, CallType):
                return cast(Procedure, x)._message.SerializeToString()
            return cast(google.protobuf.message.Message, x).SerializeToString()
        if isinstance(typ, EnumerationType):
            return cls._encode_value(cast(Enum, x).value, cls._types.sint32_type)
        if isinstance(typ, ClassType):
            object_id = x._object_id  # pyright: ignore[reportAttributeAccessIssue]
            return _encode_object(object_id)
        if isinstance(typ, ListType):
            list_msg = KRPC.List()
            encode_item = cls._item_encoder(typ.value_type)
            list_msg.items.extend(
                encode_item(item) for item in cast(Iterable[object], x)
            )
            return list_msg.SerializeToString()
        if isinstance(typ, DictionaryType):
            dict_msg = KRPC.Dictionary()
            entries = []
            dict_obj = cast(Mapping, x)
            encode_key = cls._item_encoder(typ.key_type)
            encode_value = cls._item_encoder(typ.value_type)
            for key, value in sorted(dict_obj.items(), key=lambda i: i[0]):
                entry = KRPC.DictionaryEntry()
                entry.key = encode_key(key)
                entry.value = encode_value(value)
                entries.append(entry)
            dict_msg.entries.extend(entries)
            return dict_msg.SerializeToString()
        if isinstance(typ, SetType):
            set_msg = KRPC.Set()
            encode_item = cls._item_encoder(typ.value_type)
            set_msg.items.extend(
                encode_item(item) for item in cast(Iterable[object], x)
            )
            return set_msg.SerializeToString()
        if isinstance(typ, TupleType):
            tuple_msg = KRPC.Tuple()
            tuple_obj = cast(Collection[object], x)
            if len(tuple_obj) != len(typ.value_types):
                raise ValueError(
                    "Tuple has wrong number of elements. "
                    + "Expected %d, got %d." % (len(typ.value_types), len(tuple_obj))
                )
            tuple_msg.items.extend(cls._encode_items(tuple_obj, typ.value_types))
            return tuple_msg.SerializeToString()
        if isinstance(typ, StructType):
            # A structure is encoded as the values of its fields in order, which is the
            # same encoding as a tuple of those values
            struct_msg = KRPC.Tuple()
            struct_obj = cast(Collection[object], x)
            if len(struct_obj) != len(typ.field_types):
                raise ValueError(
                    "Struct has wrong number of fields. "
                    + "Expected %d, got %d." % (len(typ.field_types), len(struct_obj))
                )
            struct_msg.items.extend(cls._encode_items(struct_obj, typ.field_types))
            return struct_msg.SerializeToString()
        raise EncodingError("Cannot encode objects of type " + str(type(x)))

    @classmethod
    def encode_message_with_size(
        cls, message: google.protobuf.message.Message
    ) -> bytes:
        """Encode a protobuf message, prepended with its size"""
        data = message.SerializeToString()
        length = len(data)
        if length < 128:
            return _SINGLE_BYTE_VARINTS[length] + data
        size: bytes = protobuf_encoder._VarintBytes(length)
        return size + data

    @classmethod
    def _encode_items(
        cls, values: Iterable[object], types: Iterable[TypeBase]
    ) -> list[bytes]:
        """The encoded value of each item of a tuple or a structure.

        A tuple is encoded on the hot path of every remote procedure call. Extending the
        protobuf repeated field from a list costs less than from a generator."""
        return [cls._item_encoder(typ)(value) for value, typ in zip(values, types)]

    @classmethod
    def _item_encoder(cls, typ: TypeBase) -> Callable[[Any], bytes]:
        """A function that encodes one value at a position of the given type"""
        encode = cls._value_encoder(typ)
        if not typ.nullable:
            return lambda x: _null_in_slot() if x is None else encode(x)
        # A nullable position carries a presence bool before its value, and holds nothing
        # else when that bool is false
        present = cls._encode_value(True, cls._types.bool_type)
        absent = cls._encode_value(False, cls._types.bool_type)
        return lambda x: absent if x is None else present + encode(x)

    @classmethod
    def _value_encoder(cls, typ: TypeBase) -> Callable[[Any], bytes]:
        """A function that encodes one value of the given type.

        A collection carries many values of the same type, so working out how to encode
        one of them is worth doing once for the collection rather than once for every
        item in it. The types a collection usually holds are answered directly; anything
        else falls back to the full encode."""
        if isinstance(typ, ValueType):
            encode = _VALUE_ENCODERS.get(typ.code)
            if encode is None:
                raise EncodingError("Invalid type")
            return encode
        if isinstance(typ, ClassType):
            return lambda x: _encode_object(x._object_id)
        if isinstance(typ, EnumerationType):
            encode_value = _VALUE_ENCODERS[cls._types.sint32_type.code]
            return lambda x: encode_value(x.value)
        return lambda x: cls.encode(x, typ)

    @classmethod
    def _encode_value(cls, value: object, typ: TypeBase) -> bytes:
        encode = _VALUE_ENCODERS.get(typ.code)
        if encode is None:
            raise EncodingError("Invalid type")
        return encode(value)


def _null_in_slot() -> bytes:
    """Reject a null at a position that cannot hold one"""
    raise ValueError("A null at a position that cannot hold one")


class _ValueEncoder:
    """Routines for encoding values in the
    protocol buffer serialization format"""

    @classmethod
    def encode_double(cls, value: float) -> bytes:
        return struct.pack("<d", value)

    @classmethod
    def encode_float(cls, value: float) -> bytes:
        try:
            return struct.pack("<f", value)
        except OverflowError as exn:
            raise ValueError(
                "Value is beyond the range of a float, got %r" % value
            ) from exn

    @classmethod
    def _encode_varint(cls, value: int) -> bytes:
        if value < 128:
            return _SINGLE_BYTE_VARINTS[value]
        data: list[bytes] = []
        _pb_VarintEncoder(data.append, value, True)
        return b"".join(data)

    @classmethod
    def _encode_signed_varint(cls, value: int) -> bytes:
        value = _pb_zigzag_encode(value)
        if value < 128:
            return _SINGLE_BYTE_VARINTS[value]
        # Two bytes carry a value up to 16383, which covers most values above one byte, and
        # writing them costs one call where protobuf's encoder builds a list and joins it.
        # A collection reaches this once per value it carries.
        if value < 16384:
            return bytes((value & 0x7F | 0x80, value >> 7))
        data: list[bytes] = []
        _pb_SignedVarintEncoder(data.append, value, True)
        return b"".join(data)

    @classmethod
    def encode_sint32(cls, value: int) -> bytes:
        if not SINT32_MIN <= value <= SINT32_MAX:
            raise ValueError("Value is beyond the range of a sint32, got %d" % value)
        return cls._encode_signed_varint(value)

    @classmethod
    def encode_sint64(cls, value: int) -> bytes:
        if not SINT64_MIN <= value <= SINT64_MAX:
            raise ValueError("Value is beyond the range of a sint64, got %d" % value)
        return cls._encode_signed_varint(value)

    @classmethod
    def encode_uint32(cls, value: int) -> bytes:
        if not 0 <= value <= UINT32_MAX:
            raise ValueError("Value is beyond the range of a uint32, got %d" % value)
        return cls._encode_varint(value)

    @classmethod
    def encode_uint64(cls, value: int) -> bytes:
        if not 0 <= value <= UINT64_MAX:
            raise ValueError("Value is beyond the range of a uint64, got %d" % value)
        return cls._encode_varint(value)

    @classmethod
    def encode_bool(cls, value: bool) -> bytes:
        return cls._encode_varint(value)

    @classmethod
    def encode_string(cls, value: str) -> bytes:
        size = cls._encode_varint(bytelength(value))
        data = value.encode("utf-8")
        return size + data

    @classmethod
    def encode_bytes(cls, value: bytes) -> bytes:
        return b"".join([cls._encode_varint(len(value)), value])


# The encoder for each value type, looked up by type code, as this is on the hot path of
# every remote procedure call
_VALUE_ENCODERS: Mapping[KRPC.Type.TypeCode, Callable[[Any], bytes]] = {
    KRPC.Type.SINT32: _ValueEncoder.encode_sint32,
    KRPC.Type.SINT64: _ValueEncoder.encode_sint64,
    KRPC.Type.UINT32: _ValueEncoder.encode_uint32,
    KRPC.Type.UINT64: _ValueEncoder.encode_uint64,
    KRPC.Type.DOUBLE: _ValueEncoder.encode_double,
    KRPC.Type.FLOAT: _ValueEncoder.encode_float,
    KRPC.Type.BOOL: _ValueEncoder.encode_bool,
    KRPC.Type.STRING: _ValueEncoder.encode_string,
    KRPC.Type.BYTES: _ValueEncoder.encode_bytes,
}
