using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Payments.Commands.ProcessPaymentWebhook;

/// <summary>
/// Verifies and processes a payment provider webhook exactly once.
/// </summary>
public sealed record ProcessPaymentWebhookCommand(string Payload, string Signature)
    : IRequest<Result<WebhookResultDto>>, ITransactionalCommand;
