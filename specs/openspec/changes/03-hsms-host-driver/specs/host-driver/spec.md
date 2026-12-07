# Capability: host-driver

## ADDED Requirements

### Requirement: Connection and establish communications
The host driver SHALL act as HSMS active, select the session, then send S1F13 and require S1F14 with COMMACK 0.

#### Scenario: Successful establish
- WHEN the equipment replies S1F14 with COMMACK 0
- THEN the driver state SHALL advance to CommunicationsEstablished

#### Scenario: Rejected establish
- WHEN the equipment replies S1F14 with COMMACK 1
- THEN the driver SHALL raise `SetupFailed(step: EstablishCommunications, code: 1)` and SHALL retry S1F13 after the backoff

#### Scenario: No reply
- WHEN no S1F14 arrives within T3
- THEN the driver SHALL treat it as a communication failure and reconnect with backoff

### Requirement: Request ON-LINE
After communications are established the driver SHALL send S1F17 and require ONLACK 0 (accepted) or 2 (already on-line).

#### Scenario: Already online
- WHEN S1F18 carries ONLACK 2
- THEN the driver SHALL continue to report configuration

### Requirement: Event report configuration
The driver SHALL configure reports and events from the driver definition using S2F33, S2F35, S2F37 in that order, deleting prior reports first.

#### Scenario: Tutorial definition
- GIVEN the tutorial definition (RPTID 2 = [SVID 2011], CEID 1000 -> RPTID 2)
- WHEN setup runs
- THEN the driver SHALL send S2F33 (empty), S2F33 (RPTID 2 with VID 2011), S2F35 (CEID 1000 -> RPTID 2), S2F37 (enable CEID 1000) and require DRACK 0, LRACK 0, ERACK 0

#### Scenario: Setup rejected
- WHEN S2F34 returns DRACK 3
- THEN the driver SHALL stop setup, raise `SetupFailed(step: DefineReport, code: 3)` and SHALL NOT send S2F35

### Requirement: Event reception
The driver SHALL decode S6F11 using the definition and reply S6F12 with ACKC6 0.

#### Scenario: Status changed
- WHEN the equipment sends S6F11 for CEID 1000, RPTID 2 with `U1 4`
- THEN subscribers SHALL receive an event with CEID 1000 and variable 2011 = 4, and the driver SHALL reply S6F12 ACKC6 0

#### Scenario: Unknown event
- WHEN S6F11 carries CEID 4242 not in the definition
- THEN the driver SHALL reply S6F12 with a non-zero ACKC6, log the problem and keep running

#### Scenario: Wrong value count
- WHEN a report defined with one variable arrives with two values
- THEN the event SHALL be rejected as malformed and not delivered to subscribers

### Requirement: Resilience
The driver SHALL reconnect automatically after a disconnect, using exponential backoff from 1 s capped at 30 s with jitter, and SHALL re-run the full setup after reconnect.

#### Scenario: Equipment restarts
- WHEN the equipment closes the connection and listens again
- THEN the driver SHALL reconnect and complete setup again without manual action

### Requirement: Observability
The driver SHALL emit a trace entry for every sent and received message and a state change for every lifecycle transition.

#### Scenario: Trace content
- WHEN S1F13 is sent
- THEN a trace with direction Sent, stream 1, function 13, W-bit true and SML text SHALL be emitted

## MODIFIED Requirements

### Requirement: S1F14 shape (was: `L[MDLN, SOFTREV]`)
The S1F14 reply SHALL be `L[COMMACK, L[MDLN, SOFTREV]]` as defined by SEMI E5.

#### Scenario: Equipment replies
- WHEN the equipment answers S1F13
- THEN the S1F14 body SHALL be a list of 2: a 1-byte COMMACK and a list of MDLN and SOFTREV
