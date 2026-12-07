# Capability: ros2-bridge

## ADDED Requirements

### Requirement: Separate, self-written adapter
ROS integration SHALL live in its own project, SHALL use only .NET base libraries for transport and JSON, and SHALL NOT make any core project depend on ROS.

#### Scenario: Core dependencies
- WHEN `CobotLink.Protocol`, `Client` and `Simulator` are built
- THEN none SHALL reference a ROS package or the RosBridge project

### Requirement: rosbridge operations
The client SHALL support advertise, publish, subscribe, unsubscribe and service calls over a WebSocket.

#### Scenario: Subscribe
- WHEN the server sends a publish message for a subscribed topic
- THEN the client SHALL yield its payload to the consumer

### Requirement: Reconnect
After a disconnect the client SHALL reconnect with backoff and restore its advertisements and subscriptions.

#### Scenario: Server restart
- WHEN the WebSocket closes and the server returns
- THEN the client SHALL re-advertise and re-subscribe without caller action

### Requirement: Safety gate applies to ROS commands
Commands arriving from ROS SHALL be subject to the same motion-disabled default as local callers.

#### Scenario: Motion disabled
- WHEN a stop-and-clear command arrives from ROS while `AllowMotion` is false
- THEN the command SHALL be refused and nothing SHALL be sent to the robot

### Requirement: Bounded resources
The adapter SHALL limit message size to 1 MiB and SHALL drop the oldest state updates when the ROS side is slow.

#### Scenario: Slow consumer
- WHEN the send queue is full
- THEN the oldest state update SHALL be dropped and the newest kept

### Requirement: Optional at runtime
The robot clients SHALL keep working when rosbridge is unreachable.

#### Scenario: No rosbridge
- WHEN the rosbridge server is down
- THEN script sending and state reading SHALL be unaffected

### Requirement: Original naming
Topic and service names SHALL be designed in this project and SHALL NOT be copied from the Techman ROS drivers.

#### Scenario: Review
- WHEN the clean-room check in change 07 runs
- THEN the name list SHALL not match the public Techman drivers
