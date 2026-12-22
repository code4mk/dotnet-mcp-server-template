# API clients

Each external API (data source) is a typed client in `Integrations/<Name>/` deriving from `ApiClient` (in
`Core/ApiClients/`) plus a set of `{PREFIX}_*` variables.

```csharp
public interface ICrmClient { Task<Customer?> GetCustomerAsync(string id, CancellationToken ct); }

public sealed class CrmClient(HttpClient http) : ApiClient(http), ICrmClient
{
    protected override string SourceName => "CRM";

    public Task<Customer?> GetCustomerAsync(string id, CancellationToken ct) =>
        GetAsync<Customer>($"customers/{Uri.EscapeDataString(id)}", cancellationToken: ct);
}

// Integrations/IntegrationsSetup.cs: CRM_BASE_URL, and CRM_API_KEY for the auth asked for here
services.AddApiClient<ICrmClient, CrmClient>(configuration, "CRM", ApiAuthTypes.ApiKey);
```

Layout: one folder per API (`Integrations/Crm/CrmClient.cs`, `Integrations/Crm/CrmModels.cs`), registered in
`Integrations/IntegrationsSetup.cs`. See `Integrations/SampleApi/` and `SAMPLE_API_BASE_URL` in `.env.example`.
Only services use clients; they map the API models to DTOs in `Models/` (enforced by the architecture tests).

`ApiClient` offers `GetAsync<T>`, `PostAsync<T>`, `PutAsync<T>`, `PatchAsync<T>`, `DeleteAsync`, per-request
`RequestHeaders`, query parameters, and `SendAsync(HttpRequestMessage)` for anything else. Async only. A header the
API needs on every call belongs in the client class (pass it per request), because the `HttpClient` is shared.

The only variable every client needs is its base URL; the auth you pass to `AddApiClient` decides which credentials
it reads, and startup fails with the missing variable's name.

| Auth | Variables | |
| --- | --- | --- |
| | `{PREFIX}_BASE_URL` | Required by every client. Base URL (path segments kept) |
| `ApiAuthTypes.None` | | The default |
| `ApiAuthTypes.Bearer` | `{PREFIX}_TOKEN` | `Authorization: Bearer ...` |
| `ApiAuthTypes.ApiKey` | `{PREFIX}_API_KEY`, `{PREFIX}_API_KEY_HEADER` | Header name defaults to `X-Api-Key` |
| `ApiAuthTypes.Basic` | `{PREFIX}_USERNAME`, `{PREFIX}_PASSWORD` | |
| `ApiAuthTypes.ClientCredentials` | `{PREFIX}_TOKEN_URL`, `{PREFIX}_CLIENT_ID`, `{PREFIX}_CLIENT_SECRET`, `{PREFIX}_SCOPE` | Token fetched and cached per client |
| `ApiAuthTypes.User` | | The signed-in user's IdP access token |

`ApiAuthTypes.User` calls the API with the signed-in user's IdP access token, refreshed automatically. It is not
the MCP client's token: forwarding that is forbidden by the MCP spec.

Every client gets the same resilience: a 30-second timeout per attempt, 3 retries with backoff for transient failures
(5xx, 408, 429, network) on safe methods only, a circuit breaker (Microsoft.Extensions.Http.Resilience), and the
`X-Correlation-Id` of the current request. Change them in `Core/ApiClients/ApiClientRegistration.cs`. Failures become
`ApiClientException` with a safe message for the model; details are logged only.
