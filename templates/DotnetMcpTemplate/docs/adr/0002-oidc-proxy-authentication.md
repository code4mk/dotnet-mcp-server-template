# ADR-0002: OIDC proxy authentication

| Status | Accepted |
| --- | --- |

## Decision

The MCP server is the OAuth 2.1 authorization server for MCP clients and logs users in at **any OIDC identity
provider** with our own client id. It validates the ID token, optionally merges userinfo (`OIDC_USERINFO`), and
issues its own short-lived JWT.
`AUTH_ENABLE=false` turns authentication off for local development, and is refused outside `APP_ENV=dev`.

## Why

- MCP clients expect dynamic client registration; most enterprise IdPs don't offer it. The proxy does.
- One configuration for every IdP: discovery URL, client id, optional secret, scopes.
- A consistent identity (`AppUser`) regardless of IdP.
- IdP tokens stay on the server (encrypted), so tools can call APIs as the user without token passthrough.

## Consequences

- The proxy holds state (client registrations, sessions, refresh tokens) in Redis, so restarts keep sign-ins and
  every instance shares them. Refresh tokens rotate with a short reuse window, and every refresh extends the session,
  so active users never sign in again.
- The server needs a Redis to run with authentication on.
- A consent page is required (MCP security best practices: confused deputy).
- `AUTH_TOKEN_SIGNING_KEY` is critical: it signs tokens and encrypts IdP tokens. Rotating it signs everyone out.
