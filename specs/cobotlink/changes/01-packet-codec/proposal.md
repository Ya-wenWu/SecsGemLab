# Change 01: packet-codec

## Why
Both robot interfaces use the same framed text packet. A pure, well-tested codec is the foundation for every client and for the simulator.

## What changes
- Encode and decode `$HEADER,LENGTH,DATA,*CS\r\n`, compute and verify the XOR checksum, parse LENGTH in decimal/hex/binary, and parse CPERR error packets.
- Streaming decoder that handles partial reads and several packets in one read.
