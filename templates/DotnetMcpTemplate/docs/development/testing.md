# Testing

```bash
dotnet test                                   # everything
dotnet test tests/DotnetMcpTemplate.UnitTests # one project
dotnet test --filter "FullyQualifiedName~ToolTests"
cd ui && pnpm run typecheck                   # MCP App views
```

Tests mirror the source tree (`tests/*/Features/...`, `tests/*/Core/...`). CI runs all of them plus the UI build.

| Project | Tests | Speed |
| --- | --- | --- |
| `UnitTests` | Services, validation, auth helpers, API client plumbing. No server | Milliseconds |
| `IntegrationTests` | The real server in memory, called through a real MCP client: tools, resources, prompts, auth, the full OAuth flow | ~1 s |
| `ArchitectureTests` | Rules that keep the code consistent (below) | Milliseconds |

## Unit tests: services

Services take their API clients by interface, so pass a fake. `tests/*.UnitTests/Fakes/FakeSampleApiClient.cs` is
an in-memory `ISampleApiClient`:

```csharp
private readonly FakeSampleApiClient _api = new();
private readonly PostService _service;

public PostServiceTests() => _service = new PostService(_api);
```

A service with no external dependency needs no fake at all — `DashboardServiceTests` and `SearchServiceTests`
construct `new DashboardService(new DemoData())` and assert against it directly. Both kinds are in the
template on purpose: most services are one or the other.

Test business rules here (paging, limits, `AppException` kinds), not MCP shapes.

## Integration tests: the server as a client sees it

`McpServerFactory` starts the app with `WebApplicationFactory` and settings as environment variables (like
production), swaps external APIs for fakes, and connects a real `McpClient`:

```csharp
[Collection(ServerCollection.Name)]
public sealed class InvoiceToolTests(McpServerFactory factory) : IClassFixture<McpServerFactory>
{
    [Fact]
    public async Task Get_invoice_needs_the_invoices_scope()
    {
        await using var client = await factory.ConnectAsync(TestAuthProvider.Token("alice", scopes: "mcp:tools"));
        var result = await client.CallToolAsync("get_invoice", new Dictionary<string, object?> { ["number"] = "INV-000123" });

        Assert.True(result.IsError);
    }
}
```

- **Auth:** `TestAuthServerFactory` accepts `Bearer test|{userId}|{scopes}` instead of a sign-in. Build tokens with
  `TestAuthProvider.Token("alice", scopes: "mcp:tools posts:read")`. The MCP endpoint itself is behind
  `RequireAuthorization()`, so `null` is refused with 401 rather than connecting anonymously.
- **Fakes:** override `ConfigureTestServices` in a factory subclass to replace more services.
- **Settings:** pass overrides to the protected `McpServerFactory(overrides)` constructor (see
  `OidcProxyServerFactory`, which runs the whole OAuth flow against `FakeIdentityProvider`).
- **No Redis needed:** `OidcProxyServerFactory` replaces the Redis sign-in store with one in-memory store shared by
  every test server, so restarts and several instances behave as they do with a real Redis.
- **Every class joins `[Collection(ServerCollection.Name)]`:** settings are environment variables read at startup,
  so servers must not start in parallel.

## Architecture tests

`McpConventionTests` fail the build when:

- a tool, resource or prompt class has neither `[Authorize]` nor `[AllowAnonymous]`;
- a tool or prompt has no explicit, unique `Name`, or a resource no `UriTemplate` and `Name`;
- a tool, resource or prompt uses an API client (`Core/ApiClients`, `Integrations/`) instead of a service;
- a service depends on MCP types, or a service interface exposes API client models instead of DTOs.

Add a rule here when a code review comment keeps repeating.

## MCP App views

`pnpm typecheck` and `pnpm build` run in CI, which also fails when the committed build in
`src/DotnetMcpTemplate/ui/` is stale. The tool map in `mcp-app/src/types.ts` ties each tool name to the response
types in `src/contract.ts`, so a C# record change that breaks a view is a compile error rather than a blank
panel. Preview every state with `pnpm dev` and its scenarios (`empty`, `slow`, `failing`, `standalone`, `dark`).

The server's own side is tested in `UnitTests/Core/Mcp/UiBundlesTests.cs`: the manifest it refuses, and the
ways inlining an entry can go wrong.
