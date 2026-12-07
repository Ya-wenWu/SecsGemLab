# Capability: operator-ui

## ADDED Requirements

### Requirement: Real connection by address
The server SHALL connect to the robot or simulator at the configured address and the UI SHALL display that address and target type.

#### Scenario: Simulator target
- WHEN the server is configured with the simulator address
- THEN the UI SHALL show the address and "simulator"

### Requirement: Live state
The UI SHALL show robot state updates within 1 s of receipt.

#### Scenario: New update
- WHEN the simulator publishes a new joint angle
- THEN the UI SHALL show it within 1 s

### Requirement: Script console
The UI SHALL send scripts through the Listen Node client and show the verdict, warnings and rejected line numbers.

#### Scenario: Rejected script
- WHEN the robot rejects lines 1 and 2
- THEN the UI SHALL highlight those lines

### Requirement: Motion safety
Motion SHALL be disabled at start, require an explicit confirmed action to enable, and be disabled again on disconnect.

#### Scenario: Reconnect
- WHEN the connection drops and returns
- THEN motion SHALL be disabled again

### Requirement: Secure defaults
The server SHALL bind to loopback by default and require an API key for non-loopback use.

#### Scenario: Remote without key
- WHEN remote access is enabled and a request lacks the key
- THEN the server SHALL return 401
