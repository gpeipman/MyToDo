using System.Text.Json;
using MyToDo.Application.Common;
using MyToDo.Application.Dtos;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class WireJsonTests
{
    private sealed class Sample
    {
        public string DisplayName { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public StatusCode Status { get; set; }
        public Dictionary<string, int> Counts { get; set; } = new();
    }

    private enum StatusCode { InProgress, Done }

    [Fact]
    public void Serialize_UsesCamelCaseForPropertiesEnumsAndDictionaryKeys_AndKeepsNulls()
    {
        var sample = new Sample
        {
            DisplayName = "Alice",
            Notes = null,
            Status = StatusCode.InProgress,
            Counts = new Dictionary<string, int> { ["MyKey"] = 3 }
        };

        var json = WireJson.Serialize(sample);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("Alice", root.GetProperty("displayName").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("notes").ValueKind);
        Assert.Equal("inProgress", root.GetProperty("status").GetString());
        Assert.Equal(3, root.GetProperty("counts").GetProperty("myKey").GetInt32());
    }

    [Fact]
    public void Deserialize_IsCaseInsensitive()
    {
        var json = """{"displayName":"Alice","Status":"done","counts":{"MyKey":7}}""";

        var sample = WireJson.Deserialize<Sample>(json);

        Assert.NotNull(sample);
        Assert.Equal("Alice", sample.DisplayName);
        Assert.Equal(StatusCode.Done, sample.Status);
        Assert.Equal(7, sample.Counts["MyKey"]);
    }

    [Fact]
    public void RoundTrip_AuthResponse_PreservesProfile()
    {
        var response = new AuthResponse("token", TestData.Now,
            new UserProfile("id", "user@example.com", "User", TestData.Now));

        var result = WireJson.Deserialize<AuthResponse>(WireJson.Serialize(response));

        Assert.Equal(response, result);
    }
}
