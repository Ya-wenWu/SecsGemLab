# Change 04: robot-simulator

## Why
Verification must not need a robot. A simulator that speaks the same TCP protocol lets both clients be tested end to end, including failure cases.

## What changes
- A simulated TM controller: Listen Node on 5890 and Ethernet Slave on 5891 (ports configurable, 0 = free port), with scripted state, queue tags, error injection.
