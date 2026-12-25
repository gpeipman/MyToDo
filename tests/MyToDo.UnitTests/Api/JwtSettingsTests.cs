using Microsoft.Extensions.Configuration;
using MyToDo.Api.Services;
using Xunit;

namespace MyToDo.UnitTests.Api;

public sealed class JwtSettingsTests
{
    private static IConfiguration Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("short-secret")]
    public void Bind_MissingOrTooShortSecret_Throws(string? secret)
    {
        var config = Config(new() { ["Jwt:Secret"] = secret });

        var error = Assert.Throws<InvalidOperationException>(() => JwtSettings.Bind(config));

        Assert.Contains("Jwt:Secret", error.Message);
    }

    [Fact]
    public void Bind_SecretLengthIsMeasuredInUtf8Bytes()
    {
        var tooFewBytes = Config(new() { ["Jwt:Secret"] = new string('a', 31) });
        Assert.Throws<InvalidOperationException>(() => JwtSettings.Bind(tooFewBytes));

        var enoughBytes = Config(new() { ["Jwt:Secret"] = new string('ä', 11) }); // 22 bytes
        Assert.Throws<InvalidOperationException>(() => JwtSettings.Bind(enoughBytes));

        var validUtf8 = new string('ä', 16); // 32 bytes
        var settings = JwtSettings.Bind(Config(new() { ["Jwt:Secret"] = validUtf8 }));
        Assert.Equal(validUtf8, settings.Secret);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public void Bind_NonPositiveExpiry_Throws(string expiry)
    {
        var config = Config(new()
        {
            ["Jwt:Secret"] = new string('s', 32),
            ["Jwt:ExpiryMinutes"] = expiry
        });

        var error = Assert.Throws<InvalidOperationException>(() => JwtSettings.Bind(config));
        Assert.Contains("Jwt:ExpiryMinutes", error.Message);
    }

    [Fact]
    public void Bind_UsesDefaults_AndAllowsOverrides()
    {
        var defaults = JwtSettings.Bind(Config(new() { ["Jwt:Secret"] = new string('s', 32) }));
        Assert.Equal("MyToDo", defaults.Issuer);
        Assert.Equal("MyToDoClients", defaults.Audience);
        Assert.Equal(720, defaults.ExpiryMinutes);

        var custom = JwtSettings.Bind(Config(new()
        {
            ["Jwt:Secret"] = new string('s', 32),
            ["Jwt:Issuer"] = "Issuer",
            ["Jwt:Audience"] = "Audience",
            ["Jwt:ExpiryMinutes"] = "60"
        }));
        Assert.Equal("Issuer", custom.Issuer);
        Assert.Equal("Audience", custom.Audience);
        Assert.Equal(60, custom.ExpiryMinutes);
    }
}
