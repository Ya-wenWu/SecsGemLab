# Change 03: ethernet-slave-client

## Why
The Ethernet Slave (port 5891) streams robot state at about 100 Hz and allows reading and writing data-table items.

## What changes
- Async TCP client for TMSVR: receive state items in string/JSON/binary modes, request item values (modes 11-13), write items, map reply codes 00-07.
- Typed state snapshot (joint angles, tool pose, errors, I/O) built from received items.
