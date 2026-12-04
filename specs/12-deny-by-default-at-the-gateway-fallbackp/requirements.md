# Requirements

- REQ-1 (ubiquitous): The gateway shall require an authenticated user for every endpoint that has no authorization policy.
- REQ-2 (unwanted): If a request without a valid access token reaches a route that has no authorization policy, then the gateway shall respond with status 401 and forward nothing.
- REQ-3 (ubiquitous): The gateway shall declare an explicit authorization policy of Authenticated or Anonymous on every configured route.
- REQ-4 (ubiquitous): The gateway shall mark as Anonymous only the routes in the public-route list of each service.
- REQ-5 (event): When a request with no access token reads a support ticket list or a support ticket by id, the gateway shall respond with status 401.
- REQ-6 (unwanted): If a client address sends more requests than the permit limit within the rate-limit window, then the gateway shall respond with status 429 and forward nothing.
- REQ-7 (event): When a request from a trusted edge proxy carries an X-Forwarded-For header, the gateway shall count the request against the forwarded client address.
- REQ-8 (unwanted): If a request from a peer outside the trusted networks carries an X-Forwarded-For header, then the gateway shall count the request against the address of the peer.
