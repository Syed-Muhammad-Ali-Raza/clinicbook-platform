using Hangfire.Dashboard;

namespace ClinicBook.Api.Authorization;

/// <summary>
/// Restricts the Hangfire dashboard to authenticated administrators.
/// </summary>
public sealed class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
{
    /// <summary>
    /// Returns true only when the current principal is an authenticated administrator.
    /// </summary>
    /// <param name="context">Hangfire dashboard context.</param>
    /// <returns>True when access is allowed.</returns>
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        return httpContext.User?.Identity?.IsAuthenticated == true &&
               httpContext.User.IsInRole("Admin");
    }
}
