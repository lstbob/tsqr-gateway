Feature: Gateway BFF endpoints
  The admin reads the aggregated and the proxied dashboard data through the gateway.

  @e2e @api @REQ-5
  Scenario: The admin reads the aggregated dashboard
    Given I am signed in as the admin
    When I send a GET request to "/api/bff/dashboard"
    Then the response status is 200
    And the response JSON has "user.email"
    And the response JSON has "stats"
    And the response JSON has "soupKitchenStats"
    And the response JSON has "communitiesStats"

  @e2e @api @REQ-6
  Scenario: The admin reads the list of apps
    Given I am signed in as the admin
    When I send a GET request to "/api/apps"
    Then the response status is 200

  @e2e @api @REQ-7
  Scenario: The admin reads the Tool Library dashboard statistics
    Given I am signed in as the admin
    When I send a GET request to "/api/dashboard/stats"
    Then the response status is 200
    And the response JSON has "totalTools"
