using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.Commands.UpdateAdminUser;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Application.Features.Admin.Queries.GetDashboardSummary;
using ClinicBook.Application.Features.Admin.Queries.GetNoShowReport;
using ClinicBook.Application.Features.Admin.Queries.GetRevenueReport;
using ClinicBook.Application.Features.Admin.Queries.GetUtilizationReport;
using ClinicBook.Application.Features.Admin.Queries.ListAdminUsers;
using ClinicBook.Application.Features.Admin.Queries.ListAuditLogs;
using ClinicBook.Application.Features.Clinics.Commands.DeleteClinic;
using ClinicBook.Application.Features.Clinics.Commands.UpdateClinic;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using FluentAssertions;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class Phase9AdminTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid ActorId = Guid.NewGuid();

    private static readonly AdminUserDto User = new(
        Guid.NewGuid(),
        "user@example.com",
        "Test User",
        Guid.NewGuid(),
        true,
        true,
        [AdminRoles.Patient]);

    [Fact]
    public async Task Dashboard_ShouldReturnReportAndAuditRead()
    {
        var reports = new Mock<IAdminReportService>();
        var summary = new AdminDashboardSummaryDto(Now.AddDays(-30), Now, null, [new MoneyDto("USD", 1000, 100, 900)], 4, 3, 60m, 25m);
        reports.Setup(r => r.GetDashboardSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);
        var audit = new Mock<IAuditService>();
        var handler = new GetDashboardSummaryQueryHandler(reports.Object, Clock(), CurrentUser(), audit.Object);

        var result = await handler.Handle(new GetDashboardSummaryQuery(null, null, null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(summary);
        VerifyAudit(audit, "Admin.DashboardViewed", Times.Once());
    }

    [Fact]
    public async Task Reports_ShouldRejectClinicOutsideCurrentScope()
    {
        var scopedClinic = Guid.NewGuid();
        var otherClinic = Guid.NewGuid();
        var reports = new Mock<IAdminReportService>();
        var handler = new GetRevenueReportQueryHandler(reports.Object, Clock(), CurrentUser(scopedClinic), Mock.Of<IAuditService>());

        var result = await handler.Handle(
            new GetRevenueReportQuery(Now.AddDays(-7), Now, otherClinic),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Admin.ClinicScope");
        result.Error.Type.Should().Be(ErrorType.Forbidden);
        reports.Verify(r => r.GetRevenueReportAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RevenueReport_ShouldPassResolvedWindowAndScopeToService()
    {
        var clinicId = Guid.NewGuid();
        var report = new RevenueReportDto(Now.AddDays(-7), Now, clinicId, [], []);
        var reports = new Mock<IAdminReportService>();
        reports.Setup(r => r.GetRevenueReportAsync(Now.AddDays(-7), Now, clinicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        var audit = new Mock<IAuditService>();
        var handler = new GetRevenueReportQueryHandler(reports.Object, Clock(), CurrentUser(), audit.Object);

        var result = await handler.Handle(
            new GetRevenueReportQuery(Now.AddDays(-7), Now, clinicId),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(report);
        VerifyAudit(audit, "Admin.RevenueReportViewed", Times.Once());
    }

    [Fact]
    public async Task NoShowReport_ShouldReturnServiceResult()
    {
        var report = new NoShowReportDto(Now.AddDays(-7), Now, null, 10, 2, 16.67m);
        var reports = new Mock<IAdminReportService>();
        reports.Setup(r => r.GetNoShowReportAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        var handler = new GetNoShowReportQueryHandler(reports.Object, Clock(), CurrentUser(), Mock.Of<IAuditService>());

        var result = await handler.Handle(new GetNoShowReportQuery(Now.AddDays(-7), Now, null), CancellationToken.None);

        result.Value.Should().Be(report);
    }

    [Fact]
    public async Task UtilizationReport_ShouldPassProviderFilter()
    {
        var providerId = Guid.NewGuid();
        var report = new UtilizationReportDto(Now.AddDays(-7), Now, null, providerId, 600, 1200, 50m);
        var reports = new Mock<IAdminReportService>();
        reports.Setup(r => r.GetUtilizationReportAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        var handler = new GetUtilizationReportQueryHandler(reports.Object, Clock(), CurrentUser(), Mock.Of<IAuditService>());

        var result = await handler.Handle(
            new GetUtilizationReportQuery(Now.AddDays(-7), Now, null, providerId),
            CancellationToken.None);

        result.Value.Should().Be(report);
    }

    [Fact]
    public void ReportValidators_ShouldRejectReversedAndOversizedWindows()
    {
        new GetDashboardSummaryQueryValidator().Validate(new GetDashboardSummaryQuery(Now, Now.AddDays(-1), null))
            .IsValid.Should().BeFalse();
        new GetRevenueReportQueryValidator().Validate(new GetRevenueReportQuery(Now.AddDays(-400), Now, null))
            .IsValid.Should().BeFalse();
        new GetNoShowReportQueryValidator().Validate(new GetNoShowReportQuery(Now.AddDays(-1), Now, null))
            .IsValid.Should().BeTrue();
        new GetUtilizationReportQueryValidator().Validate(new GetUtilizationReportQuery(Now.AddDays(-1), Now, null, null))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ListAuditLogs_ShouldPageFilterAndAuditAccess()
    {
        var log = new AuditLog
        {
            Action = "Auth.Login",
            OccurredAtUtc = Now.AddMinutes(-5),
            Outcome = "Success"
        };
        var repo = new Mock<IRepository<AuditLog>>();
        repo.Setup(r => r.ListAsync(It.IsAny<ISpecification<AuditLog>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([log]);
        repo.Setup(r => r.CountAsync(It.IsAny<ISpecification<AuditLog>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        var audit = new Mock<IAuditService>();
        var handler = new ListAuditLogsQueryHandler(repo.Object, CurrentUser(), audit.Object);

        var result = await handler.Handle(new ListAuditLogsQuery(null, null, null, "Auth", null, null, null, 1, 20), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().ContainSingle();
        result.Value.Items[0].Action.Should().Be("Auth.Login");
        VerifyAudit(audit, "Admin.AuditLogsListed", Times.Once());
    }

    [Fact]
    public void ListAuditLogsValidator_ShouldCapPageSize()
    {
        var validator = new ListAuditLogsQueryValidator();

        validator.Validate(new ListAuditLogsQuery(null, null, null, null, null, null, null, 1, 500))
            .IsValid.Should().BeFalse();
        validator.Validate(new ListAuditLogsQuery(null, null, null, null, null, null, null, 0, 20))
            .IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ListAdminUsers_ShouldUseServiceAndAuditAccess()
    {
        var paged = new PagedResult<AdminUserDto>([User], 1, 1, 20);
        var users = new Mock<IAdminUserService>();
        users.Setup(s => s.ListAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<Guid?>(), It.IsAny<bool?>(), 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(paged);
        var audit = new Mock<IAuditService>();
        var handler = new ListAdminUsersQueryHandler(users.Object, CurrentUser(), audit.Object);

        var result = await handler.Handle(new ListAdminUsersQuery(null, null, null, null, 1, 20), CancellationToken.None);

        result.Value.Should().Be(paged);
        VerifyAudit(audit, "Admin.UsersListed", Times.Once());
    }

    [Fact]
    public async Task UpdateAdminUser_ShouldAuditSuccess()
    {
        var users = new Mock<IAdminUserService>();
        users.Setup(s => s.UpdateAsync(User.Id, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<Guid?>(), true, ActorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AdminUserDto>.Success(User));
        var audit = new Mock<IAuditService>();
        var handler = new UpdateAdminUserCommandHandler(users.Object, CurrentUser(), audit.Object);

        var result = await handler.Handle(new UpdateAdminUserCommand(User.Id, [AdminRoles.Patient], null, true), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        VerifyAudit(audit, "Admin.UserUpdated", Times.Once());
    }

    [Fact]
    public void UpdateAdminUserValidator_ShouldRejectUnknownRoles()
    {
        var validator = new UpdateAdminUserCommandValidator();

        var result = validator.Validate(new UpdateAdminUserCommand(User.Id, ["SuperUser"], null, true));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateClinic_ShouldUpdateFieldsAndAudit()
    {
        var clinic = new Clinic { Name = "Old", TimeZone = "UTC", IsActive = true };
        var repo = new Mock<IRepository<Clinic>>();
        repo.Setup(r => r.GetByIdAsync(clinic.Id, It.IsAny<CancellationToken>())).ReturnsAsync(clinic);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var audit = new Mock<IAuditService>();
        var handler = new UpdateClinicCommandHandler(repo.Object, uow.Object, CurrentUser(), audit.Object);

        var result = await handler.Handle(
            new UpdateClinicCommand(clinic.Id, "New", "Address", null, null, "Europe/London", false),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        clinic.Name.Should().Be("New");
        clinic.TimeZone.Should().Be("Europe/London");
        clinic.IsActive.Should().BeFalse();
        repo.Verify(r => r.Update(clinic), Times.Once);
        VerifyAudit(audit, "Admin.ClinicUpdated", Times.Once());
    }

    [Fact]
    public async Task UpdateClinic_ShouldReturnNotFoundForUnknownClinic()
    {
        var repo = new Mock<IRepository<Clinic>>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Clinic?)null);
        var handler = new UpdateClinicCommandHandler(repo.Object, Mock.Of<IUnitOfWork>(), CurrentUser(), Mock.Of<IAuditService>());

        var result = await handler.Handle(
            new UpdateClinicCommand(Guid.NewGuid(), "New", null, null, null, "UTC", true),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Clinic.NotFound");
    }

    [Fact]
    public async Task DeleteClinic_ShouldSoftDeleteAndAudit()
    {
        var clinic = new Clinic { Name = "Clinic", TimeZone = "UTC" };
        var repo = new Mock<IRepository<Clinic>>();
        repo.Setup(r => r.GetByIdAsync(clinic.Id, It.IsAny<CancellationToken>())).ReturnsAsync(clinic);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var audit = new Mock<IAuditService>();
        var handler = new DeleteClinicCommandHandler(repo.Object, uow.Object, CurrentUser(), audit.Object);

        var result = await handler.Handle(new DeleteClinicCommand(clinic.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        repo.Verify(r => r.Remove(clinic), Times.Once);
        VerifyAudit(audit, "Admin.ClinicDeleted", Times.Once());
    }

    [Fact]
    public void ClinicValidators_ShouldRejectInvalidValues()
    {
        new UpdateClinicCommandValidator().Validate(new UpdateClinicCommand(Guid.NewGuid(), string.Empty, null, null, null, "UTC", true))
            .IsValid.Should().BeFalse();
        new DeleteClinicCommandValidator().Validate(new DeleteClinicCommand(Guid.Empty))
            .IsValid.Should().BeFalse();
    }

    private static IClock Clock() => Mock.Of<IClock>(c => c.UtcNow == Now);

    private static ICurrentUser CurrentUser(Guid? clinicId = null)
    {
        var user = new Mock<ICurrentUser>();
        user.Setup(u => u.UserId).Returns(ActorId);
        user.Setup(u => u.IsAuthenticated).Returns(true);
        user.Setup(u => u.Roles).Returns([AdminRoles.Admin]);
        user.Setup(u => u.ClinicId).Returns(clinicId);
        return user.Object;
    }

    private static void VerifyAudit(Mock<IAuditService> audit, string action, Times times)
        => audit.Verify(a => a.LogAsync(
            action,
            It.IsAny<string>(),
            It.IsAny<Guid?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), times);
}
