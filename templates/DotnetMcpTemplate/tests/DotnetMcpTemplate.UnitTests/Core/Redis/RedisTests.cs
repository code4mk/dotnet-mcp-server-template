using System.ComponentModel.DataAnnotations;
using System.Net;
using DotnetMcpTemplate.Core.Redis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace DotnetMcpTemplate.UnitTests.Core.Redis;

public sealed class RedisTests
{
    [Fact]
    public void Host_port_user_password_database_and_tls()
    {
        var options = RedisConfiguration.Build(new RedisSettings
        {
            Host = "cache.example.com",
            Port = 6380,
            User = "app-user",
            Password = "p@ss",
            Database = 2,
            Ssl = true,
        });

        Assert.Equal("cache.example.com:6380", EndPoint(options.EndPoints.Single()));
        Assert.True(options.Ssl);
        Assert.Equal("cache.example.com", options.SslHost);
        Assert.Equal("app-user", options.User);
        Assert.Equal("p@ss", options.Password);
        Assert.Equal(2, options.DefaultDatabase);
        Assert.False(options.AbortOnConnectFail);
    }

    [Fact]
    public void Defaults_are_localhost_without_credentials()
    {
        var options = RedisConfiguration.Build(new RedisSettings { Password = "secret" });

        Assert.Equal("localhost:6379", EndPoint(options.EndPoints.Single()));
        Assert.False(options.Ssl);
        Assert.Null(options.User);
        Assert.Equal("secret", options.Password);
    }

    [Fact]
    public void Several_hosts_become_several_endpoints_with_their_own_ports()
    {
        var options = RedisConfiguration.Build(new RedisSettings { Host = "node1, node2:6380 ,node3" });

        Assert.Equal(["node1:6379", "node2:6380", "node3:6379"], options.EndPoints.Select(EndPoint));
    }

    [Fact]
    public void A_cluster_selects_no_database()
    {
        var options = RedisConfiguration.Build(new RedisSettings { Host = "node1,node2", Cluster = true });

        Assert.Null(options.DefaultDatabase);
        Assert.Equal(2, options.EndPoints.Count);
    }

    [Fact]
    public void A_cluster_with_a_database_is_refused()
    {
        var settings = new RedisSettings { Cluster = true, Database = 1 };

        var error = Assert.Single(settings.Validate(new ValidationContext(settings)));

        Assert.Contains("REDIS_DATABASE", error.ErrorMessage);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_custom_factory_replaces_the_default_in_either_order(bool customFirst)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        if (customFirst)
        {
            services.AddRedisConnectionFactory<FakeFactory>();
            services.AddAppRedis(configuration);
        }
        else
        {
            services.AddAppRedis(configuration);
            services.AddRedisConnectionFactory<FakeFactory>();
        }

        using var provider = services.BuildServiceProvider();

        Assert.IsType<FakeFactory>(provider.GetRequiredService<IRedisConnectionFactory>());
        Assert.Single(services, d => d.ServiceType == typeof(IRedisConnectionFactory));
    }

    [Fact]
    public async Task A_failed_connect_is_retried_on_the_next_call()
    {
        var factory = new FlakyFactory();
        await using var connection = new RedisConnection(factory);

        await Assert.ThrowsAsync<InvalidOperationException>(connection.GetAsync);
        await Assert.ThrowsAsync<InvalidOperationException>(connection.GetAsync);

        Assert.Equal(2, factory.Attempts);
    }

    [Fact]
    public void A_missing_host_is_refused()
    {
        Assert.Throws<ArgumentException>(() => RedisConfiguration.Build(new RedisSettings { Host = "  " }));
    }

    private static string EndPoint(EndPoint endPoint) => endPoint.ToString()!.Replace("Unspecified/", string.Empty);

    private sealed class FakeFactory : IRedisConnectionFactory
    {
        public Task<IConnectionMultiplexer> ConnectAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FlakyFactory : IRedisConnectionFactory
    {
        public int Attempts { get; private set; }

        public Task<IConnectionMultiplexer> ConnectAsync(CancellationToken cancellationToken)
        {
            Attempts++;
            return Task.FromException<IConnectionMultiplexer>(new InvalidOperationException("token endpoint down"));
        }
    }
}
