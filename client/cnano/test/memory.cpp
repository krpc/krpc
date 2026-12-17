#include "memory.h"

#include <cstddef>
#include <cstdint>
#include <cstdlib>
#include <cstring>
#include <map>

namespace memory {

int live_blocks = 0;
int allocations_left = -1;

}  // namespace memory

namespace {

// Guard bytes follow each block, so a test can check that a write stayed within its block
const size_t guard_size = 64;
const uint8_t guard = 0xab;

// The size of each block in use
std::map<void*, size_t> sizes;

void* guarded(void* block, size_t size) {
  if (block == nullptr) return nullptr;
  memset(static_cast<uint8_t*>(block) + size, guard, guard_size);
  sizes[block] = size;
  return block;
}

void* allocated(void* block, size_t size) {
  if (block != nullptr) memory::live_blocks++;
  return guarded(block, size);
}

bool allocation_fails() {
  if (memory::allocations_left < 0) return false;
  memory::allocations_left--;
  return memory::allocations_left < 0;
}

}  // namespace

bool memory::guards_intact() {
  for (const auto& [block, size] : sizes) {
    const auto* bytes = static_cast<const uint8_t*>(block) + size;
    for (size_t i = 0; i < guard_size; i++)
      if (bytes[i] != guard) return false;
  }
  return true;
}

extern "C" {

void* krpc_malloc(size_t size) {
  return allocation_fails() ? nullptr : allocated(malloc(size + guard_size), size);
}

void* krpc_calloc(size_t num, size_t size) {
  return allocation_fails() ? nullptr : allocated(calloc(1, num * size + guard_size), num * size);
}

void* krpc_recalloc(void* ptr, size_t num, size_t inc, size_t size) {
  if (allocation_fails()) return nullptr;
  // NOLINTNEXTLINE(bugprone-suspicious-realloc-usage)
  auto* block = static_cast<uint8_t*>(realloc(ptr, (num + inc) * size + guard_size));
  if (block == nullptr) return nullptr;
  if (ptr == nullptr) memory::live_blocks++;
  sizes.erase(ptr);
  memset(block + (num * size), 0, inc * size);
  return guarded(block, (num + inc) * size);
}

void krpc_free(void* ptr) {
  if (ptr != nullptr) memory::live_blocks--;
  sizes.erase(ptr);
  free(ptr);
}
}
