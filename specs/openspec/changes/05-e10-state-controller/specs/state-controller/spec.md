# Capability: state-controller

## ADDED Requirements

### Requirement: Status to E10 mapping
The controller SHALL map the configured status variable value of the configured event to an E10 state.

#### Scenario: Tutorial mapping
- WHEN status values 1, 2, 3, 4, 5, 6 are applied in turn
- THEN the resulting states SHALL be Nonscheduled, UnscheduledDown, ScheduledDown, Engineering, Standby, Productive

#### Scenario: Engineering example
- WHEN event 1000 arrives with variable 2011 = 4
- THEN the current state SHALL become Engineering

### Requirement: Unknown values
The controller SHALL apply the configured `onUnknown` policy, defaulting to Reject.

#### Scenario: Reject
- GIVEN current state Productive and policy Reject
- WHEN status 9 arrives
- THEN the state SHALL remain Productive, the result SHALL be Rejected and a warning SHALL be emitted

#### Scenario: Fallback
- GIVEN policy `Fallback:Standby`
- WHEN status 9 arrives
- THEN the state SHALL become Standby

### Requirement: Idempotence
Applying an event that maps to the current state SHALL NOT add a history entry.

#### Scenario: Same state twice
- WHEN status 6 is applied twice in a row
- THEN the second result SHALL be Unchanged and history SHALL contain one Productive entry

### Requirement: History and durations
The controller SHALL keep a bounded history and compute time spent per state from event timestamps.

#### Scenario: Duration
- GIVEN Productive from t0 and Standby from t0+90 s
- WHEN durations are queried at t0+120 s
- THEN Productive SHALL be 90 s and Standby 30 s

### Requirement: Event filtering
The controller SHALL ignore events other than the configured event.

#### Scenario: Other event
- WHEN CEID 2000 arrives
- THEN the result SHALL be Unchanged
