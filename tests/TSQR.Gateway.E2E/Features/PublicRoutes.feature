Feature: Gateway public routes
  A visitor with no token reads public data and registers.

  @e2e @api @REQ-8
  Scenario: A visitor reads the team
    Given I am not signed in
    When I send a GET request to "/api/team"
    Then the response status is 200

  @e2e @api @REQ-9
  Scenario: A visitor reads content
    Given I am not signed in
    When I send a GET request to "/api/content/about-us"
    Then the response status is 200

  @e2e @api
  Scenario: A visitor registers
    Given I am not signed in
    When I send a POST request to "/api/auth/register" with body:
      """
      { "email": "gateway.registration@example.org", "fullName": "Gateway Registration" }
      """
    Then the response status is 202
