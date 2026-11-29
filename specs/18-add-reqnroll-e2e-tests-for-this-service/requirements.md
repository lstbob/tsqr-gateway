# Requirements

- REQ-1 (event): When a request without an access token goes to a route that needs sign-in, the gateway shall answer with status 401.
- REQ-2 (unwanted): If the access token in a request is not valid, then the gateway shall answer with status 401.
- REQ-3 (event): When a request without an access token goes to an API path that no route names, the gateway shall answer with status 401.
- REQ-4 (event): When a signed-in admin requests an API path that no service knows, the gateway shall answer with status 404.
- REQ-5 (event): When a signed-in admin requests /api/bff/dashboard, the gateway shall answer with status 200 and the user and the statistics of the Tool Library, the Soup Kitchen and Communities.
- REQ-6 (event): When a signed-in admin requests /api/apps, the gateway shall answer with status 200.
- REQ-7 (event): When a signed-in admin requests /api/dashboard/stats, the gateway shall answer with status 200 and the Tool Library statistics.
- REQ-8 (event): When a request without an access token goes to /api/team, the gateway shall answer with status 200.
- REQ-9 (event): When a request without an access token goes to a path under /api/content, the gateway shall route it to the support service and not answer with a server error.
- REQ-10 (event): When a request goes to /api/health, the gateway shall answer with status 200.
- REQ-11 (ubiquitous): The gateway shall put the header X-Correlation-ID in each response, also in a response that the gateway makes itself.
- REQ-12 (event): When a request has the header X-Correlation-ID with a safe value, the gateway shall return the same value in the header X-Correlation-ID of the response.
