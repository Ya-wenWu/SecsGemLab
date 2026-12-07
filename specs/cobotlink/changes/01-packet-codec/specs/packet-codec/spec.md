# Capability: packet-codec

## ADDED Requirements

### Requirement: Checksum
The codec SHALL compute the checksum as the XOR of every byte strictly between `$` and `*`, rendered as two uppercase hex digits.

#### Scenario: Manual examples
- WHEN the data `TMSCT,4,1,OK,` is checksummed
- THEN the result SHALL be `5C`; `TMSCT,9,0,Listen1,` SHALL give `4C`; `CPERR,2,01,` SHALL give `49`

### Requirement: Length handling
LENGTH SHALL be the UTF-8 byte count of DATA, accepted on decode in decimal, `0x` hexadecimal or `0b` binary.

#### Scenario: Multi-byte data
- WHEN DATA contains one 3-byte UTF-8 character plus `ab`
- THEN encoded LENGTH SHALL be 5

#### Scenario: Hex length
- WHEN a packet carries LENGTH `0x0A` and 10 data bytes
- THEN it SHALL decode successfully

### Requirement: Commas inside data
Only the first two commas SHALL be structural; data bytes are taken by LENGTH.

#### Scenario: Script with commas
- WHEN DATA is `1,Move(a,b,c)`
- THEN the decoded data SHALL equal that text exactly

### Requirement: Streaming
The decoder SHALL reassemble packets from arbitrary chunks and SHALL return several packets from one chunk.

#### Scenario: Byte at a time
- WHEN a valid packet is fed one byte per call
- THEN exactly one packet SHALL be produced after the final byte

### Requirement: Safe failure
Malformed input SHALL produce a typed error, SHALL NOT throw, and SHALL NOT allow unbounded buffering.

#### Scenario: Bad checksum
- WHEN a packet has a wrong checksum
- THEN the decoder SHALL return a checksum error and resynchronise on the next `$`

#### Scenario: Oversize
- WHEN LENGTH exceeds 1 MiB
- THEN the decoder SHALL return a data error and discard the packet
