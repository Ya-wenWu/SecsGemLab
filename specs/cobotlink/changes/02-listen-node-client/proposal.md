# Change 02: listen-node-client

## Why
The Listen Node (port 5890) is how external programs send scripts to the robot and control execution.

## What changes
- Async TCP client: connect, check external-script mode (TMSTA 00), send scripts (TMSCT) with correlation IDs, query queue tags (TMSTA 01), receive pushed status, send priority commands, map CPERR errors.
- Motion/priority commands are disabled unless explicitly enabled.
