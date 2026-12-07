# Change 08: Simulation and verification

## Why
The request is to be able to *simulate and verify results*. Individual unit tests are not enough; we need repeatable end-to-end scenarios proving the whole chain (simulator -> HSMS -> driver -> controller -> API -> UI).

## What changes
- A scenario catalogue with expected outcomes, run by a single command and in CI.
- Integration test suite with real loopback TCP.
- Message-level golden files (SML) and a verification report artifact.
- Optional manual checklist against the vendor's Generic Equipment Simulator.

## Impact
- New capability `simulation-verification`; new CI job `e2e` (integration tests + report upload).
