using System.Net;
using Microsoft.Extensions.Configuration;
using DotnetMcpTemplate.Core.ApiClients;
using DotnetMcpTemplate.Integrations.SampleApi;

namespace DotnetMcpTemplate.UnitTests.Core.ApiClients;

public sealed class ApiClientTests
{
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        /// <summary>Read here, not from LastRequest: HttpClient disposes the request content once it is sent.</summary>
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
        }
    }

    private static (SampleApiClient Client, StubHandler Handler) Create(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(status, body);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.example.com/v1/") };
        return (new SampleApiClient(http), handler);
    }

    [Fact]
    public async Task Get_deserializes_json_and_keeps_base_path()
    {
        var (client, handler) = Create(HttpStatusCode.OK, """{"id":1,"name":"Leanne","username":"Bret","email":"l@example.com"}""");

        var user = await client.GetUserAsync(1, CancellationToken.None);

        Assert.Equal("Leanne", user!.Name);
        Assert.Equal("https://api.example.com/v1/users/1", handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task Query_parameters_are_added()
    {
        var (client, handler) = Create(HttpStatusCode.OK, "[]");

        await client.GetPostsAsync(7, CancellationToken.None);

        Assert.Equal("https://api.example.com/v1/posts?userId=7", handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task Post_sends_a_json_body_to_the_right_url()
    {
        // The only POST the template makes. Nothing in the sample app calls CreatePostAsync, so without this
        // the request-with-a-body path in ApiClient would be unexercised.
        var (client, handler) = Create(HttpStatusCode.Created, """{"id":101,"userId":1,"title":"New","body":"Body"}""");

        var created = await client.CreatePostAsync(new SampleCreatePost(1, "New", "Body"), CancellationToken.None);

        Assert.Equal(101, created.Id);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("https://api.example.com/v1/posts", handler.LastRequest.RequestUri!.ToString());

        Assert.Contains("\"title\":\"New\"", handler.LastBody);
    }

    [Fact]
    public async Task Not_found_maps_to_null_in_the_client()
    {
        var (client, _) = Create(HttpStatusCode.NotFound, "{}");
        Assert.Null(await client.GetUserAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task Server_errors_become_safe_messages()
    {
        var (client, _) = Create(HttpStatusCode.InternalServerError, """{"stack":"secret internals"}""");

        var exception = await Assert.ThrowsAsync<ApiClientException>(() => client.GetUsersAsync(CancellationToken.None));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
        Assert.DoesNotContain("secret", exception.SafeMessage);
    }

    [Fact]
    public void Settings_errors_name_the_variables()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["CRM_BASE_URL"] = "not-a-url" })
            .Build();

        var exception = Assert.Throws<InvalidOperationException>(() => ApiClientRegistration.ReadSettings(configuration, "CRM"));

        Assert.Contains("CRM_BASE_URL", exception.Message);
    }

    [Fact]
    public void Credentials_the_chosen_auth_needs_are_required()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["CRM_BASE_URL"] = "https://crm.test/" })
            .Build();

        var exception = Assert.Throws<InvalidOperationException>(
            () => ApiClientRegistration.ReadSettings(configuration, "CRM", ApiAuthTypes.ApiKey));

        Assert.Contains("CRM_API_KEY", exception.Message);
    }
}
