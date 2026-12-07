# Change 08: Simulation and verification

## Why
The request is to be able to *simulate and verify results*. Individual unit tests are not enough; we need repeatable end-to-end scenarios proving the whole chain (simulator -> HSMS -> driver -> controller -> API -> UI).

## What changes
- **Primary acceptance: a real HSMS TCP connection** from the host driver to the target equipment settings; the same scenarios run against our simulator (CI), the vendor Generic Equipment Simulator, or real equipment by changing only the address.
- A scenario catalogue with expected outcomes, run by a single command and in CI.
- Integration test suite with real loopback TCP.
- Message-level golden files (SML) and a verification report artifact.
- Optional manual checklist against the vendor's Generic Equipment Simulator.

## Impact
- New capability `simulation-verification`; new CI job `e2e` (integration tests + report upload).
