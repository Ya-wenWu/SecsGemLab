# Design: robot-simulator

## Behaviour
- Listen Node: accepts TMSCT scripts (validates a small safe subset: syntax markers, queue tags), echoes IDs, answers TMSTA 00/01, handles priority commands, can reply CPERR codes on demand.
- Ethernet Slave: publishes a configurable state at a configurable rate (default 10 Hz in tests to stay fast), answers request modes, enforces read-only items and reply codes 00-07.
- Fault injection: drop reply, delay reply, bad checksum, split packets across reads, close connection.
- **It does not simulate motion physics**; it only moves numbers on a timeline.

## Decisions
D1 Uses the Protocol codec (same code as clients), plus independent golden packets taken from the manual examples to avoid a shared bug. D2 `TimeProvider` for deterministic tests. D3 Loopback only by default.
