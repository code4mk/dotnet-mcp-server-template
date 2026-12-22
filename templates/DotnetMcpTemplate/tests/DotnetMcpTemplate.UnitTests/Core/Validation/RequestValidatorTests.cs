using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using DotnetMcpTemplate.Models.Requests;
using DotnetMcpTemplate.Core.Validation;

namespace DotnetMcpTemplate.UnitTests.Core.Validation;

public sealed class RequestValidatorTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Stand-ins for tool methods.
    private static void Search([Required, StringLength(100, MinimumLength = 2)] string query, [Range(1, 20)] int limit = 5, CancellationToken cancellationToken = default) { }

    private static void ListPosts(ListPostsRequest request) { }

    private static IReadOnlyList<ValidationError> Validate(string method, string json) =>
        RequestValidator.Validate(
            typeof(RequestValidatorTests).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!,
            JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json),
            type => type == typeof(CancellationToken),
            Json);

    [Fact]
    public void Valid_primitive_arguments_pass()
    {
        Assert.Empty(Validate(nameof(Search), """{"query":"website","limit":3}"""));
    }

    [Fact]
    public void Missing_required_argument_is_reported()
    {
        var error = Assert.Single(Validate(nameof(Search), "{}"));
        Assert.Equal("query", error.Path);
    }

    [Fact]
    public void Parameter_attributes_are_checked()
    {
        var errors = Validate(nameof(Search), """{"query":"a","limit":50}""");
        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, e => e.Path == "limit");
    }

    [Fact]
    public void Wrong_type_is_reported_clearly()
    {
        var error = Assert.Single(Validate(nameof(Search), """{"query":"website","limit":"many"}"""));
        Assert.Contains("a number", error.Message);
    }

    [Fact]
    public void Request_object_properties_use_json_paths()
    {
        var errors = Validate(nameof(ListPosts), """{"request":{"ownerUserId":99,"page":0,"pageSize":10}}""");
        Assert.Contains(errors, e => e.Path == "request.ownerUserId");
        Assert.Contains(errors, e => e.Path == "request.page");
    }

    [Fact]
    public void Cross_field_rules_run_when_fields_are_valid()
    {
        // Page and pageSize are each in range, so every attribute passes and IValidatableObject gets to run.
        // That ordering is the point: a cross-field rule may assume the single-field ones already hold.
        var error = Assert.Single(Validate(nameof(ListPosts), """{"request":{"ownerUserId":null,"page":200,"pageSize":50}}"""));
        Assert.Equal("request.page", error.Path);
        Assert.Contains("ownerUserId", error.Message);
    }

    [Fact]
    public void Cross_field_rules_do_not_run_while_a_field_is_invalid()
    {
        // pageSize is out of range AND the pair would trip the deep-paging rule. Only the attribute failure
        // is reported: reporting a rule derived from a value already known to be wrong misleads the model.
        var errors = Validate(nameof(ListPosts), """{"request":{"ownerUserId":null,"page":200,"pageSize":500}}""");

        Assert.Equal("request.pageSize", Assert.Single(errors).Path);
    }

    [Fact]
    public void Format_lists_every_error()
    {
        var text = RequestValidator.Format("search", [new("query", "query is required."), new("limit", "too big")]);
        Assert.StartsWith("Invalid arguments for search:", text);
        Assert.Contains("- limit: too big", text);
    }
}
