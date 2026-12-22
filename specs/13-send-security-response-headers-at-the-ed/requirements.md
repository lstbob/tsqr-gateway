# Requirements

- REQ-1 (ubiquitous): The gateway shall send a Content-Security-Policy-Report-Only header with the policy "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'; frame-ancestors 'none'" on every response.
- REQ-2 (ubiquitous): The gateway shall send a Content-Security-Policy header with the value "frame-ancestors 'none'" on every response.
- REQ-3 (ubiquitous): The gateway shall send an X-Content-Type-Options header with the value "nosniff" on every response.
- REQ-4 (ubiquitous): The gateway shall send a Referrer-Policy header with the value "strict-origin-when-cross-origin" on every response.
- REQ-5 (state): While the request arrived over TLS, the gateway shall send a Strict-Transport-Security header with the value "max-age=31536000".
- REQ-6 (state): While the request arrived without TLS, the gateway shall omit the Strict-Transport-Security header.
- REQ-7 (event): When a downstream service response already contains one of the security headers, the gateway shall replace it with a single header that has the gateway value.
- REQ-8 (event): When the gateway rejects a request itself, the gateway shall send the security headers on the rejection response.
