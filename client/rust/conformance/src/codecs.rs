//! The client's codec for each codec type the driver names

use krpc::Connection;

use crate::test_service_dispatch::{TestClass, TestEnum, TestNullableStruct, TestStruct};
use crate::values::*;

fn encode_with<C: Conv>(value: &Value) -> R<Value> {
    let x = C::arg(value)?;
    let mut out = Vec::new();
    C::enc(&mut out, &x)?;
    Ok(Bytes::result(&out))
}

fn decode_with<C: Conv>(client: Option<&Connection>, data: &[u8]) -> R<Value> {
    Ok(C::result(&C::dec(client, data)?))
}

/// Expands to a match over the codec types, calling $with with the kind of each
macro_rules! codecs {
    ($type:expr, $with:ident($($args:expr),*)) => {
        match $type {
            "double" => $with::<Double>($($args),*),
            "float" => $with::<Float>($($args),*),
            "sint32" => $with::<Sint32>($($args),*),
            "sint64" => $with::<Sint64>($($args),*),
            "uint32" => $with::<Uint32>($($args),*),
            "uint64" => $with::<Uint64>($($args),*),
            "bool" => $with::<Bool>($($args),*),
            "string" => $with::<Str>($($args),*),
            "bytes" => $with::<Bytes>($($args),*),
            "TestEnum" => $with::<TestEnum>($($args),*),
            "TestClass" => $with::<TestClass>($($args),*),
            "TestStruct" => $with::<TestStruct>($($args),*),
            "TestNullableStruct" => $with::<TestNullableStruct>($($args),*),
            "list(sint32)" => $with::<List<Sint32>>($($args),*),
            "list(string)" => $with::<List<Str>>($($args),*),
            "set(sint32)" => $with::<Set<Sint32>>($($args),*),
            "dictionary(string,sint32)" => $with::<Dictionary<Str, Sint32>>($($args),*),
            "tuple(sint32,bool)" => $with::<Tuple2<Sint32, Bool>>($($args),*),
            "list(list(nullable TestClass))" => {
                $with::<List<List<Nullable<TestClass>>>>($($args),*)
            }
            "list(nullable sint32)" => $with::<List<Nullable<Sint32>>>($($args),*),
            "list(nullable bool)" => $with::<List<Nullable<Bool>>>($($args),*),
            "list(nullable bytes)" => $with::<List<Nullable<Bytes>>>($($args),*),
            "list(nullable TestClass)" => $with::<List<Nullable<TestClass>>>($($args),*),
            "dictionary(string,nullable TestClass)" => {
                $with::<Dictionary<Str, Nullable<TestClass>>>($($args),*)
            }
            "tuple(sint32,nullable TestClass)" => {
                $with::<Tuple2<Sint32, Nullable<TestClass>>>($($args),*)
            }
            "tuple(uint32)" => $with::<Array<Uint32, 1>>($($args),*),
            "tuple(uint32,string,bool)" => $with::<Tuple3<Uint32, Str, Bool>>($($args),*),
            "tuple(sint32,sint64)" => $with::<Tuple2<Sint32, Sint64>>($($args),*),
            "tuple(sint32,nullable string)" => {
                $with::<Tuple2<Sint32, Nullable<Str>>>($($args),*)
            }
            "dictionary(string,list(uint32))" => {
                $with::<Dictionary<Str, List<Uint32>>>($($args),*)
            }
            "dictionary(string,nullable sint32)" => {
                $with::<Dictionary<Str, Nullable<Sint32>>>($($args),*)
            }
            "list(nullable list(uint32))" => {
                $with::<List<Nullable<List<Uint32>>>>($($args),*)
            }
            "list(nullable TestStruct)" => $with::<List<Nullable<TestStruct>>>($($args),*),
            x => Err(unsupported(format!("the testee has no codec type {x}"))),
        }
    };
}

/// Encodes a value with the client's encoder
pub fn encode(typ: &str, value: &Value) -> R<Value> {
    codecs!(typ, encode_with(value))
}

/// Decodes a value with the client's decoder
pub fn decode(client: Option<&Connection>, typ: &str, data: &[u8]) -> R<Value> {
    codecs!(typ, decode_with(client, data))
}
