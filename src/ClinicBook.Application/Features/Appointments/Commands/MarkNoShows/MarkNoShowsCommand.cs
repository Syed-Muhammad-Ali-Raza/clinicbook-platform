using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.MarkNoShows;

/// <summary>
/// Marks overdue confirmed appointments as no-shows.
/// </summary>
public sealed record MarkNoShowsCommand : IRequest<Result>, ITransactionalCommand;
