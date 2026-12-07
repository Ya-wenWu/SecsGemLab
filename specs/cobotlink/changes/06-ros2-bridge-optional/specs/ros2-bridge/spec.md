# Capability: ros2-bridge

## ADDED Requirements

### Requirement: Optional adapter
Any ROS 2 integration SHALL live in a separate project and the core projects SHALL NOT reference ROS packages.

#### Scenario: Core dependencies
- WHEN `CobotLink.Protocol`, `Client` and `Simulator` are built
- THEN none SHALL reference a ROS package

### Requirement: Original naming
Topic, service and message names SHALL be designed in this project and SHALL NOT be copied from the Techman ROS drivers.

#### Scenario: Review
- WHEN the clean-room check in change 07 runs
- THEN no topic or message name list SHALL match the public Techman drivers
