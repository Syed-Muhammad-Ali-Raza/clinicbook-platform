namespace ClinicBook.Api.Configuration;

/// <summary>
/// Reads CORS origins from either indexed configuration keys or a comma-separated value.
/// </summary>
internal static class CorsOrigins
{
    /// <summary>Reads the configured browser origins.</summary>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The normalized origin list.</returns>
    public static string[] Read(IConfiguration configuration)
    {
        var indexed = configuration.GetSection("Cors:AllowedOrigins")
            .GetChildren()
            .Where(child => int.TryParse(child.Key, out _))
            .Select(child => child.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!.Trim())
            .ToArray();

        if (indexed.Length > 0)
        {
            return indexed;
        }

        var raw = configuration["Cors:AllowedOrigins"];
        return string.IsNullOrWhiteSpace(raw)
            ? []
            : raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
