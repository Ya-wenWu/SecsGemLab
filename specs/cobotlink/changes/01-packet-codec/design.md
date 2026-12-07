# Design: packet-codec

## API (Protocol, no I/O)
`Packet(Header, Data)`; `PacketEncoder.Encode(Packet) -> byte[]`; `PacketDecoder.Feed(ReadOnlySpan<byte>)` yields `Packet` or `PacketError(kind)`; `Checksum.Compute(ReadOnlySpan<byte>)`.

## Rules
- Checksum: XOR of bytes strictly between `$` and `*`; two uppercase hex digits (verified on manual examples).
- LENGTH counts DATA bytes in UTF-8, so multi-byte characters change it.
- DATA may contain commas, so only the first two commas are structural; the last field is delimited by LENGTH, not by a search for `,*`.
- Limits: max packet 1 MiB; decoder buffer bounded; malformed input never throws on the hot path, it returns a typed error.

## Decisions
D1 span-based, allocation-light. D2 decoder is a state machine fed by arbitrary chunks. D3 error kinds mirror the robot's own packet error categories (packet, checksum, header, data) so the client can map CPERR replies.
