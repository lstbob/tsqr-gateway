Feature: Gateway denies by default
  The gateway needs a signed-in user for every route that is not listed as public.
  It limits the request rate for each client address.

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
