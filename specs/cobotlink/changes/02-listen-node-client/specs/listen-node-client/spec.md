# Capability: listen-node-client

## ADDED Requirements

### Requirement: Script submission
The client SHALL send a script as TMSCT with a caller-supplied alphanumeric ID and return the robot's verdict.

#### Scenario: Valid script
- WHEN the robot replies `OK` for ID `a1`
- THEN the result SHALL be Ok

#### Scenario: Warnings and errors
- WHEN the reply is `OK;2;3` THEN the result SHALL be OkWithWarnings with lines 2 and 3
- WHEN the reply is `ERROR;1;2` THEN the result SHALL be Rejected with lines 1 and 2 and the script SHALL be reported as not executed

#### Scenario: Bad ID
- WHEN the ID contains a non-alphanumeric character
- THEN the client SHALL fail locally without sending

### Requirement: Script mode check
The client SHALL expose whether the robot is in external script mode.

#### Scenario: Not in mode
- WHEN the robot replies CPERR F1 to a script
- THEN the client SHALL raise `NotInScriptMode`

### Requirement: Queue tags
The client SHALL query tags 1 to 15 and report true, false or none, and SHALL surface pushed completion messages.

#### Scenario: Tag out of range
- WHEN tag 16 is requested
- THEN the client SHALL fail locally

### Requirement: Priority commands
The client SHALL support ScriptExit(0|1) and StopAndClearBuffer(0|1|2), one per packet, literal arguments only.

#### Scenario: Two commands in one call
- WHEN a caller asks for two priority commands in one packet
- THEN the client SHALL reject the call

### Requirement: Safety gate
Motion-bearing scripts and priority commands SHALL be refused unless motion is explicitly enabled.

#### Scenario: Default configuration
- WHEN `AllowMotion` is false and `StopAndClearBuffer(0)` is requested
- THEN the client SHALL throw `MotionDisabled` and send nothing

### Requirement: Timeouts
A missing reply SHALL fail only that request after the configured timeout.

#### Scenario: Silent robot
- WHEN no reply arrives within 5 s
- THEN the request SHALL fail with a timeout and the connection SHALL remain usable
