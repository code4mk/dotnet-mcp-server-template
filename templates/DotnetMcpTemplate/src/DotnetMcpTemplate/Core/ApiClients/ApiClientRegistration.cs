using DotnetMcpTemplate.Core.ApiClients.Handlers;
using DotnetMcpTemplate.Core.Auth;
using DotnetMcpTemplate.Core.Common.Settings;
using Microsoft.Extensions.Http.Resilience;

namespace DotnetMcpTemplate.Core.ApiClients;

public static class ApiClientRegistration
{
    /// <summary>Timeout per attempt, and retries for transient failures (5xx, 408, 429, network errors).</summary>
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);
    private static readonly int RetryCount = 3;

    /// <summary>
    /// Registers a typed API client for one data source: {prefix}_BASE_URL plus the credentials <paramref name="auth"/>
    /// needs. Settings are validated immediately (startup fails with the variable names). Adds, in order:
    /// retries + circuit breaker + timeouts, authentication and the correlation id. Default headers, if the API needs
    /// any, go in the client's own class.
    /// </summary>
    public static IHttpClientBuilder AddApiClient<TClient, TImplementation>(
        this IServiceCollection services, IConfiguration configuration, string prefix, string auth = ApiAuthTypes.None)
        where TClient : class
        where TImplementation : ApiClient, TClient
    {
        var settings = ReadSettings(configuration, prefix, auth);
        services.AddKeyedSingleton(prefix, settings);

        var builder = services.AddHttpClient<TClient, TImplementation>(client =>
        {
            client.BaseAddress = new Uri(settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/");
            client.Timeout = Timeout.InfiniteTimeSpan;   // timeouts are handled by the resilience pipeline
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"DotnetMcpTemplate/{Core.Mcp.AppVersion.Current}");
        });

        // Outermost first: a retry re-runs the auth handler (fresh token) and keeps the correlation id.
        builder.AddStandardResilienceHandler(options =>
        {
            options.AttemptTimeout.Timeout = AttemptTimeout;
            options.TotalRequestTimeout.Timeout = AttemptTimeout * (RetryCount + 1) + TimeSpan.FromSeconds(RetryCount * 5);
            options.CircuitBreaker.SamplingDuration = AttemptTimeout * 2;
            options.Retry.MaxRetryAttempts = RetryCount;
            options.Retry.DisableForUnsafeHttpMethods();   // POST/PATCH/PUT/DELETE: safe only for idempotent APIs
        });

        switch (auth)
        {
            case ApiAuthTypes.Bearer:
                builder.AddHttpMessageHandler(() => new StaticHeaderHandler("Authorization", "Bearer " + settings.Token));
                break;
            case ApiAuthTypes.ApiKey:
                builder.AddHttpMessageHandler(() => new StaticHeaderHandler(settings.ApiKeyHeader, settings.ApiKey!));
                break;
            case ApiAuthTypes.Basic:
                builder.AddHttpMessageHandler(() => StaticHeaderHandler.Basic(settings.Username!, settings.Password ?? string.Empty));
                break;
            case ApiAuthTypes.ClientCredentials:
                services.AddKeyedSingleton(prefix, (sp, _) => new ClientCredentialsTokenProvider(
                    settings, sp.GetRequiredService<IHttpClientFactory>(), sp.GetRequiredService<TimeProvider>()));
                builder.AddHttpMessageHandler(sp => new ClientCredentialsHandler(sp.GetRequiredKeyedService<ClientCredentialsTokenProvider>(prefix)));
                break;
            case ApiAuthTypes.User:
                builder.AddHttpMessageHandler(sp => new UserTokenHandler(sp.GetRequiredService<IUpstreamTokenAccessor>(), prefix));
                break;
        }

        builder.AddHttpMessageHandler(sp => new CorrelationIdHandler(sp.GetRequiredService<IHttpContextAccessor>()));
        return builder;
    }

    public static ApiClientSettings ReadSettings(IConfiguration configuration, string prefix, string auth = ApiAuthTypes.None)
    {
        // Bind {prefix}_BASE_URL etc.: ConfigurationKeyName values start with "_", so bind against a prefixed view.
        var settings = new ApiClientSettings();
        new PrefixedConfiguration(configuration, prefix).Bind(settings);
        settings.Prefix = prefix;
        settings.Auth = auth;

        var errors = EnvSettingsValidation.Validate(settings, prefix);
        return errors.Count == 0
            ? settings
            : throw new InvalidOperationException($"Invalid settings for API client {prefix}: {string.Join("; ", errors)}");
    }

    /// <summary>Exposes {prefix}_NAME variables as _NAME for binding.</summary>
    private sealed class PrefixedConfiguration(IConfiguration inner, string prefix)
    {
        public void Bind(ApiClientSettings target)
        {
            var values = inner.AsEnumerable()
                .Where(pair => pair.Key.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase) && !pair.Key.Contains(':'))
                .ToDictionary(pair => pair.Key[prefix.Length..], pair => pair.Value, StringComparer.OrdinalIgnoreCase);

            new ConfigurationBuilder().AddInMemoryCollection(values).Build().Bind(target);
        }
    }
}
