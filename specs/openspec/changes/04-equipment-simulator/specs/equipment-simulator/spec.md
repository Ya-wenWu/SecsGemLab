# Capability: equipment-simulator

## ADDED Requirements

### Requirement: Passive HSMS endpoint
The simulator SHALL listen as HSMS passive and accept a host selection.

#### Scenario: Free port
- WHEN the simulator starts with port 0
- THEN it SHALL listen on an available port and expose it through `Port`

### Requirement: Lifecycle responses
The simulator SHALL answer S1F13 with S1F14 (COMMACK 0) and S1F17 with S1F18 (ONLACK 0, or 2 if already on-line).

#### Scenario: Second S1F17
- WHEN the host sends S1F17 twice
- THEN the second S1F18 SHALL carry ONLACK 2

### Requirement: Report configuration
The simulator SHALL accept S2F33, S2F35 and S2F37 and keep the resulting configuration, replying DRACK/LRACK/ERACK 0 for valid requests.

#### Scenario: Unknown variable in S2F33
- WHEN S2F33 defines a report containing VID 9999 that does not exist
- THEN S2F34 SHALL carry a non-zero DRACK and the report SHALL NOT be stored

#### Scenario: Link to an undefined report
- WHEN S2F35 links CEID 1000 to RPTID 77 that was never defined
- THEN S2F36 SHALL carry a non-zero LRACK

### Requirement: Event emission follows configuration
The simulator SHALL send S6F11 for an event only if the event was linked to at least one report and enabled by the host.

#### Scenario: Not enabled yet
- GIVEN the host defined and linked report 2 but did not send S2F37
- WHEN the status is set to 4
- THEN no S6F11 SHALL be sent

#### Scenario: Enabled
- GIVEN the tutorial configuration is complete
- WHEN the status is set to 4
- THEN S6F11 SHALL be sent with CEID 1000 and report 2 holding `U1 4`

### Requirement: Fault injection
The simulator SHALL support deterministic fault injection for reply drops, delays, rejections, malformed events and disconnects.

#### Scenario: Dropped reply
- WHEN `DropNextReply(S1F14)` is armed and the host sends S1F13
- THEN no S1F14 SHALL be sent and the host SHALL observe a T3 timeout

### Requirement: Unsupported messages
The simulator SHALL answer unsupported primary messages with a standard error response instead of ignoring them.

#### Scenario: Unknown function
- WHEN the host sends S99F1 with W-bit set
- THEN the simulator SHALL respond with an S9 error message and keep running

### Requirement: Scenario scripts
The simulator SHALL run JSON scenario scripts using an injectable clock.

#### Scenario: All states
- WHEN the `tutorial-all-states` scenario runs with a fake clock
- THEN status values SHALL be emitted in script order without real waiting
