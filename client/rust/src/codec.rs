//! The encoding of values, as arguments and results carry them. The generated stubs build the
//! codec of each type from these functions. They are not part of the client's API.

#![doc(hidden)]

use std::collections::{HashMap, HashSet};
use std::hash::Hash;

use prost::Message;

use crate::error::encoding_error;
use crate::object::Object;
use crate::{Connection, Error, RemoteObject, Result, schema};

// Wire primitives

fn put_varint(out: &mut Vec<u8>, value: u64) {
    prost::encoding::encode_varint(value, out);
}

/// The varint that fills data
fn varint(data: &[u8]) -> Result<u64> {
    let mut buf = data;
    let value =
        prost::encoding::decode_varint(&mut buf).map_err(|_| encoding_error("malformed varint"))?;
    if !buf.is_empty() {
        return Err(encoding_error("bytes left over after a value"));
    }
    Ok(value)
}

/// The length prefixed bytes that fill data
fn length_prefixed(data: &[u8]) -> Result<&[u8]> {
    let (value, rest) = split_length_prefixed(data, "malformed length prefixed value")?;
    if !rest.is_empty() {
        return Err(encoding_error("bytes left over after a value"));
    }
    Ok(value)
}

/// The length prefixed bytes at the start of data, and the bytes after them
fn split_length_prefixed<'a>(data: &'a [u8], malformed: &str) -> Result<(&'a [u8], &'a [u8])> {
    let mut buf = data;
    let length = prost::encoding::decode_varint(&mut buf).map_err(|_| encoding_error(malformed))?;
    if (buf.len() as u64) < length {
        return Err(encoding_error(malformed));
    }
    Ok(buf.split_at(length as usize))
}

fn put_length_prefixed(out: &mut Vec<u8>, data: &[u8]) {
    put_varint(out, data.len() as u64);
    out.extend_from_slice(data);
}

fn zigzag(value: i64) -> u64 {
    ((value << 1) ^ (value >> 63)) as u64
}

fn unzigzag(value: u64) -> i64 {
    ((value >> 1) as i64) ^ -((value & 1) as i64)
}

// Value types

pub fn enc_double(out: &mut Vec<u8>, value: &f64) -> Result<()> {
    out.extend_from_slice(&value.to_le_bytes());
    Ok(())
}

pub fn dec_double(_: Option<&Connection>, data: &[u8]) -> Result<f64> {
    let bytes: [u8; 8] = data
        .try_into()
        .map_err(|_| encoding_error("a double is not 8 bytes"))?;
    Ok(f64::from_le_bytes(bytes))
}

pub fn enc_float(out: &mut Vec<u8>, value: &f32) -> Result<()> {
    out.extend_from_slice(&value.to_le_bytes());
    Ok(())
}

pub fn dec_float(_: Option<&Connection>, data: &[u8]) -> Result<f32> {
    let bytes: [u8; 4] = data
        .try_into()
        .map_err(|_| encoding_error("a float is not 4 bytes"))?;
    Ok(f32::from_le_bytes(bytes))
}

pub fn enc_sint32(out: &mut Vec<u8>, value: &i32) -> Result<()> {
    put_varint(out, zigzag(i64::from(*value)));
    Ok(())
}

pub fn dec_sint32(_: Option<&Connection>, data: &[u8]) -> Result<i32> {
    i32::try_from(unzigzag(varint(data)?))
        .map_err(|_| encoding_error("a sint32 value is out of range"))
}

pub fn enc_sint64(out: &mut Vec<u8>, value: &i64) -> Result<()> {
    put_varint(out, zigzag(*value));
    Ok(())
}

pub fn dec_sint64(_: Option<&Connection>, data: &[u8]) -> Result<i64> {
    Ok(unzigzag(varint(data)?))
}

pub fn enc_uint32(out: &mut Vec<u8>, value: &u32) -> Result<()> {
    put_varint(out, u64::from(*value));
    Ok(())
}

pub fn dec_uint32(_: Option<&Connection>, data: &[u8]) -> Result<u32> {
    u32::try_from(varint(data)?).map_err(|_| encoding_error("a uint32 value is out of range"))
}

pub fn enc_uint64(out: &mut Vec<u8>, value: &u64) -> Result<()> {
    put_varint(out, *value);
    Ok(())
}

pub fn dec_uint64(_: Option<&Connection>, data: &[u8]) -> Result<u64> {
    varint(data)
}

pub fn enc_bool(out: &mut Vec<u8>, value: &bool) -> Result<()> {
    put_varint(out, u64::from(*value));
    Ok(())
}

pub fn dec_bool(_: Option<&Connection>, data: &[u8]) -> Result<bool> {
    match varint(data)? {
        0 => Ok(false),
        1 => Ok(true),
        _ => Err(encoding_error("a bool value is not 0 or 1")),
    }
}

pub fn enc_string<S: AsRef<str> + ?Sized>(out: &mut Vec<u8>, value: &S) -> Result<()> {
    put_length_prefixed(out, value.as_ref().as_bytes());
    Ok(())
}

pub fn dec_string(_: Option<&Connection>, data: &[u8]) -> Result<String> {
    let bytes = length_prefixed(data)?;
    String::from_utf8(bytes.to_vec()).map_err(|_| encoding_error("a string is not valid UTF-8"))
}

pub fn enc_bytes<B: AsRef<[u8]> + ?Sized>(out: &mut Vec<u8>, value: &B) -> Result<()> {
    put_length_prefixed(out, value.as_ref());
    Ok(())
}

pub fn dec_bytes(_: Option<&Connection>, data: &[u8]) -> Result<Vec<u8>> {
    Ok(length_prefixed(data)?.to_vec())
}

// Objects, enumerations and messages

/// Writes an object as an `Object` message holding its id alone
pub fn enc_object<T: RemoteObject>(out: &mut Vec<u8>, value: &T) -> Result<()> {
    enc_message(
        out,
        &schema::Object {
            id: value.__object().id(),
            ..Default::default()
        },
    )
}

/// Reads an object of a class from an `Object` message, which gives its own class
pub fn dec_object<T: RemoteObject>(client: Option<&Connection>, data: &[u8]) -> Result<T> {
    let message: schema::Object = dec_message(data)?;
    let class = T::__CLASS.own_class(message.service_id, message.class_id)?;
    Ok(T::__wrap(Object::new(client, message.id, class)))
}

/// The error for a value that an enumeration does not declare
pub fn enum_error(name: &str, value: i32) -> Error {
    encoding_error(format!("{value} is not a value of the enumeration {name}"))
}

pub(crate) fn enc_message<M: Message>(out: &mut Vec<u8>, value: &M) -> Result<()> {
    value
        .encode(out)
        .map_err(|e| encoding_error(format!("failed to encode a message: {e}")))
}

pub(crate) fn dec_message<M: Message + Default>(data: &[u8]) -> Result<M> {
    M::decode(data).map_err(|e| encoding_error(format!("malformed message: {e}")))
}

// Collections, tuples and structures, as List, Set, Tuple and Dictionary messages

const LENGTH_DELIMITED: u64 = 2;

fn put_field(out: &mut Vec<u8>, number: u64, data: &[u8]) {
    put_varint(out, (number << 3) | LENGTH_DELIMITED);
    put_length_prefixed(out, data);
}

/// The fields of a message whose fields are all bytes, as (number, bytes), in order. A field
/// whose number is not one of the given numbers is an error.
fn fields<'a>(data: &'a [u8], numbers: &[u64]) -> Result<Vec<(u64, &'a [u8])>> {
    let mut buf = data;
    let mut fields = Vec::new();
    while !buf.is_empty() {
        let tag = prost::encoding::decode_varint(&mut buf)
            .map_err(|_| encoding_error("malformed message"))?;
        let number = tag >> 3;
        if !numbers.contains(&number) || tag & 7 != LENGTH_DELIMITED {
            return Err(encoding_error(format!(
                "a message holds an unknown field {number}"
            )));
        }
        let (value, rest) = split_length_prefixed(buf, "malformed message")?;
        fields.push((number, value));
        buf = rest;
    }
    Ok(fields)
}

fn items(data: &[u8]) -> Result<Vec<&[u8]>> {
    Ok(fields(data, &[1])?.into_iter().map(|(_, x)| x).collect())
}

/// Writes the items of a tuple or structure
pub fn enc_items(out: &mut Vec<u8>, items: &[Vec<u8>]) -> Result<()> {
    for item in items {
        put_field(out, 1, item);
    }
    Ok(())
}

/// The items of a tuple or structure, of which there must be at least count. Items past them
/// are ignored.
pub fn dec_items(data: &[u8], count: usize) -> Result<Vec<&[u8]>> {
    let items = items(data)?;
    if items.len() < count {
        return Err(encoding_error(format!(
            "{} items, where {count} are expected",
            items.len()
        )));
    }
    Ok(items)
}

/// The encoding of an item of a tuple or structure
pub fn item<T: ?Sized>(value: &T, encode: fn(&mut Vec<u8>, &T) -> Result<()>) -> Result<Vec<u8>> {
    let mut out = Vec::new();
    encode(&mut out, value)?;
    Ok(out)
}

/// Decodes an item of a tuple or structure
pub fn field<T>(
    client: Option<&Connection>,
    data: &[u8],
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<T> {
    decode(client, data)
}

/// Encodes a value of a type that can hold null, inside a collection or structure, with its
/// presence bool
pub fn enc_nullable<T>(
    out: &mut Vec<u8>,
    value: &Option<T>,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<()> {
    match value {
        None => out.push(0),
        Some(x) => {
            out.push(1);
            encode(out, x)?;
        }
    }
    Ok(())
}

pub fn dec_nullable<T>(
    client: Option<&Connection>,
    data: &[u8],
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<Option<T>> {
    match data.first() {
        None => Err(encoding_error("a nullable value has no presence bool")),
        Some(0) if data.len() == 1 => Ok(None),
        Some(0) => Err(encoding_error(
            "a null value has bytes after its presence bool",
        )),
        Some(1) => decode(client, &data[1..]).map(Some),
        Some(_) => Err(encoding_error("a presence bool is not 0 or 1")),
    }
}

/// Writes the items of a collection as the repeated field of a List or Set, encoding each
/// into one reused buffer
fn enc_collection<'a, T: 'a>(
    out: &mut Vec<u8>,
    values: impl IntoIterator<Item = &'a T>,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<()> {
    let mut item = Vec::new();
    for x in values {
        item.clear();
        encode(&mut item, x)?;
        put_field(out, 1, &item);
    }
    Ok(())
}

/// Reads the items of a List or Set into a collection
fn dec_collection<T, C: FromIterator<T>>(
    client: Option<&Connection>,
    data: &[u8],
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<C> {
    items(data)?
        .into_iter()
        .map(|x| decode(client, x))
        .collect()
}

pub fn enc_list<T>(
    out: &mut Vec<u8>,
    value: &[T],
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<()> {
    enc_collection(out, value, encode)
}

pub fn dec_list<T>(
    client: Option<&Connection>,
    data: &[u8],
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<Vec<T>> {
    dec_collection(client, data, decode)
}

pub fn enc_set<T>(
    out: &mut Vec<u8>,
    value: &HashSet<T>,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<()> {
    enc_collection(out, value, encode)
}

pub fn dec_set<T: Eq + Hash>(
    client: Option<&Connection>,
    data: &[u8],
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<HashSet<T>> {
    dec_collection(client, data, decode)
}

pub fn enc_dictionary<K, V>(
    out: &mut Vec<u8>,
    value: &HashMap<K, V>,
    encode_key: fn(&mut Vec<u8>, &K) -> Result<()>,
    encode_value: fn(&mut Vec<u8>, &V) -> Result<()>,
) -> Result<()> {
    for (k, v) in value {
        let mut entry = Vec::new();
        put_field(&mut entry, 1, &item(k, encode_key)?);
        put_field(&mut entry, 2, &item(v, encode_value)?);
        put_field(out, 1, &entry);
    }
    Ok(())
}

pub fn dec_dictionary<K: Eq + Hash, V>(
    client: Option<&Connection>,
    data: &[u8],
    decode_key: fn(Option<&Connection>, &[u8]) -> Result<K>,
    decode_value: fn(Option<&Connection>, &[u8]) -> Result<V>,
) -> Result<HashMap<K, V>> {
    let mut map = HashMap::new();
    for entry in items(data)? {
        // A field left out holds its default, the empty encoding
        let (mut key, mut value): (&[u8], &[u8]) = (&[], &[]);
        for (number, x) in fields(entry, &[1, 2])? {
            if number == 1 {
                key = x;
            } else {
                value = x;
            }
        }
        map.insert(decode_key(client, key)?, decode_value(client, value)?);
    }
    Ok(map)
}

/// Writes a tuple whose values share one type, as the array that holds it
pub fn enc_array<T, const N: usize>(
    out: &mut Vec<u8>,
    value: &[T; N],
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<()> {
    enc_collection(out, value, encode)
}

/// Reads a tuple whose values share one type, as an array
pub fn dec_array<T, const N: usize>(
    client: Option<&Connection>,
    data: &[u8],
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<[T; N]> {
    let items = dec_items(data, N)?;
    let values = items[..N]
        .iter()
        .map(|x| decode(client, x))
        .collect::<Result<Vec<T>>>()?;
    Ok(values
        .try_into()
        .unwrap_or_else(|_| unreachable!("dec_items returns at least N items")))
}

macro_rules! tuple_codec {
    ($enc:ident, $dec:ident, $count:literal, $(($t:ident, $e:ident, $d:ident, $i:tt)),+) => {
        #[allow(clippy::too_many_arguments)]
        pub fn $enc<$($t),+>(
            out: &mut Vec<u8>,
            value: &($($t,)+),
            $($e: fn(&mut Vec<u8>, &$t) -> Result<()>),+
        ) -> Result<()> {
            enc_items(out, &[$(item(&value.$i, $e)?),+])
        }

        #[allow(clippy::too_many_arguments)]
        pub fn $dec<$($t),+>(
            client: Option<&Connection>,
            data: &[u8],
            $($d: fn(Option<&Connection>, &[u8]) -> Result<$t>),+
        ) -> Result<($($t,)+)> {
            let items = dec_items(data, $count)?;
            Ok(($($d(client, items[$i])?,)+))
        }
    };
}

tuple_codec!(enc_tuple1, dec_tuple1, 1, (A, ea, da, 0));
tuple_codec!(enc_tuple2, dec_tuple2, 2, (A, ea, da, 0), (B, eb, db, 1));
tuple_codec!(
    enc_tuple3,
    dec_tuple3,
    3,
    (A, ea, da, 0),
    (B, eb, db, 1),
    (C, ec, dc, 2)
);
tuple_codec!(
    enc_tuple4,
    dec_tuple4,
    4,
    (A, ea, da, 0),
    (B, eb, db, 1),
    (C, ec, dc, 2),
    (D, ed, dd, 3)
);
tuple_codec!(
    enc_tuple5,
    dec_tuple5,
    5,
    (A, ea, da, 0),
    (B, eb, db, 1),
    (C, ec, dc, 2),
    (D, ed, dd, 3),
    (E, ee, de, 4)
);
tuple_codec!(
    enc_tuple6,
    dec_tuple6,
    6,
    (A, ea, da, 0),
    (B, eb, db, 1),
    (C, ec, dc, 2),
    (D, ed, dd, 3),
    (E, ee, de, 4),
    (F, ef, df, 5)
);

// Arguments and results

/// The argument at a position of a procedure's parameters
pub fn arg<T: ?Sized>(
    position: u32,
    value: &T,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<schema::Argument> {
    Ok(schema::Argument {
        position,
        value: item(value, encode)?,
        is_null: false,
    })
}

/// The argument at a position, of a parameter with a default, or None to leave it out
pub fn arg_default<T: ?Sized>(
    position: u32,
    value: Option<&T>,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Option<Result<schema::Argument>> {
    value.map(|x| arg(position, x, encode))
}

/// The argument at a position, of a parameter that can hold null and has a default. None
/// leaves it out, and Some(None) passes null.
pub fn arg_default_nullable<T: ?Sized>(
    position: u32,
    value: Option<Option<&T>>,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Option<Result<schema::Argument>> {
    value.map(|x| arg_nullable(position, x, encode))
}

/// The argument at a position, of a parameter that can hold null
pub fn arg_nullable<T: ?Sized>(
    position: u32,
    value: Option<&T>,
    encode: fn(&mut Vec<u8>, &T) -> Result<()>,
) -> Result<schema::Argument> {
    match value {
        Some(x) => arg(position, x, encode),
        None => Ok(schema::Argument {
            position,
            value: Vec::new(),
            is_null: true,
        }),
    }
}

/// The value of a result, which None is the null of. The type cannot hold null.
pub fn result<T>(
    client: Option<&Connection>,
    data: Option<&[u8]>,
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<T> {
    match data {
        Some(data) => decode(client, data),
        None => Err(encoding_error(
            "null returned for a type that cannot hold null",
        )),
    }
}

/// The value of a result of a type that can hold null
pub fn result_nullable<T>(
    client: Option<&Connection>,
    data: Option<&[u8]>,
    decode: fn(Option<&Connection>, &[u8]) -> Result<T>,
) -> Result<Option<T>> {
    data.map(|data| decode(client, data)).transpose()
}

/// The result of a procedure that returns nothing
pub fn result_void(_: Option<&Connection>, _: Option<&[u8]>) -> Result<()> {
    Ok(())
}

/// Encodes a call as the message a procedure takes
pub fn enc_procedure<P: crate::Procedure + ?Sized>(out: &mut Vec<u8>, call: &P) -> Result<()> {
    enc_message(out, &call.__procedure_call()?)
}

#[cfg(test)]
mod tests {
    use super::*;

    fn encoded<T: ?Sized>(value: &T, encode: fn(&mut Vec<u8>, &T) -> Result<()>) -> Vec<u8> {
        item(value, encode).unwrap()
    }

    #[test]
    fn scalars_round_trip() {
        for x in [0, 1, -1, i32::MAX, i32::MIN] {
            assert_eq!(dec_sint32(None, &encoded(&x, enc_sint32)).unwrap(), x);
        }
        for x in [0, 1, -1, i64::MAX, i64::MIN] {
            assert_eq!(dec_sint64(None, &encoded(&x, enc_sint64)).unwrap(), x);
        }
        assert_eq!(encoded(&-1, enc_sint32), [1]);
        assert_eq!(encoded(&300u32, enc_uint32), [0xac, 0x02]);
        assert_eq!(dec_double(None, &encoded(&1.5, enc_double)).unwrap(), 1.5);
        assert_eq!(
            dec_string(None, &encoded("jeb", enc_string)).unwrap(),
            "jeb"
        );
    }

    #[test]
    fn rejects_left_over_bytes() {
        assert!(dec_uint32(None, &[1, 2]).is_err());
        assert!(dec_string(None, &[1, b'a', b'b']).is_err());
        assert!(dec_bool(None, &[2]).is_err());
        assert!(dec_uint32(None, &[0xff, 0xff, 0xff, 0xff, 0x7f]).is_err());
    }

    #[test]
    fn collections_round_trip() {
        let list = vec![Some(1), None, Some(-3)];
        let data = encoded(list.as_slice(), |o, v| {
            enc_list(o, v, |o, v| enc_nullable(o, v, enc_sint32))
        });
        let decoded = dec_list(None, &data, |c, d| dec_nullable(c, d, dec_sint32)).unwrap();
        assert_eq!(decoded, list);

        let map: HashMap<String, u32> = [("a".to_string(), 1), ("b".to_string(), 2)].into();
        let data = encoded(&map, |o, v| enc_dictionary(o, v, enc_string, enc_uint32));
        let decoded = dec_dictionary(None, &data, dec_string, dec_uint32).unwrap();
        assert_eq!(decoded, map);

        let tuple = (1, "x".to_string(), true);
        let data = encoded(&tuple, |o, v| {
            enc_tuple3(o, v, enc_sint32, enc_string, enc_bool)
        });
        assert_eq!(
            dec_tuple3(None, &data, dec_sint32, dec_string, dec_bool).unwrap(),
            tuple
        );
    }
}
