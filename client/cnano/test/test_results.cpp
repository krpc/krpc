// The heap use of a call's result, when the call succeeds and when it fails

#include <krpc_cnano.h>
#include <krpc_cnano/functions.h>
#include <services/test_service.h>

#include <cstdint>
#include <functional>
#include <vector>

#include "gtest/gtest.h"
#include "memory.h"
#include "memory_link.h"

namespace {

using memory::allocations_left;
using memory::live_blocks;
using bytes = std::vector<uint8_t>;

bool encode_value(pb_ostream_t* stream, const pb_field_t* field, void* const* arg) {
  const auto* value = static_cast<const bytes*>(*arg);
  return pb_encode_tag_for_field(stream, field) &&
         pb_encode_string(stream, value->data(), value->size());
}

// Five items, one more than a block holds, so that the decoder grows the collection
const bytes five_item_list = {0x0a, 1, 2, 0x0a, 1, 4, 0x0a, 1, 6, 0x0a, 1, 8, 0x0a, 1, 10};

// Five entries with the keys a to e
const bytes five_entry_dictionary = {
    0x0a, 7, 0x0a, 2, 1, 'a', 0x12, 1, 2,   //
    0x0a, 7, 0x0a, 2, 1, 'b', 0x12, 1, 4,   //
    0x0a, 7, 0x0a, 2, 1, 'c', 0x12, 1, 6,   //
    0x0a, 7, 0x0a, 2, 1, 'd', 0x12, 1, 8,   //
    0x0a, 7, 0x0a, 2, 1, 'e', 0x12, 1, 10,  //
};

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
    EXPECT_EQ(expected, krpc_TestService_StringToInt32(connection, &result, "1"));
    EXPECT_EQ(0, live_blocks);
  }

  memory_link link;
  krpc_connection_t connection;
};

}  // namespace

TEST_F(ResultsTest, StringOutOfMemory) {
  // The encoded value and the string
  out_of_memory({2, 'h', 'i'}, 2, [this]() {
    char* result = nullptr;
    krpc_error_t error = krpc_TestService_Int32ToString(connection, &result, 1);
    if (error == KRPC_OK) EXPECT_STREQ("hi", result);
    krpc_free(result);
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
      for (size_t i = 0; i < result.size; i++)
        EXPECT_EQ(static_cast<int32_t>(i) + 1, result.items[i]);
    }
    KRPC_FREE_LIST(result);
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
    for (size_t i = 0; i < result.size; i++) krpc_free(result.entries[i].key);
    KRPC_FREE_DICTIONARY(result);
    return error;
  });
}

// A stub frees the encoded value when it does not decode at the return type
TEST_F(ResultsTest, ValueFailsToDecode) {
  queue_result({0x80});
  expect_failure(KRPC_ERROR_ENCODING);
}

TEST_F(ResultsTest, BufferTooSmall) {
  queue_result({3, 1, 2, 3});
  uint8_t data[2];
  krpc_bytes_t result = KRPC_BYTES_FROM_BUFFER(data, sizeof(data));
  EXPECT_EQ(KRPC_ERROR_BUFFER_TOO_SMALL,
            krpc_TestService_HexStringToBytes(connection, &result, "010203"));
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
