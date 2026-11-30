#pragma warning disable CA1848, CA1873

using ClinicBook.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace ClinicBook.Infrastructure.Notifications;

/// <summary>
/// Development SMS sender that logs masked delivery metadata.
/// </summary>
public sealed partial class LoggingSmsSender : ISmsSender
{
    private readonly ILogger<LoggingSmsSender> _logger;

    /// <summary>Initializes the sender.</summary>
    public LoggingSmsSender(ILogger<LoggingSmsSender> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            LogSmsDispatched(_logger, MaskPhone(phoneNumber), message?.Length ?? 0);
        }

        return Task.CompletedTask;
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "SMS notification dispatched to {MaskedPhone} with message length {Length}.")]
    private static partial void LogSmsDispatched(ILogger logger, string maskedPhone, int length);

    private static string MaskPhone(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return "***";
        }

        var trimmed = phoneNumber.Trim();
        return trimmed.Length <= 4 ? "****" : $"***{trimmed[^4..]}";
    }
}

#pragma warning restore CA1848, CA1873
