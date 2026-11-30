using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicBook.Infrastructure.Persistence;

/// <summary>
/// Host-level helpers for applying database migrations without exposing EF Core types to the API layer.
/// </summary>
public static class DatabaseMigrationExtensions
{
    /// <summary>
    /// Applies all pending migrations using the registered <see cref="AppDbContext"/>.
    /// </summary>
    public static async Task ApplyMigrationsAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
