# Requirements

- REQ-1 (ubiquitous): The gateway shall route GET and POST requests for /api/tickets/{id}/comments to the support cluster through the route support-ticket-comments.
- REQ-2 (ubiquitous): The gateway shall require the Authenticated policy on the route support-ticket-comments.
- REQ-3 (ubiquitous): The gateway shall define the route support-ticket-comments with the same cluster, policy, path and methods in appsettings.json and appsettings.Docker.json.
- REQ-4 (ubiquitous): The gateway shall keep the paths, methods and policies of the existing support routes unchanged.
