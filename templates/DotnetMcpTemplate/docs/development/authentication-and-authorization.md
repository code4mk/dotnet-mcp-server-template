# Authentication and authorization

## On or off (`AUTH_ENABLE`)

- `true` (default): the whole MCP endpoint needs a token, and clients start the login when they connect.
- `false`: no login, a developer user with every scope is signed in automatically. Refused unless `APP_ENV=dev`.

## The OIDC proxy

Works with any OIDC IdP (Google, Entra ID, Auth0, Okta, Keycloak, Zitadel, Authentik, ...). Configure:

```bash
OIDC_DISCOVERY_URL=https://login.example.com/.well-known/openid-configuration
OIDC_CLIENT_ID=...
OIDC_CLIENT_SECRET=...          # empty = public client
OIDC_SCOPES=openid,profile,email
```

Register one app at the IdP (type: regular web application) with redirect / callback URL
`${APP_URL}/oauth/callback`, e.g. `http://localhost:5080/oauth/callback`, not `APP_URL` alone.

If login fails with `IDX20803: Unable to obtain configuration`, open `OIDC_DISCOVERY_URL` in a browser: it must return
JSON and the path is `/.well-known/openid-configuration` (with the leading dot).

Flow: the MCP client gets `401` + `resource_metadata` → reads `/.well-known/oauth-protected-resource/mcp` and
`/.well-known/oauth-authorization-server` → registers at `/oauth/register` → `/oauth/authorize` (PKCE) → consent page →
IdP login → `/oauth/callback` (the server validates the ID token, calls userinfo when `OIDC_USERINFO=true` and merges
its claims over it, stores the IdP tokens encrypted) → the client exchanges the code at `/oauth/token` for the **server's** token.

The server token contains `sub`, `name`, `email`, `picture`, `preferred_username`, the granted `scope`, and whatever
your `ITokenClaimsEnricher`s add. Inject `AppUser` to read them.

**Any MCP client can connect.** Clients register themselves (dynamic client registration); there is no allow-list.
A redirect URI is refused only when it's unsafe for OAuth: it must be `https`, `http` on a loopback host
(`localhost`, `127.0.0.1`, `[::1]`), or an app scheme such as `cursor://`, and never `javascript:`, `data:`, `file:`,
user info or a fragment. The consent page shows each new client and exactly where its credentials will be sent.

Security properties: PKCE S256 on both legs, exact redirect URI match, safe redirect URIs only, consent per client
(remembered 30 days), CSRF-protected consent,
single-use codes (5 min), rotating single-use refresh tokens, audience-bound tokens (RFC 8707), `iss` in the
authorization response (RFC 9207), codes/tokens stored by hash, IdP tokens encrypted (AES-GCM).

### Staying signed in

Users sign in once. After that the client keeps them signed in on its own:

1. **Access tokens expire with the IdP's.** The server token's `expires_in` is what is left of the IdP's access
   token, so a client never holds one longer than the sign-in behind it (60 minutes when the IdP sends no
   `expires_in` or its token has already expired; never more than 24 hours). When one expires the server answers
   `401`, and the client exchanges its refresh token at `/oauth/token` for a new pair. No login page, no consent.
2. **Refresh tokens rotate:** each is used once. Every refresh also extends the session, the refresh token and the
   client registration, so a user is only signed out after 30 days **without using** the server. An active user
   never signs in again.
3. **Retries are safe:** for 30 seconds after a refresh, the old refresh token returns the same new tokens again.
   Two requests refreshing at once, or a retry after a lost response, don't sign the user out. After that window,
   reuse is rejected.
4. **Restarts are safe:** sign-ins live in Redis (the `REDIS_*` settings, or your own connection factory, see [Redis](redis.md)),
   so a restart or deploy loses none of them, and every instance reads the same ones.

These periods are constants in `Core/Auth/Oidc/AuthLifetimes.cs`; only the signing key and the client registration
period (`AUTH_CLIENT_REGISTRATION_DAYS`) are settings.

Users are signed out when `AUTH_TOKEN_SIGNING_KEY` changes (it signs tokens and encrypts stored IdP tokens), when
Redis loses its data, or after the inactivity period. Several instances share one Redis and need the same
`AUTH_TOKEN_SIGNING_KEY` everywhere.

The store holds client registrations, sessions (user claims, encrypted IdP tokens) and hashed refresh tokens under the
`mcp-auth:` prefix: run a Redis with persistence and back it up like any other user data.

## Authorization

- `[Authorize]`: any signed-in user. `[AllowAnonymous]`: no scope needed; items a user can't call are hidden from lists.
- Policies in `Core/Auth/Policies.cs`: `Policies.PostsRead` (scope). Add your own there.
- Scope the feature, not the file. `posts:read` guards everything that returns post content: the
  `posts://{id}` resource, the `list_posts` tool and the `post_status_report` prompt. Gating one and leaving
  the others open protects nothing, because all three hand back the same fields.
- A tool that renders an MCP App is scoped like any other. `list_posts` carries `[McpAppUi]` and a policy;
  a caller without the scope does not see it in `tools/list` and cannot call it, so the view never opens.
- Scopes are read from `scope` and `scp` in any format, so policies work with every IdP.

## Scopes

Scopes are defined in code, in `Core/Auth/AppScopes.cs` (`mcp:tools`, `posts:read`), and advertised in the OAuth
metadata. A client gets **only the scopes it requests**; one that requests none is signed in with no extra
permissions, so tools behind a scope policy refuse it. To add a scope:

1. Add a constant to `AppScopes` and include it in `AppScopes.All`.
2. Add a policy for it in `Policies.cs`.
3. Use it: `[Authorize(Policy = Policies.YourScope)]`.

With `AUTH_ENABLE=false` the developer user has every scope.

## Roles, groups and other IdP claims

Every identity provider names and shapes these differently (`roles`, `groups`, `cognito:groups`, `realm_access`,
app roles, ...), so the template copies none of them. Scopes above are the server's own and work the same with every
IdP. When you do need an IdP claim, you decide which one:

1. Put it in the server token with an `ITokenClaimsEnricher`, which sees the IdP's claims
   ([users and claims](users-and-claims.md)): `context.Set("roles", context.IdpValues("roles").ToArray());`
2. Require it in a policy in `Policies.cs`, or read it in code:

```csharp
.AddPolicy("admin", policy => policy.RequireAuthenticatedUser().RequireClaim("roles", "admin"))

if (user.ClaimValues("roles").Contains("admin")) { ... }
```

To call your backend once per sign-in (sync the user, fetch permissions, refuse access) use an `ISignInHandler`; to
map or compute claims on every token (Keycloak's nested `realm_access.roles`, a tenant) use an `ITokenClaimsEnricher`. Reading claims in tools, services, middleware and filters: [users and claims](users-and-claims.md).
