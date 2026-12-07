# Capability: backend-api

## ADDED Requirements

### Requirement: Host the runtime
The server SHALL host the host driver, an optional embedded simulator and the E10 controller as background services.

#### Scenario: Start the tutorial scenario
- WHEN the client calls `POST /api/v1/simulator/start` then `POST /api/v1/driver/start` with definition `etch-01`
- THEN `GET /api/v1/driver` SHALL eventually report state Running

### Requirement: Definition management
The API SHALL return validation issues with JSON paths when a definition is invalid and SHALL NOT persist invalid definitions.

#### Scenario: Invalid definition
- WHEN `PUT /api/v1/definitions/bad` references an unknown variable
- THEN the response SHALL be 422 with an issue `UNKNOWN_VARIABLE` and nothing SHALL be saved

### Requirement: Simulator control
The API SHALL let a client set a simulator variable, which raises the linked events.

#### Scenario: Set status
- GIVEN the driver is Running
- WHEN `POST /api/v1/simulator/variables/2011` is called with `{ "value": 4 }`
- THEN `GET /api/v1/e10` SHALL report Engineering

### Requirement: Realtime updates
The server SHALL push driver state changes, message traces, equipment events and E10 changes over SignalR, and SHALL send a snapshot to a newly connected client.

#### Scenario: Live trace
- WHEN a client is connected and the host sends S1F13
- THEN the client SHALL receive a `MessageTraced` notification for S1F13 and S1F14

#### Scenario: Late joiner
- WHEN a client connects after 50 messages were exchanged
- THEN it SHALL first receive a snapshot including the recent traces and current E10 state

### Requirement: Secure defaults
The server SHALL bind to loopback by default, SHALL require an API key for non-loopback use, and SHALL disable fault injection unless explicitly enabled.

#### Scenario: Remote without key
- GIVEN `Server:AllowRemote=true` and a configured key
- WHEN a mutating request arrives without the key
- THEN the response SHALL be 401

#### Scenario: Faults disabled
- WHEN `POST /api/v1/simulator/faults` is called with `AllowFaults=false`
- THEN the response SHALL be 403

### Requirement: Input limits
The server SHALL reject request bodies above 64 KiB and rate-limit mutating routes.

#### Scenario: Large body
- WHEN a 1 MiB body is posted to `/api/v1/simulator/variables/2011`
- THEN the response SHALL be 413
