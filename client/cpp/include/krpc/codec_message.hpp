#pragma once

#include <cstddef>
#include <deque>

namespace krpc {

/** The message a collection or structure codec builds or parses its items in. Internal to the
    codecs in encoder.hpp and decoder.hpp, outside the client's compatibility guarantee.

    The messages are kept between calls, and each one is cleared as a codec takes it. Clearing
    reuses the storage of the items it held last time, where a message made for each call goes
    to the allocator for every item. There is one per thread, as the thread that reads stream
    updates runs the codecs too. There is one per nesting depth, as a structure can hold a list
    of itself, and the inner call would otherwise clear the message of the outer call. */
template <typename M>
class CodecMessage {
 public:
  CodecMessage() : message_(acquire()) {}
  ~CodecMessage() { --depth(); }
  CodecMessage(const CodecMessage&) = delete;
  CodecMessage& operator=(const CodecMessage&) = delete;

  M& operator*() const { return message_; }
  M* operator->() const { return &message_; }

 private:
  // A deque keeps its elements in place as it grows, so an outer call's reference stays valid
  static std::deque<M>& messages() {
    static thread_local std::deque<M> messages;
    return messages;
  }

  static std::size_t& depth() {
    static thread_local std::size_t depth = 0;
    return depth;
  }

  static M& acquire() {
    std::deque<M>& all = messages();
    std::size_t& level = depth();
    if (level == all.size()) all.emplace_back();
    M& message = all[level++];
    message.Clear();
    return message;
  }

  M& message_;
};

}  // namespace krpc
