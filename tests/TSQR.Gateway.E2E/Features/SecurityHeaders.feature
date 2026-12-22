@e2e
Feature: Gateway security headers
  The gateway sends the security headers on every response, whether it proxies the response or makes it.

  @e2e @api @REQ-1
  Scenario: A proxied response has a report-only content security policy
    Given I am not signed in
    When I send a GET request to "/api/health"
    Then the response status is 200
    And the response header "Content-Security-Policy-Report-Only" is "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'; frame-ancestors 'none'"

  @e2e @api @REQ-2
  Scenario: A proxied response forbids framing
    Given I am not signed in
    When I send a GET request to "/api/health"
    Then the response status is 200
    And the response header "Content-Security-Policy" is "frame-ancestors 'none'"

  @e2e @api @REQ-3
  Scenario: A proxied response forbids content type sniffing
    Given I am not signed in
    When I send a GET request to "/api/health"
    Then the response header "X-Content-Type-Options" is "nosniff"

  @e2e @api @REQ-4
  Scenario: A proxied response has a referrer policy
    Given I am not signed in
    When I send a GET request to "/api/health"
    Then the response header "Referrer-Policy" is "strict-origin-when-cross-origin"

  @e2e @api @REQ-6
  Scenario: A response over plain HTTP has no HSTS header
    Given I am not signed in
    When I send a GET request to "/api/health"
    Then the response header "Strict-Transport-Security" does not exist

  @e2e @api @REQ-8
  Scenario: A response that the gateway makes itself has the security headers
    Given I am not signed in
    When I send a GET request to "/api/bff/dashboard"
    Then the response status is 401
    And the response header "X-Content-Type-Options" is "nosniff"
    And the response header "Content-Security-Policy" is "frame-ancestors 'none'"
    And the response header "Referrer-Policy" is "strict-origin-when-cross-origin"
    And the response header "Content-Security-Policy-Report-Only" exists
