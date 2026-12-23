# Handling messages (`BasicServiceConsumer`)

## Concurrency

A service handles up to `RabbitMQ:MaxConcurrency` messages at once (default 8; 1 handles them one by one).

- **Reads** run side by side: `INFRA` messages, and actions whose name starts with `List`, `Get`, `Search`, `Resolve`,
  `Options` or `Count`. Such an action must not write.
- **Everything else** runs one after the other, in arrival order, while reads go on. A service can check then write
  without another message of the same process slipping in between.

Override `IsReadOnly` in the service's consumer to add its other reads. A write must not wait, over RPC, for a write of a
service that may itself be waiting for a write of the first one.

The order only holds inside one process: before running two instances of a service, its rules need database constraints.

## Acknowledgement

A message is acknowledged once handled and answered, errors included.

An exception with a 4xx status (`BadRequestException`, `ForbiddenException`, `NotFoundException`...) is a **refusal**: its
status travels in the answer, the Gateway returns it, and neither logs nor metrics count it as an error. Anything else is a
failure, returned as a 500 and logged with its stack trace.

- **Stop**: started messages get 7 s to finish; the others stay in the queue for the next instance.
- **Crash**: unfinished messages are delivered again. A write that was saved just before the crash can then run twice.
- **Lost connection**: messages are delivered again, and those this process already took are skipped (by correlation id).

A request can run after its caller timed out, as before.
