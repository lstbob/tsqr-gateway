Feature: Gateway access control
  The gateway checks the access token before it forwards a request.

  @e2e @api @REQ-1
  Scenario Outline: A protected route refuses a request with no token
    Given I am not signed in
    When I send a GET request to "<path>"
    Then the response status is 401

    Examples:
      | path               |
      | /api/bff/dashboard |
      | /api/users         |
      | /api/roles         |
      | /api/incidents     |

  @e2e @api @REQ-2
  Scenario: A protected route refuses a token that is not valid
    Given I present the access token "not-a-valid-token"
    When I send a GET request to "/api/bff/dashboard"
    Then the response status is 401

  @e2e @api @REQ-3
  Scenario: An unknown API path with no token is refused
    Given I am not signed in
    When I send a GET request to "/api/no-such-route"
    Then the response status is 401

  @e2e @api @REQ-4
  Scenario: An unknown API path for the admin returns not found
    Given I am signed in as the admin
    When I send a GET request to "/api/no-such-route"
    Then the response status is 404
