# Capability: ethernet-slave-client

## ADDED Requirements

### Requirement: Receive state
The client SHALL parse TMSVR data in string and JSON modes into typed items and expose the latest snapshot.

#### Scenario: String mode
- WHEN data `Joint_Angle=...` arrives in mode 2
- THEN the snapshot SHALL contain the parsed joint angle values

### Requirement: Request items
The client SHALL request named items using the request modes and return their values.

#### Scenario: Unknown item
- WHEN the robot answers code 04
- THEN the client SHALL raise `ItemNotFound` with the item name

### Requirement: Write items
The client SHALL write items only when writes are enabled and SHALL map reply codes 00-07 to typed results.

#### Scenario: Writes disabled
- WHEN `AllowWrite` is false
- THEN `WriteItemAsync` SHALL fail locally and send nothing

#### Scenario: Read-only item
- WHEN the robot answers code 05
- THEN the result SHALL be ReadOnlyItem

### Requirement: Slow consumer
The client SHALL keep memory bounded when the consumer is slower than the update rate.

#### Scenario: Burst
- WHEN 10 000 updates arrive while the consumer is blocked
- THEN at most the configured buffer SHALL be retained and the latest update SHALL be delivered first on resume
