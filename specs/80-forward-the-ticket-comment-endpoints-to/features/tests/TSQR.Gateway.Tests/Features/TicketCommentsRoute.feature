Feature: Gateway forwards the ticket comment endpoints
  The gateway forwards the comment endpoints of a ticket to the support service for signed-in callers.

  @unit @REQ-1
  Scenario Outline: The comment route targets the support service for reading and adding comments
    Given the proxy configuration file "<file>"
    When I read the route "support-ticket-comments"
    Then the route targets the cluster "support"
    And the route matches the path "/api/tickets/{id}/comments"
    And the route allows the methods "GET,POST"

    Examples:
      | file                    |
      | appsettings.json        |
      | appsettings.Docker.json |

  @unit @REQ-2
  Scenario Outline: The comment route is not public
    Given the proxy configuration file "<file>"
    When I read the route "support-ticket-comments"
    Then the route uses the authorization policy "Authenticated"

    Examples:
      | file                    |
      | appsettings.json        |
      | appsettings.Docker.json |

  @unit @REQ-3
  Scenario: Both configuration files hold the same comment route
    Given the proxy configuration files "appsettings.json" and "appsettings.Docker.json"
    When I read the route "support-ticket-comments" from each file
    Then both routes have the same cluster, policy, path and methods

  @unit @REQ-4
  Scenario Outline: The other support routes keep their paths, methods and policies
    Given the proxy configuration file "<file>"
    When I read the route "<route>"
    Then the route targets the cluster "support"
    And the route matches the path "<path>"
    And the route allows the methods "<methods>"
    And the route uses the authorization policy "<policy>"

    Examples:
      | file                    | route                  | path                         | methods | policy        |
      | appsettings.json        | support-tickets-read   | /api/tickets                 | GET     | Authenticated |
      | appsettings.json        | support-tickets-get    | /api/tickets/{id}            | GET     | Authenticated |
      | appsettings.json        | support-tickets-submit | /api/tickets                 | POST    | Authenticated |
      | appsettings.json        | support-admin          | /api/tickets/{**catch-all}   | PATCH   | Authenticated |
      | appsettings.Docker.json | support-tickets-read   | /api/tickets                 | GET     | Authenticated |
      | appsettings.Docker.json | support-tickets-get    | /api/tickets/{id}            | GET     | Authenticated |
      | appsettings.Docker.json | support-tickets-submit | /api/tickets                 | POST    | Authenticated |
      | appsettings.Docker.json | support-admin          | /api/tickets/{**catch-all}   | PATCH   | Authenticated |
