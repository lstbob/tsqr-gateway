Feature: Gateway health
  The gateway routes the health check to a service.

  @e2e @api @REQ-10
  Scenario: The health route answers
    When I send a GET request to "/api/health"
    Then the response status is 200
