namespace ClinicBook.Api.Middleware;

/// <summary>
/// Adds standard security headers and removes identifying headers.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private const string ApiCsp = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
    private const string SpaCsp = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
                                 "img-src 'self' data: https:; font-src 'self' data:; connect-src 'self' wss:; " +
                                 "object-src 'none'; base-uri 'self'; " +
                                 "form-action 'self' https://checkout.stripe.com https://*.stripe.com; " +
                                 "frame-ancestors 'none'; " +
                                 "navigate-to 'self' https://checkout.stripe.com https://*.stripe.com";
    private const string DevelopmentHtmlCsp = "default-src 'self'; script-src 'self' 'unsafe-inline'; " +
                                              "style-src 'self' 'unsafe-inline'; img-src 'self' data: https:; " +
                                              "font-src 'self' data:; connect-src 'self' ws: wss:; " +
                                              "object-src 'none'; base-uri 'self'; form-action 'self'; " +
                                              "frame-ancestors 'none'";

    private readonly RequestDelegate _next;
    private readonly IWebHostEnvironment _environment;

    /// <summary>Initializes a new instance of the <see cref="SecurityHeadersMiddleware"/> class.</summary>
    public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment environment)
    {
        _next = next;
        _environment = environment;
    }

    /// <summary>Invokes the middleware.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.Remove("Server");
        headers.Remove("X-Powered-By");
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=(), payment=()";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        headers["Content-Security-Policy"] = BuildCsp(context.Request.Path.Value ?? string.Empty);

        await _next(context).ConfigureAwait(false);
    }

    private string BuildCsp(string path)
    {
        var isSwagger = path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase);
        var isApiLike = isSwagger
                        || path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
                        || path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
                        || path.StartsWith("/hangfire", StringComparison.OrdinalIgnoreCase);

        if (!isApiLike)
        {
            return _environment.IsDevelopment() ? DevelopmentHtmlCsp : SpaCsp;
        }

        return _environment.IsDevelopment() && isSwagger ? DevelopmentHtmlCsp : ApiCsp;
    }
}
