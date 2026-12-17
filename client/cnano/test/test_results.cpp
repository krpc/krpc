// The heap use of a call's result, when the call succeeds and when it fails

#include <krpc_cnano.h>
#include <krpc_cnano/functions.h>
#include <services/test_service.h>

#include <cstdint>
#include <cstring>
#include <functional>
#include <string>
#include <vector>

#include "gtest/gtest.h"
#include "memory.h"
#include "memory_link.h"

namespace {

using memory::allocations_left;
using memory::guards_intact;
using memory::live_blocks;
using bytes = std::vector<uint8_t>;

bool encode_value(pb_ostream_t* stream, const pb_field_t* field, void* const* arg) {
  const auto* value = static_cast<const bytes*>(*arg);
  return pb_encode_tag_for_field(stream, field) &&
         pb_encode_string(stream, value->data(), value->size());
}

// A list of the values 0 to n - 1, each under 64 so that it encodes as one byte
bytes list_of(uint8_t n) {
  bytes value;
  for (uint8_t i = 0; i < n; i++) value.insert(value.end(), {0x0a, 1, static_cast<uint8_t>(2 * i)});
  return value;
}

// Five items, one more than a block holds, so that the decoder grows the collection
const bytes five_item_list = list_of(5);

// Five entries with the keys a to e
const bytes five_entry_dictionary = {
    0x0a, 7, 0x0a, 2, 1, 'a', 0x12, 1, 2,   //
    0x0a, 7, 0x0a, 2, 1, 'b', 0x12, 1, 4,   //
    0x0a, 7, 0x0a, 2, 1, 'c', 0x12, 1, 6,   //
    0x0a, 7, 0x0a, 2, 1, 'd', 0x12, 1, 8,   //
    0x0a, 7, 0x0a, 2, 1, 'e', 0x12, 1, 10,  //
};

// Encoded bytes or a string, with a length under 128
bytes length_prefixed(const bytes& data) {
  bytes value;
  size_t size = data.size();
  for (; size >= 0x80; size >>= 7) value.push_back(static_cast<uint8_t>(size | 0x80));
  value.push_back(static_cast<uint8_t>(size));
  value.insert(value.end(), data.begin(), data.end());
  return value;
}

class ResultsTest : public ::testing::Test {
 protected:
  void SetUp() override {
    live_blocks = 0;
    allocations_left = -1;
    connect();
  }

  void connect() {
    link = memory_link();
    link.queue_connection_response();
    connection = memory_connection(&link);
    ASSERT_EQ(KRPC_OK, krpc_connect(connection, "test"));
  }

  // Queue the response to the first call, with the given encoded value
  void queue_result(const bytes& value, uint64_t id = 1, bool is_null = false) {
    krpc_schema_Message message = krpc_schema_Message_init_default;
    message.which_content = krpc_schema_Message_response_tag;
    message.content.response = krpc_schema_Response_init_default;
    message.content.response.id = id;
    message.content.response.results_count = 1;
    message.content.response.results[0] = krpc_schema_ProcedureResult_init_default;
    message.content.response.results[0].is_null = is_null;
    message.content.response.results[0].value.funcs.encode = &encode_value;
    message.content.response.results[0].value.arg = const_cast<bytes*>(&value);
    link.queue(message);
  }

  // Fail each allocation of a call in turn. The call also frees what it decoded.
  void out_of_memory(const bytes& value, int allocations,
                     const std::function<krpc_error_t()>& call) {
    for (int i = 0; i <= allocations; i++) {
      connect();
      queue_result(value);
      allocations_left = i;
      EXPECT_EQ(i < allocations ? KRPC_ERROR_NO_MEMORY : KRPC_OK, call()) << i;
      allocations_left = -1;
      EXPECT_EQ(0, live_blocks) << i;
    }
  }

  // A call returning an int32 fails with the given error, and frees its result
  void expect_failure(krpc_error_t expected) {
    int32_t result = 0;
    EXPECT_EQ(expected, krpc_TestService_StringToInt32(connection, &result, KRPC_STR("1")));
    EXPECT_EQ(0, live_blocks);
  }

  memory_link link;
  krpc_connection_t connection;
};

}  // namespace

TEST_F(ResultsTest, StringOutOfMemory) {
  // The encoded value and the string
  out_of_memory({2, 'h', 'i'}, 2, [this]() {
    krpc_string_t result = KRPC_STRING_NULL;
    krpc_error_t error = krpc_TestService_Int32ToString(connection, &result, 1);
    if (error == KRPC_OK) EXPECT_STREQ("hi", result.data);
    krpc_free_string(&result);
    return error;
  });
}

TEST_F(ResultsTest, ListOutOfMemory) {
  // The encoded value, the first block of items and the second
  out_of_memory(five_item_list, 3, [this]() {
    krpc_list_int32_t argument = KRPC_NULL_LIST;
    krpc_list_int32_t result = KRPC_NULL_LIST;
    krpc_error_t error = krpc_TestService_IncrementList(connection, &result, &argument);
    if (error == KRPC_OK) {
      EXPECT_EQ(5u, result.size);
      for (size_t i = 0; i < result.size; i++) EXPECT_EQ(static_cast<int32_t>(i), result.items[i]);
    }
    krpc_free_list_int32(&result);
    return error;
  });
}

TEST_F(ResultsTest, DictionaryOutOfMemory) {
  // The encoded value, two blocks of entries and a key for each
  out_of_memory(five_entry_dictionary, 8, [this]() {
    krpc_dictionary_string_int32_t argument = KRPC_NULL_DICTIONARY;
    krpc_dictionary_string_int32_t result = KRPC_NULL_DICTIONARY;
    krpc_error_t error = krpc_TestService_IncrementDictionary(connection, &result, &argument);
    if (error == KRPC_OK) EXPECT_EQ(5u, result.size);
    krpc_free_dictionary_string_int32(&result);
    return error;
  });
}

// A stub frees the encoded value when it does not decode at the return type
TEST_F(ResultsTest, ValueFailsToDecode) {
  queue_result({0x80});
  expect_failure(KRPC_ERROR_ENCODING);
}

// Bytes too long for the buffer fail and empty it, and the error gives the size the value needs
TEST_F(ResultsTest, BufferTooSmall) {
  uint8_t data[2];
  krpc_bytes_t result = KRPC_BYTES_FROM_BUFFER(data, sizeof(data));
  queue_result({2, 1, 2});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("0102")));
  queue_result({3, 1, 2, 3}, 2);
  EXPECT_EQ(KRPC_ERROR_BUFFER_TOO_SMALL,
            krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("010203")));
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(3u, krpc_get_error_info()->needed_size);
  EXPECT_EQ(0, live_blocks);
}

// Bytes cut short by the end of the value fail, and leave the buffer empty
TEST_F(ResultsTest, BytesCutShort) {
  KRPC_BYTES(result, 8);
  queue_result({2, 1, 2});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  queue_result({5, 1, 2}, 2);
  EXPECT_NE(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(0, live_blocks);
}

// A response that fails once its value is decoded
TEST_F(ResultsTest, UnexpectedResponseId) {
  queue_result({2}, 5);
  expect_failure(KRPC_ERROR_CONNECTION);
}

TEST_F(ResultsTest, NullResultWithAValue) {
  queue_result({2}, 1, true);
  expect_failure(KRPC_ERROR_ENCODING);
}

// A null result has an empty value, which needs no memory
TEST_F(ResultsTest, NullResult) {
  queue_result({}, 1, true);
  allocations_left = 0;
  expect_failure(KRPC_ERROR_ENCODING);
}

TEST_F(ResultsTest, RunFunctionFailsToDecode) {
  queue_result({3, 1, 2, 3});
  uint8_t data[2];
  krpc_bytes_t result = KRPC_BYTES_FROM_BUFFER(data, sizeof(data));
  EXPECT_EQ(KRPC_ERROR_BUFFER_TOO_SMALL,
            krpc_run_function(connection, &result, nullptr, 1, nullptr));
  EXPECT_EQ(0, live_blocks);
}

// A heap string from an earlier call keeps its block for a value that fits
TEST_F(ResultsTest, StringReusesBlock) {
  krpc_string_t result = KRPC_STRING_NULL;
  queue_result({5, 'h', 'e', 'l', 'l', 'o'});
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_EQ(6u, result.capacity);
  const char* block = result.data;
  queue_result({2, 'h', 'i'}, 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_EQ(block, result.data);
  EXPECT_EQ(6u, result.capacity);
  EXPECT_STREQ("hi", result.data);
  EXPECT_EQ(1, live_blocks);
  krpc_free_string(&result);
  EXPECT_EQ(0u, result.capacity);
  EXPECT_EQ(0, live_blocks);
}

// Heap bytes from an earlier call keep their block for a value that fits
TEST_F(ResultsTest, BytesReuseBlock) {
  krpc_bytes_t result = KRPC_BYTES_NULL;
  queue_result({3, 1, 2, 3});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("010203")));
  const uint8_t* block = result.data;
  queue_result({1, 4}, 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("04")));
  EXPECT_EQ(block, result.data);
  EXPECT_EQ(3u, result.capacity);
  EXPECT_EQ(1u, result.size);
  EXPECT_EQ(1, live_blocks);
  krpc_free_bytes(&result);
  EXPECT_EQ(0, live_blocks);
}

// A heap string from an earlier call is replaced by a longer value
TEST_F(ResultsTest, StringIntoString) {
  krpc_string_t result = KRPC_STRING_NULL;
  queue_result({2, 'h', 'i'});
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  const std::string longer(40, 'x');
  queue_result(length_prefixed(bytes(longer.begin(), longer.end())), 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_TRUE(guards_intact());
  EXPECT_EQ(longer.size(), result.size);
  EXPECT_STREQ(longer.c_str(), result.data);
  krpc_free_string(&result);
  EXPECT_EQ(0, live_blocks);
}

namespace {
krpc_error_t check_in_if(bool fail) {
  if (fail)
    KRPC_CHECK(KRPC_ERROR_ARGUMENT);
  else
    KRPC_CHECK(KRPC_OK);
  return KRPC_OK;
}
}  // namespace

// A statement macro works as the body of an if with an else
TEST(MacrosTest, CheckInIf) {
  EXPECT_EQ(KRPC_OK, check_in_if(false));
  EXPECT_EQ(KRPC_ERROR_ARGUMENT, check_in_if(true));
}

// A result into borrowed data gets a heap block of its own, and leaves the borrowed data alone
TEST_F(ResultsTest, StringIntoBorrowed) {
  char text[] = "old";
  krpc_string_t result = krpc_string_from_cstr(text);
  queue_result({2, 'h', 'i'});
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_NE(text, result.data);
  EXPECT_TRUE(result.owned);
  EXPECT_STREQ("hi", result.data);
  EXPECT_STREQ("old", text);
  krpc_free_string(&result);
  EXPECT_EQ(0, live_blocks);
}

// Freeing borrowed data empties the variable and frees nothing
TEST_F(ResultsTest, FreeBorrowed) {
  krpc_string_t text = KRPC_STR("abc");
  krpc_free_string(&text);
  EXPECT_EQ(nullptr, text.data);
  EXPECT_EQ(0u, text.size);
  uint8_t buffer[4] = {1, 2, 3, 4};
  krpc_bytes_t bytes = {4, buffer};
  krpc_free_bytes(&bytes);
  EXPECT_EQ(nullptr, bytes.data);
  EXPECT_EQ(0u, bytes.size);
}

// A result into bytes built over a buffer without a capacity gets a heap block of its own
TEST_F(ResultsTest, BytesIntoBorrowed) {
  uint8_t buffer[4] = {9, 9, 9, 9};
  krpc_bytes_t result = {4, buffer};
  queue_result({2, 1, 2});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  EXPECT_NE(buffer, result.data);
  EXPECT_TRUE(result.owned);
  EXPECT_EQ(2u, result.size);
  EXPECT_EQ(9, buffer[0]);
  krpc_free_bytes(&result);
  EXPECT_EQ(0, live_blocks);
}

// A string in a buffer of the caller's is terminated. One too long for it fails and empties it, and
// the error gives the size the value needs.
TEST_F(ResultsTest, StringIntoBuffer) {
  KRPC_STRING(result, 3);
  EXPECT_STREQ("", result.data);
  queue_result({3, 'a', 'b', 'c'});
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_EQ(3u, result.size);
  EXPECT_STREQ("abc", result.data);
  queue_result({4, 'w', 'x', 'y', 'z'}, 2);
  EXPECT_EQ(KRPC_ERROR_BUFFER_TOO_SMALL, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(4u, krpc_get_error_info()->needed_size);
  EXPECT_STREQ("", result.data);
  EXPECT_EQ(krpc_buffer_result, result.data);
  EXPECT_EQ(0, live_blocks);
}

// A string keeps a NUL character, as its size gives its length
TEST_F(ResultsTest, StringWithNul) {
  krpc_string_t result = KRPC_STRING_NULL;
  queue_result({3, 'a', 0, 'b'});
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  EXPECT_EQ(std::string("a\0b", 3), std::string(result.data, result.size));
  krpc_free_string(&result);
  EXPECT_EQ(0, live_blocks);
}

// A string cut short by the end of the value fails, and leaves an empty string
TEST_F(ResultsTest, StringCutShort) {
  krpc_string_t result = KRPC_STRING_NULL;
  queue_result({10, 'h', 'i'});
  EXPECT_NE(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  ASSERT_NE(nullptr, result.data);
  EXPECT_EQ(0u, result.size);
  EXPECT_STREQ("", result.data);
  krpc_free_string(&result);
  EXPECT_EQ(0, live_blocks);
}

// A length past the end of the value fails, with no allocation of that size
TEST_F(ResultsTest, StringLengthPastEnd) {
  krpc_string_t result = KRPC_STRING_NULL;
  queue_result({0xff, 0xff, 0xff, 0xff, 0x0f, 'h', 'i'});
  EXPECT_EQ(KRPC_ERROR_ENCODING, krpc_TestService_Int32ToString(connection, &result, 1));
  ASSERT_NE(nullptr, result.data);
  EXPECT_EQ(0u, result.size);
  EXPECT_STREQ("", result.data);
  krpc_free_string(&result);
  EXPECT_EQ(0, live_blocks);
}

// Freeing a string in a buffer of the caller's empties it and keeps the buffer
TEST_F(ResultsTest, FreeStringInBuffer) {
  KRPC_STRING(result, 8);
  queue_result({2, 'h', 'i'});
  ASSERT_EQ(KRPC_OK, krpc_TestService_Int32ToString(connection, &result, 1));
  krpc_free_string(&result);
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(krpc_buffer_result, result.data);
  EXPECT_STREQ("", result.data);
  EXPECT_EQ(9u, result.capacity);
}

// A list from an earlier call grows past its first block
TEST_F(ResultsTest, ListIntoList) {
  krpc_list_int32_t argument = KRPC_NULL_LIST;
  krpc_list_int32_t result = KRPC_NULL_LIST;
  queue_result(list_of(1));
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementList(connection, &result, &argument));
  const uint8_t size = 3 * KRPC_ALLOC_BLOCK_SIZE;
  queue_result(list_of(size), 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementList(connection, &result, &argument));
  EXPECT_TRUE(guards_intact());
  ASSERT_EQ(size, result.size);
  for (size_t i = 0; i < result.size; i++) EXPECT_EQ(static_cast<int32_t>(i), result.items[i]);
  krpc_free_list_int32(&result);
  EXPECT_EQ(0, live_blocks);
}

// A dictionary from an earlier call grows, and the keys it holds are freed as it is decoded into
TEST_F(ResultsTest, DictionaryIntoDictionary) {
  krpc_dictionary_string_int32_t argument = KRPC_NULL_DICTIONARY;
  krpc_dictionary_string_int32_t result = KRPC_NULL_DICTIONARY;
  queue_result({0x0a, 7, 0x0a, 2, 1, 'z', 0x12, 1, 2});
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementDictionary(connection, &result, &argument));
  queue_result(five_entry_dictionary, 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementDictionary(connection, &result, &argument));
  EXPECT_TRUE(guards_intact());
  ASSERT_EQ(5u, result.size);
  for (size_t i = 0; i < result.size; i++)
    EXPECT_EQ(std::string(1, static_cast<char>('a' + i)), result.entries[i].key.data);
  // Freeing the dictionary frees its keys
  krpc_free_dictionary_string_int32(&result);
  EXPECT_EQ(0, live_blocks);
}

// A shorter dictionary frees the keys of the entries it no longer holds
TEST_F(ResultsTest, DictionaryIntoShorterDictionary) {
  krpc_dictionary_string_int32_t argument = KRPC_NULL_DICTIONARY;
  krpc_dictionary_string_int32_t result = KRPC_NULL_DICTIONARY;
  queue_result(five_entry_dictionary);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementDictionary(connection, &result, &argument));
  queue_result({0x0a, 7, 0x0a, 2, 1, 'z', 0x12, 1, 2}, 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementDictionary(connection, &result, &argument));
  ASSERT_EQ(1u, result.size);
  EXPECT_STREQ("z", result.entries[0].key.data);
  krpc_free_dictionary_string_int32(&result);
  EXPECT_EQ(0, live_blocks);
}

// A list from an earlier call keeps its array for a shorter value
TEST_F(ResultsTest, ListReusesArray) {
  krpc_list_int32_t argument = KRPC_NULL_LIST;
  krpc_list_int32_t result = KRPC_NULL_LIST;
  queue_result(five_item_list);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementList(connection, &result, &argument));
  EXPECT_TRUE(result.owned);
  const size_t capacity = result.capacity;
  EXPECT_LE(5u, capacity);
  const int32_t* items = result.items;
  queue_result(list_of(2), 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementList(connection, &result, &argument));
  EXPECT_EQ(items, result.items);
  EXPECT_EQ(capacity, result.capacity);
  EXPECT_EQ(2u, result.size);
  EXPECT_EQ(1, live_blocks);
  krpc_free_list_int32(&result);
  EXPECT_EQ(0u, result.capacity);
  EXPECT_EQ(0, live_blocks);
}

// A list goes into an array of the caller's, which a free empties and keeps
TEST_F(ResultsTest, ListIntoArray) {
  int32_t array[6] = {-1, -1, -1, -1, -1, -1};
  krpc_list_int32_t argument = KRPC_NULL_LIST;
  krpc_list_int32_t result = KRPC_LIST_FROM_BUFFER(array, 6);
  queue_result(five_item_list);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementList(connection, &result, &argument));
  EXPECT_EQ(array, result.items);
  ASSERT_EQ(5u, result.size);
  for (size_t i = 0; i < result.size; i++) EXPECT_EQ(static_cast<int32_t>(i), array[i]);
  EXPECT_EQ(0, live_blocks);
  krpc_free_list_int32(&result);
  EXPECT_EQ(array, result.items);
  EXPECT_EQ(6u, result.capacity);
  EXPECT_EQ(0u, result.size);
}

// A list too long for an array of the caller's fails and empties it, and the error gives the
// number of items the value needs
TEST_F(ResultsTest, ListArrayTooSmall) {
  int32_t array[3];
  krpc_list_int32_t argument = KRPC_NULL_LIST;
  krpc_list_int32_t result = KRPC_LIST_FROM_BUFFER(array, 3);
  queue_result(five_item_list);
  EXPECT_EQ(KRPC_ERROR_BUFFER_TOO_SMALL,
            krpc_TestService_IncrementList(connection, &result, &argument));
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(array, result.items);
  EXPECT_EQ(5u, krpc_get_error_info()->needed_size);
  EXPECT_EQ(0, live_blocks);
}

// A result into a list built over an array without a capacity gets an array of its own, and
// leaves the borrowed array alone
TEST_F(ResultsTest, ListIntoBorrowed) {
  int32_t array[2] = {7, 8};
  krpc_list_int32_t argument = KRPC_NULL_LIST;
  krpc_list_int32_t result = {2, array, 0, false};
  queue_result(five_item_list);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementList(connection, &result, &argument));
  EXPECT_NE(array, result.items);
  EXPECT_TRUE(result.owned);
  EXPECT_EQ(5u, result.size);
  EXPECT_EQ(7, array[0]);
  EXPECT_EQ(8, array[1]);
  krpc_free_list_int32(&result);
  EXPECT_EQ(0, live_blocks);
  // Freeing a borrowed list frees nothing
  krpc_list_int32_t borrowed = {2, array, 0, false};
  krpc_free_list_int32(&borrowed);
  EXPECT_EQ(nullptr, borrowed.items);
  EXPECT_EQ(0u, borrowed.size);
}

// A dictionary goes into an array of the caller's, whose entries can hold anything before the call
TEST_F(ResultsTest, DictionaryIntoArray) {
  krpc_dictionary_entry_string_int32_t entries[5];
  std::memset(static_cast<void*>(entries), 0xa5, sizeof(entries));
  krpc_dictionary_string_int32_t argument = KRPC_NULL_DICTIONARY;
  krpc_dictionary_string_int32_t result = KRPC_DICTIONARY_FROM_BUFFER(entries, 5);
  queue_result(five_entry_dictionary);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementDictionary(connection, &result, &argument));
  EXPECT_EQ(entries, result.entries);
  ASSERT_EQ(5u, result.size);
  for (size_t i = 0; i < result.size; i++)
    EXPECT_EQ(std::string(1, static_cast<char>('a' + i)), result.entries[i].key.data);
  krpc_free_dictionary_string_int32(&result);
  EXPECT_EQ(entries, result.entries);
  EXPECT_EQ(0, live_blocks);
}

// The allocations a call makes
int allocations(const std::function<void()>& call) {
  const int budget = 1000;
  allocations_left = budget;
  call();
  const int made = budget - allocations_left;
  allocations_left = -1;
  return made;
}

// A length-delimited field with the tag
bytes field(uint8_t tag, const bytes& data) {
  bytes value = length_prefixed(data);
  value.insert(value.begin(), tag);
  return value;
}

// An encoded string
bytes string_value(const std::string& s) { return length_prefixed(bytes(s.begin(), s.end())); }

// A list of the strings
bytes string_list(const std::vector<std::string>& strings) {
  bytes value;
  for (const auto& s : strings) {
    bytes item = field(0x0a, string_value(s));
    value.insert(value.end(), item.begin(), item.end());
  }
  return value;
}

// A list reuses the blocks the strings of an earlier call hold, and frees the ones past its size
TEST_F(ResultsTest, ListOfStringsReusesBlocks) {
  krpc_list_string_t argument = KRPC_NULL_LIST;
  krpc_list_string_t result = KRPC_NULL_LIST;
  queue_result(string_list({"abc", "de", "f"}));
  ASSERT_EQ(KRPC_OK, krpc_TestService_EmptyListDefault(connection, &result, &argument));
  const char* first = result.items[0].data;
  const char* second = result.items[1].data;
  const int blocks = live_blocks;
  // The one allocation is the copy of the encoded result
  queue_result(string_list({"xy", "z"}), 2);
  EXPECT_EQ(1, allocations([&]() {
              ASSERT_EQ(KRPC_OK, krpc_TestService_EmptyListDefault(connection, &result, &argument));
            }));
  ASSERT_EQ(2u, result.size);
  EXPECT_EQ(first, result.items[0].data);
  EXPECT_EQ(second, result.items[1].data);
  EXPECT_STREQ("xy", result.items[0].data);
  EXPECT_STREQ("z", result.items[1].data);
  EXPECT_EQ(blocks - 1, live_blocks);
  krpc_free_list_string(&result);
  EXPECT_EQ(0, live_blocks);
}

// A list that fails to decode part way frees the strings of the earlier call past the items it
// decoded
TEST_F(ResultsTest, ListOfStringsFailsPartWay) {
  krpc_list_string_t argument = KRPC_NULL_LIST;
  krpc_list_string_t result = KRPC_NULL_LIST;
  queue_result(string_list({"abc", "de", "f"}));
  ASSERT_EQ(KRPC_OK, krpc_TestService_EmptyListDefault(connection, &result, &argument));
  bytes truncated = string_list({"xy"});
  truncated.insert(truncated.end(), {0x0a, 5, 4, 'a'});
  queue_result(truncated, 2);
  EXPECT_NE(KRPC_OK, krpc_TestService_EmptyListDefault(connection, &result, &argument));
  EXPECT_GE(2u, result.size);
  krpc_free_list_string(&result);
  EXPECT_EQ(0, live_blocks);
}

// An entry of a dictionary of lists
bytes nested_entry(char key, uint8_t items) {
  bytes entry = field(0x0a, string_value(std::string(1, key)));
  bytes list = field(0x12, list_of(items));
  entry.insert(entry.end(), list.begin(), list.end());
  return field(0x0a, entry);
}

// A dictionary of lists reuses the keys and the arrays of the lists of an earlier call
TEST_F(ResultsTest, NestedCollectionReusesBlocks) {
  krpc_dictionary_string_list_int32_t argument = KRPC_NULL_DICTIONARY;
  krpc_dictionary_string_list_int32_t result = KRPC_NULL_DICTIONARY;
  bytes first = nested_entry('a', 3);
  bytes second = nested_entry('b', 2);
  first.insert(first.end(), second.begin(), second.end());
  queue_result(first);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementNestedCollection(connection, &result, &argument));
  const char* key = result.entries[0].key.data;
  const int32_t* items = result.entries[0].value.items;
  const int blocks = live_blocks;
  // The one allocation is the copy of the encoded result
  queue_result(nested_entry('c', 1), 2);
  EXPECT_EQ(1, allocations([&]() {
              ASSERT_EQ(KRPC_OK,
                        krpc_TestService_IncrementNestedCollection(connection, &result, &argument));
            }));
  ASSERT_EQ(1u, result.size);
  EXPECT_EQ(key, result.entries[0].key.data);
  EXPECT_STREQ("c", result.entries[0].key.data);
  EXPECT_EQ(items, result.entries[0].value.items);
  ASSERT_EQ(1u, result.entries[0].value.size);
  EXPECT_EQ(0, result.entries[0].value.items[0]);
  // The key and the array of the second entry are freed
  EXPECT_EQ(blocks - 2, live_blocks);
  krpc_free_dictionary_string_list_int32(&result);
  EXPECT_EQ(0, live_blocks);
}

// A nullable string reuses the block of an earlier value, and a null frees it
TEST_F(ResultsTest, NullableStringReusesBlock) {
  krpc_nullable_string_t value = {};
  const auto decode = [&value](bytes data) {
    pb_istream_t stream = pb_istream_from_buffer(data.data(), data.size());
    return krpc_decode_nullable_string(&stream, &value);
  };
  ASSERT_EQ(KRPC_OK, decode({1, 3, 'a', 'b', 'c'}));
  const char* block = value.value.data;
  // A value that fits allocates nothing
  EXPECT_EQ(0, allocations([&]() { ASSERT_EQ(KRPC_OK, decode({1, 2, 'x', 'y'})); }));
  EXPECT_TRUE(value.has_value);
  EXPECT_EQ(block, value.value.data);
  EXPECT_STREQ("xy", value.value.data);
  EXPECT_EQ(1, live_blocks);
  ASSERT_EQ(KRPC_OK, decode({0}));
  EXPECT_FALSE(value.has_value);
  EXPECT_EQ(0, live_blocks);
}

// An entry whose list is empty omits it, and the list of the earlier call is emptied
TEST_F(ResultsTest, NestedCollectionEmptiedWhenOmitted) {
  krpc_dictionary_string_list_int32_t argument = KRPC_NULL_DICTIONARY;
  krpc_dictionary_string_list_int32_t result = KRPC_NULL_DICTIONARY;
  queue_result(nested_entry('a', 3));
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementNestedCollection(connection, &result, &argument));
  queue_result(field(0x0a, field(0x0a, string_value("a"))), 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_IncrementNestedCollection(connection, &result, &argument));
  ASSERT_EQ(1u, result.size);
  EXPECT_STREQ("a", result.entries[0].key.data);
  EXPECT_EQ(0u, result.entries[0].value.size);
  krpc_free_dictionary_string_list_int32(&result);
  EXPECT_EQ(0, live_blocks);
}

// Bytes in a buffer of the caller's take the received length, and the buffer keeps its size
TEST_F(ResultsTest, BytesIntoBuffer) {
  KRPC_BYTES(result, 8);
  queue_result({3, 1, 2, 3});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  EXPECT_EQ(bytes({1, 2, 3}), bytes(result.data, result.data + result.size));
  queue_result({5, 1, 2, 3, 4, 5}, 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  EXPECT_EQ(bytes({1, 2, 3, 4, 5}), bytes(result.data, result.data + result.size));
  EXPECT_EQ(0, live_blocks);
}

// Freeing bytes in a buffer of the caller's empties them and keeps the buffer
TEST_F(ResultsTest, FreeBytesInBuffer) {
  KRPC_BYTES(result, 8);
  queue_result({3, 1, 2, 3});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  krpc_free_bytes(&result);
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(krpc_buffer_result, result.data);
  EXPECT_EQ(8u, result.capacity);
  EXPECT_EQ(0, live_blocks);
}

// Bytes on the heap from an earlier call are replaced by a longer value, and keep their block for
// an empty one
TEST_F(ResultsTest, BytesIntoBytes) {
  krpc_bytes_t result = KRPC_BYTES_NULL;
  queue_result({3, 1, 2, 3});
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  const bytes longer(20, 7);
  queue_result(length_prefixed(longer), 2);
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  EXPECT_TRUE(guards_intact());
  EXPECT_EQ(longer, bytes(result.data, result.data + result.size));
  const uint8_t* block = result.data;
  queue_result({0}, 3);
  ASSERT_EQ(KRPC_OK, krpc_TestService_HexStringToBytes(connection, &result, KRPC_STR("")));
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(block, result.data);
  krpc_free_bytes(&result);
  EXPECT_EQ(nullptr, result.data);
  EXPECT_EQ(0, live_blocks);
}

// A null result empties the variable of an earlier call, and frees what it holds on the heap
TEST_F(ResultsTest, NullResultEmpties) {
  bool is_null = false;
  uint32_t number = 0;
  queue_result({5});
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableUInt(connection, &number, &is_null, nullptr));
  queue_result({}, 2, true);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableUInt(connection, &number, &is_null, nullptr));
  EXPECT_TRUE(is_null);
  EXPECT_EQ(0u, number);

  krpc_string_t string = KRPC_STRING_NULL;
  queue_result({2, 'h', 'i'}, 3);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableString(connection, &string, nullptr, nullptr));
  queue_result({}, 4, true);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableString(connection, &string, nullptr, nullptr));
  EXPECT_EQ(nullptr, string.data);
  EXPECT_EQ(0u, string.size);

  krpc_list_int32_t list = KRPC_NULL_LIST;
  queue_result(list_of(3), 5);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableList(connection, &list, nullptr, nullptr));
  queue_result({}, 6, true);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableList(connection, &list, nullptr, nullptr));
  EXPECT_EQ(0u, list.size);
  EXPECT_EQ(nullptr, list.items);

  KRPC_BYTES(buffer, 8);
  queue_result({3, 1, 2, 3}, 7);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableBytes(connection, &buffer, nullptr, nullptr));
  queue_result({}, 8, true);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableBytes(connection, &buffer, nullptr, nullptr));
  EXPECT_EQ(0u, buffer.size);
  EXPECT_EQ(krpc_buffer_buffer, buffer.data);

  krpc_tuple_int32_int64_t tuple = {};
  queue_result({0x0a, 1, 2, 0x0a, 1, 4}, 9);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableTuple(connection, &tuple, nullptr, nullptr));
  EXPECT_EQ(1, tuple.e0);
  queue_result({}, 10, true);
  ASSERT_EQ(KRPC_OK, krpc_TestService_EchoNullableTuple(connection, &tuple, nullptr, nullptr));
  EXPECT_EQ(0, tuple.e0);
  EXPECT_EQ(0, tuple.e1);
  EXPECT_EQ(0, live_blocks);
}

// A null value empties the result of an earlier run
TEST_F(ResultsTest, RunFunctionNullValue) {
  krpc_bytes_t result = KRPC_BYTES_NULL;
  queue_result({3, 1, 2, 3});
  ASSERT_EQ(KRPC_OK, krpc_run_function(connection, &result, nullptr, 1, nullptr));
  queue_result({}, 2, true);
  ASSERT_EQ(KRPC_OK, krpc_run_function(connection, &result, nullptr, 1, nullptr));
  EXPECT_EQ(0u, result.size);
  EXPECT_EQ(0, live_blocks);
}
