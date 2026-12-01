using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace ClinicBook.Infrastructure.Identity;

/// <summary>
/// Manages authentication cookies for the current HTTP response.
/// </summary>
public sealed class AuthCookieManager : ClinicBook.Application.Common.Interfaces.IAuthCookieManager
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AuthCookieOptions _options;
    private readonly IHostEnvironmentAdapter _hostEnvironment;

    /// <summary>Initializes a new instance of the <see cref="AuthCookieManager"/> class.</summary>
    public AuthCookieManager(
        IHttpContextAccessor httpContextAccessor,
        IOptions<AuthCookieOptions> options,
        IHostEnvironmentAdapter hostEnvironment)
    {
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
        _hostEnvironment = hostEnvironment;
    }

    private HttpContext HttpContext => _httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("No active HTTP context.");

    /// <inheritdoc />
    public string? GetRefreshToken()
    {
        return HttpContext.Request.Cookies.TryGetValue(_options.RefreshTokenName, out var value) ? value : null;
    }

    /// <inheritdoc />
    public string? GetCsrfHeaderToken()
    {
        return HttpContext.Request.Headers.TryGetValue(_options.CsrfHeaderName, out var values) ? values.ToString() : null;
    }

    /// <inheritdoc />
    public string? GetCsrfCookieToken()
    {
        return HttpContext.Request.Cookies.TryGetValue(_options.CsrfCookieName, out var value) ? value : null;
    }

    /// <inheritdoc />
    public string EnsureCsrfCookieToken()
    {
        var existing = GetCsrfCookieToken();
        if (!string.IsNullOrWhiteSpace(existing))
        {
            return existing;
        }

        var token = TokenHelper.GenerateCsrfToken();
        HttpContext.Response.Cookies.Append(
            _options.CsrfCookieName,
            token,
            CreateCookieOptions("/", httpOnly: false));

        return token;
    }

    /// <inheritdoc />
    public void SetAuthCookies(string accessToken, DateTime accessTokenExpiresAtUtc, string refreshToken, DateTime refreshTokenExpiresAtUtc, string csrfToken)
    {
        var response = HttpContext.Response;
        response.Cookies.Append(
            _options.AccessTokenName,
            accessToken,
            CreateCookieOptions(
                "/api",
                httpOnly: true,
                expires: new DateTimeOffset(DateTime.SpecifyKind(accessTokenExpiresAtUtc, DateTimeKind.Utc))));

        response.Cookies.Append(
            _options.RefreshTokenName,
            refreshToken,
            CreateCookieOptions(
                "/api/v1/auth",
                httpOnly: true,
                expires: new DateTimeOffset(DateTime.SpecifyKind(refreshTokenExpiresAtUtc, DateTimeKind.Utc))));

        response.Cookies.Append(
            _options.CsrfCookieName,
            csrfToken,
            CreateCookieOptions(
                "/",
                httpOnly: false,
                expires: new DateTimeOffset(DateTime.SpecifyKind(refreshTokenExpiresAtUtc, DateTimeKind.Utc))));
    }

    /// <inheritdoc />
    public void ClearAuthCookies()
    {
        var response = HttpContext.Response;

        void Delete(string name, string path, bool httpOnly)
        {
            response.Cookies.Append(
                name,
                string.Empty,
                CreateCookieOptions(path, httpOnly, expires: DateTimeOffset.UnixEpoch));
        }

        Delete(_options.AccessTokenName, "/api", true);
        Delete(_options.RefreshTokenName, "/api/v1/auth", true);
        Delete(_options.CsrfCookieName, "/", false);
    }

    private CookieOptions CreateCookieOptions(string path, bool httpOnly, DateTimeOffset? expires = null)
    {
        var sameSite = _options.GetSameSiteMode();
        return new CookieOptions
        {
            HttpOnly = httpOnly,
            Secure = sameSite == SameSiteMode.None || _options.Secure,
            SameSite = sameSite,
            Path = path,
            Expires = expires,
            IsEssential = true,
            Domain = string.IsNullOrWhiteSpace(_options.Domain) ? null : _options.Domain
        };
    }
}

/// <summary>
/// Minimal environment adapter for infrastructure.
/// </summary>
public interface IHostEnvironmentAdapter
{
    /// <summary>Gets whether running in Development.</summary>
    bool IsDevelopment();

    /// <summary>Gets whether insecure cookies are explicitly allowed in development.</summary>
    bool IsDevelopmentInsecureCookiesAllowed();
}

/// <summary>
/// Default host environment adapter.
/// </summary>
public sealed class HostEnvironmentAdapter : IHostEnvironmentAdapter
{
    private readonly Microsoft.AspNetCore.Hosting.IWebHostEnvironment _environment;
    private readonly AuthCookieOptions _cookieOptions;

    /// <summary>Initializes adapter.</summary>
    public HostEnvironmentAdapter(Microsoft.AspNetCore.Hosting.IWebHostEnvironment environment, IOptions<AuthCookieOptions> cookieOptions)
    {
        _environment = environment;
        _cookieOptions = cookieOptions.Value;
    }

    /// <inheritdoc />
    public bool IsDevelopment() => string.Equals(_environment.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public bool IsDevelopmentInsecureCookiesAllowed() => IsDevelopment() && !_cookieOptions.Secure;
}
