# Capability: robot-simulator

## ADDED Requirements

### Requirement: Both interfaces
The simulator SHALL serve a Listen Node and an Ethernet Slave on configurable ports, defaulting to 5890 and 5891 and supporting port 0.

#### Scenario: Free ports
- WHEN started with port 0 for both
- THEN it SHALL expose the assigned ports

### Requirement: Faithful replies
The simulator SHALL echo script IDs, answer TMSTA 00 and 01, and return CPERR codes for malformed packets.

#### Scenario: Bad checksum
- WHEN a client sends a packet with a wrong checksum
- THEN the simulator SHALL reply with CPERR code 02

### Requirement: State timeline
The simulator SHALL publish a scripted state timeline and honour read-only and mode rules for writes.

#### Scenario: Read-only write
- WHEN a client writes a read-only item
- THEN the simulator SHALL reply with code 05

### Requirement: Fault injection
The simulator SHALL support dropped and delayed replies, corrupted checksums, split packets and disconnects.

#### Scenario: Split packet
- WHEN a reply is split into 1-byte writes
- THEN the client SHALL still decode it

### Requirement: No physics
The simulator SHALL NOT claim to model robot dynamics.

#### Scenario: Documentation
- WHEN the simulator documentation is read
- THEN it SHALL state that motion is not simulated
