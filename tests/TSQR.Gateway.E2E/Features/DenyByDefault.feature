Feature: Gateway denies by default
  The gateway needs a signed-in user for every route that is not listed as public.
  It limits the request rate for each client address.

  @REQ-1 @REQ-2 @unit
  Scenario: A route with no policy refuses a visitor
    Given the gateway has a route that declares no authorization policy
    And I am not signed in
    When I send a request to that route
    Then the response status is 401
    And no service receives the request

  @REQ-1 @unit
  Scenario: A route with no policy accepts a signed-in user
    Given the gateway has a route that declares no authorization policy
    And I am signed in
    When I send a request to that route
    Then the service receives the request

  @REQ-3 @unit
  Scenario Outline: Every route declares a policy
    Given the gateway route configuration "<file>"
    When I list the policy of every route
    Then every route has the policy "Authenticated" or "Anonymous"

    Examples:
      | file                    |
      | appsettings.json        |
      | appsettings.Docker.json |

  @REQ-4 @unit
  Scenario Outline: Only the listed public routes are anonymous
    Given the gateway route configuration "<file>"
    And the public-route list of each service
    When I list the anonymous routes
    Then the anonymous routes are exactly the routes in the public-route list

    Examples:
      | file                    |
      | appsettings.json        |
      | appsettings.Docker.json |

  @REQ-4 @unit
  Scenario: A policy that drifts from the list is detected
    Given the gateway route configuration "appsettings.json"
    And the public-route list of each service
    And the route "support-team" has the policy "Authenticated"
    When I compare the anonymous routes with the public-route list
    Then the comparison reports the route "support-team"

  @e2e @api @REQ-5
  Scenario Outline: A visitor cannot read support tickets
    Given I am not signed in
    When I send a GET request to "<path>"
    Then the response status is 401

    Examples:
      | path             |
      | /api/tickets     |
      | /api/tickets/123 |

  @e2e @api @REQ-2
  Scenario: A visitor still reads the public team list
    Given I am not signed in
    When I send a GET request to "/api/team"
    Then the response status is 200

  @REQ-6 @unit
  Scenario: A client above the permit limit is refused
    Given the permit limit is 2 requests in the window
    And a client at address "203.0.113.10" has sent 2 requests
    When the client sends one more request
    Then the response status is 429
    And no service receives the third request

  @REQ-7 @unit
  Scenario: A trusted edge proxy shows the client address
    Given the permit limit is 1 request in the window
    And the peer is a trusted edge proxy
    When a request with X-Forwarded-For "203.0.113.10" is sent
    And a request with X-Forwarded-For "203.0.113.11" is sent
    Then both responses are not 429

  @REQ-8 @unit
  Scenario: An untrusted peer cannot choose its address
    Given the permit limit is 1 request in the window
    And the peer is not a trusted network
    When a request with X-Forwarded-For "203.0.113.10" is sent
    And a request with X-Forwarded-For "203.0.113.11" is sent
    Then the second response status is 429
