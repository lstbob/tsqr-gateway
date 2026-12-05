# Requirements

- REQ-1 (event): When a user starts the gateway image without the --user option, the gateway image shall run its main process with a uid that is not 0.
- REQ-2 (state): While the gateway image runs as a non-root user, the gateway image shall answer 200 on its health route.
- REQ-3 (event): When the e2e suite of the gateway runs against the gateway image that has the non-root user, the gateway image shall pass every e2e scenario.
