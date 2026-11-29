Feature: Gateway public routes
  A visitor with no token reads the public data of the support service.

  @e2e @api @REQ-8
  Scenario: A visitor reads the team
    Given I am not signed in
    When I send a GET request to "/api/team"
    Then the response status is 200

  @e2e @api @REQ-9
  Scenario: A visitor reads content
    Given I am not signed in
    When I send a GET request to "/api/content/about"
    Then the response status is not a server error
