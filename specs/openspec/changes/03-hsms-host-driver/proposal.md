# Change 03: HSMS host driver

## Why
This is the real HSMS TCP client of the programme. It runs inside the .NET backend (browsers cannot open TCP) and connects to the equipment address from the driver definition: the tutorial's equipment, our simulator, or real equipment.

The host (active) side must connect to equipment, establish communications, go ON-LINE, configure event reports from the driver definition and receive events. Today only S1F13/S1F14 exists, and it is incomplete per SEMI E5.

## What changes
- `HostDriver` runs the lifecycle and the setup sequence from the reference scenario.
- Receives `S6F11`, maps values using the definition, replies `S6F12`.
- Exposes events to subscribers; automatic reconnect with backoff.
- Fix S1F14 to carry COMMACK.

## Impact
- New capability `host-driver`. Modifies the S1F13/S1F14 message shape (behaviour change; tests updated).
