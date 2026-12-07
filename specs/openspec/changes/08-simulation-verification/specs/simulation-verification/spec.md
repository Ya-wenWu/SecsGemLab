# Capability: simulation-verification

## ADDED Requirements

### Requirement: End-to-end scenarios
The project SHALL provide executable scenarios that exercise simulator, HSMS, host driver and state controller together, and SHALL run them in CI.

#### Scenario: Happy path
- WHEN scenario SC-01 runs
- THEN the driver SHALL reach Running, an S6F11 for CEID 1000 SHALL be acknowledged with S6F12 ACKC6 0 and the E10 state SHALL be Productive

#### Scenario: Status table
- WHEN SC-02 runs
- THEN the E10 history SHALL equal Nonscheduled, UnscheduledDown, ScheduledDown, Engineering, Standby, Productive for status inputs 1-6

### Requirement: Failure-path coverage
Scenarios SHALL cover communication refusal, reply loss, setup rejection, disconnect, malformed events and unknown values.

#### Scenario: Reply loss
- WHEN SC-05 drops the first S1F14
- THEN the driver SHALL time out after T3, reconnect and reach Running

#### Scenario: Setup rejection
- WHEN SC-06 rejects S2F33
- THEN the trace SHALL contain no S2F35 and the driver SHALL report `SetupFailed(DefineReport)`

### Requirement: Wire-level assertions
Scenarios SHALL assert on the SECS messages observed, not only on internal state.

#### Scenario: Message order
- WHEN SC-01 completes
- THEN the trace SHALL contain, in order, S1F13, S1F14, S1F17, S1F18, S2F33, S2F34, S2F33, S2F34, S2F35, S2F36, S2F37, S2F38, S6F11, S6F12

### Requirement: Determinism
Tests SHALL NOT depend on fixed sleeps, fixed ports or wall-clock time, and SHALL NOT be retried to pass.

#### Scenario: Parallel runs
- WHEN the suite runs with parallel test execution
- THEN every test SHALL pass because each owns its own simulator on an OS-assigned port

### Requirement: Verification report
Each run SHALL produce a machine-readable and a human-readable report listing each scenario, its result, duration and observed trace.

#### Scenario: CI artifact
- WHEN the `e2e` job finishes
- THEN `verification-report.json` and a Markdown summary SHALL be attached to the run

### Requirement: Real connection to any target
The scenarios SHALL run over a real HSMS TCP connection against any target selected only by address, without code or scenario changes.

#### Scenario: Vendor simulator
- GIVEN the vendor Generic Equipment Simulator listening passively on 127.0.0.1:5000
- WHEN `scenario run SC-01 --address 127.0.0.1:5000` is executed
- THEN the driver SHALL complete the lifecycle and the report SHALL show the observed S/F sequence and the E10 state

#### Scenario: Report records the target
- WHEN any scenario finishes
- THEN the report SHALL contain the target address and whether it was our simulator or an external target
