## client/python

- Fix `Stream.wait` returning instead of raising, in a thread that has already read the error that ended the stream
  (#1528)
