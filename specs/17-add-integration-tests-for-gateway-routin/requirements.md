# Requirements

- REQ-1 (event): When a client sends a request to a public route without a token, the gateway shall forward the request to the service of that route without an Authorization header.
- REQ-2 (unwanted): If a request to a protected route has no valid access token, then the gateway shall return HTTP 401.
- REQ-3 (unwanted): If a request to a protected route has no valid access token, then the gateway shall forward no request to any service.
- REQ-4 (event): When a client sends a request with a valid access token to a protected route, the gateway shall exchange the token for the audience of the cluster of the route.
- REQ-5 (event): When a client sends a request with a valid access token to a protected route, the gateway shall forward the request with the service token as the Authorization header.
- REQ-6 (unwanted): If the token exchange fails, then the gateway shall forward the request to the service without an Authorization header.
- REQ-7 (unwanted): If an anonymous client requests an unknown /api path, then the gateway shall return HTTP 401.
- REQ-8 (unwanted): If an anonymous client requests an unknown /api path, then the gateway shall forward no request to any service.
- REQ-9 (event): When an authenticated client requests GET /api/bff/dashboard, the gateway shall return one response that combines the user and the statistics of the downstream services.
- REQ-10 (unwanted): If a statistics service fails while the gateway builds the dashboard response, then the gateway shall return the dashboard response with zero values for that part and the real values for the other parts.
- REQ-11 (ubiquitous): The gateway integration test project shall run the gateway in memory against fake downstream services.
- REQ-12 (ubiquitous): The gateway integration test project shall need no external service.
