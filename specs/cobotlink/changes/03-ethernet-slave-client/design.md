# Design: ethernet-slave-client

## API
`EthernetSlaveClient.ConnectAsync(host, port=5891)`, `ReadItemsAsync(names)`, `WriteItemAsync(name, value)`, `IAsyncEnumerable<RobotStateUpdate> Updates`, `RobotSnapshot Current`.

## Rules (from the manual)
- DATA is `ID,MODE,CONTENT`. Mode 0 is the server reply to a write with a two-digit code: 00 ok, 01 not supported, 02 write not permitted for this IP, 03 format mismatch, 04 item not found, 05 read-only, 06 wrong robot mode, 07 type/size mismatch.
- Modes 1, 2, 3 carry binary, `Item=Value` string, and JSON content; 11, 12, 13 are the matching request forms.
- Item names and types are data, not code: a table (`items.json`) lists them, so firmware differences need no code change.

## Decisions
D1 Implement string and JSON modes first (human-checkable), binary later behind the same interface after the manual's binary layout is read. D2 State updates are conflated (latest wins) for slow consumers to avoid unbounded queues at 100 Hz. D3 Writes are opt-in (`AllowWrite`).
