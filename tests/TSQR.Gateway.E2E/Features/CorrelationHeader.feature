Feature: Gateway correlation header
  The gateway puts a correlation ID in each response so a request can be traced.

  @e2e @api @REQ-11
  Scenario: A response that the gateway makes itself has a correlation ID
    Given I am not signed in
    When I send a GET request to "/api/bff/dashboard"
    Then the response status is 401
    And the response header "X-Correlation-ID" exists

  @e2e @api @REQ-12
  Scenario: The gateway returns the correlation ID of the request
    Given my requests carry the header "X-Correlation-ID" with value "e2e-correlation-12"
    When I send a GET request to "/api/health"
    Then the response status is 200
    And the response header "X-Correlation-ID" is "e2e-correlation-12"
