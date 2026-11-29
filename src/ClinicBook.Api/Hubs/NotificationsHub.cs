using System.Security.Claims;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ClinicBook.Api.Hubs;

/// <summary>
/// SignalR hub for real-time user notifications.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    private readonly IRepository<Provider> _providers;

    /// <summary>Initializes the hub.</summary>
    public NotificationsHub(IRepository<Provider> providers)
    {
        _providers = providers;
    }

    /// <inheritdoc />
    public override async Task OnConnectedAsync()
    {
        var userId = ResolveUserId(Context.User);
        if (userId.HasValue)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId.Value}").ConfigureAwait(false);

            var providers = await _providers.ListAsync(
                new ProviderByUserId(userId.Value),
                Context.ConnectionAborted).ConfigureAwait(false);
            foreach (var provider in providers)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"provider:{provider.Id}").ConfigureAwait(false);
            }
        }

        await base.OnConnectedAsync().ConfigureAwait(false);
    }

    private static Guid? ResolveUserId(ClaimsPrincipal? principal)
    {
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private sealed class ProviderByUserId : Specification<Provider>
    {
        public ProviderByUserId(Guid userId)
        {
            Criteria = p => p.UserId == userId && !p.IsDeleted;
        }
    }
}
