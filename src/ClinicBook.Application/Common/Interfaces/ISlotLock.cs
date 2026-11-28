namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Short-lived distributed lock used to serialize hold creation for the same provider slot.
/// </summary>
public interface ISlotLock
{
    /// <summary>
    /// Attempts to acquire a lock for the given resource.
    /// </summary>
    /// <param name="resourceKey">Stable resource key, for example <c>provider:{id}:slot:{start}</c>.</param>
    /// <param name="expiry">Maximum lifetime of the lock.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A release handle when acquired; otherwise <see langword="null"/>.</returns>
    Task<IDisposable?> AcquireAsync(string resourceKey, TimeSpan expiry, CancellationToken cancellationToken);
}
