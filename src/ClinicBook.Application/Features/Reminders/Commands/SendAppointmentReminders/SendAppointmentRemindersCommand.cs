using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Reminders.Commands.SendAppointmentReminders;

/// <summary>
/// Sends appointment reminders for configured windows.
/// </summary>
public sealed record SendAppointmentRemindersCommand : IRequest<Result>, ITransactionalCommand;
