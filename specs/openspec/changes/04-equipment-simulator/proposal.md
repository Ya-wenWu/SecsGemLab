# Change 04: Equipment simulator

## Why
Verification must not depend on real equipment or a Windows-only vendor tool. We need an equipment (HSMS passive) that behaves like the tutorial's Generic Equipment Simulator and can be scripted and fault-injected.

## What changes
- `EquipmentSimulator` listens passively, answers the lifecycle and report-configuration messages, and emits S6F11 when a status is set.
- Scriptable: set status 1-6 on demand, timed sequences, and fault injection.
- Runs in-process (tests, server) or standalone via the Console (`equipment` command).

## Impact
- New capability `equipment-simulator`. Reuses the driver definition from change 02.
