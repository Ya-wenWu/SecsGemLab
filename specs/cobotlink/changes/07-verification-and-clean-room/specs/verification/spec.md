# Capability: verification

## ADDED Requirements

### Requirement: End-to-end scenarios
The project SHALL run scenarios V-01 to V-10 over real loopback TCP against the simulator in CI.

#### Scenario: Happy path
- WHEN V-02 runs
- THEN the script verdict SHALL be Ok and the echoed ID SHALL match

### Requirement: Wire-level assertions
Scenarios SHALL assert the packets exchanged, not only internal state.

#### Scenario: Checksum on the wire
- WHEN V-02 completes
- THEN every packet in the trace SHALL carry a valid checksum

### Requirement: Clean-room evidence
Before release the project SHALL record a similarity check against the public Techman repositories and the list of manual sections used.

#### Scenario: No copied text
- WHEN the similarity scan runs
- THEN no source file, comment or document SHALL match those repositories above the agreed threshold

### Requirement: Real-robot checklist
The project SHALL provide a manual checklist for real-robot verification with motion disabled first.

#### Scenario: Safe order
- WHEN the checklist is followed
- THEN read-only checks SHALL precede any motion check
