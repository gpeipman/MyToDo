using System.Text;
using Microsoft.Extensions.Configuration;

namespace MyToDo.Api.Services;

public sealed record JwtSettings(string Secret, string Issuer, string Audience, int ExpiryMinutes)
{
    /// <summary>HS256 requires a signing key of at least 256 bits.</summary>
    private const int MinimumSecretBytes = 32;

    /// <summary>
    /// Reads the JWT settings from configuration. There is deliberately no default signing key:
    /// the application refuses to start unless configuration supplies a sufficiently long
    /// Jwt:Secret.
    /// </summary>
    public static JwtSettings Bind(IConfiguration configuration)
    {
        var section = configuration.GetSection("Jwt");

        var secret = section["Secret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < MinimumSecretBytes)
            throw new InvalidOperationException(
                "Jwt:Secret is not configured or is shorter than 32 bytes. "
                + "The application will not start without a signing key. "
                + "Provide it through configuration, for example the Jwt__Secret environment variable.");

        var expiryMinutes = section.GetValue("ExpiryMinutes", 720);
        if (expiryMinutes <= 0)
            throw new InvalidOperationException("Jwt:ExpiryMinutes must be greater than zero.");

        return new JwtSettings(
            secret,
            section["Issuer"] ?? "MyToDo",
            section["Audience"] ?? "MyToDoClients",
            expiryMinutes);
    }
}
