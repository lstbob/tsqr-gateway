Feature: Gateway security headers by transport and downstream
  HSTS depends on the transport, and the gateway value wins over a downstream value.

  @unit @REQ-5
  Scenario: A request over TLS gets HSTS
    Given a request that arrived over TLS
    When the gateway starts the response
    Then the response header "Strict-Transport-Security" is "max-age=31536000"

  @unit @REQ-6
  Scenario: A request without TLS gets no HSTS
    Given a request that arrived without TLS
    When the gateway starts the response
    Then the response has no header "Strict-Transport-Security"

  @unit @REQ-7
  Scenario: The gateway value replaces a downstream value
    Given a downstream response that sets "X-Content-Type-Options" to "sniff"
    When the gateway starts the response
    Then the response header "X-Content-Type-Options" has the single value "nosniff"
