Feature: Gateway container user
  The gateway image does not run as root.

  @e2e @unit @REQ-1
  Scenario: The runtime stage selects the built-in app user
    Given the Dockerfile of the gateway
    When I read its runtime stage
    Then the stage selects the user "$APP_UID" before the entrypoint
    And no stage selects the user root

  @e2e @api @REQ-2 @REQ-3
  Scenario: The gateway answers its health route while it runs as non-root
    When I send a GET request to "/api/health"
    Then the response status is 200
