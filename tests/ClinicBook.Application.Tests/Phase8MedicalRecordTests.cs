using System.Security.Cryptography;
using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Attachments;
using ClinicBook.Application.Features.Attachments.Commands.UploadAttachment;
using ClinicBook.Application.Features.Attachments.Queries.DownloadAttachmentContent;
using ClinicBook.Application.Features.MedicalRecords;
using ClinicBook.Application.Features.MedicalRecords.Commands.CreateMedicalNote;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class Phase8MedicalRecordTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MedicalNote_ShouldUpdateAndArchive()
    {
        var note = MedicalNote.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Visit", [1, 2, 3], Now);

        note.Update("Follow-up", [4, 5], Now.AddMinutes(5));
        note.Title.Should().Be("Follow-up");
        note.EncryptedContent.Should().Equal((byte)4, (byte)5);
        note.UpdatedAtUtc.Should().Be(Now.AddMinutes(5));

        note.Archive(Now.AddMinutes(10));
        note.IsDeleted.Should().BeTrue();
        note.DeletedAtUtc.Should().Be(Now.AddMinutes(10));
        note.UpdatedAtUtc.Should().Be(Now.AddMinutes(10));
    }

    [Fact]
    public void Attachment_ShouldTrackScanStatusAndArchive()
    {
        var attachment = Attachment.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            [1, 2], "application/pdf", 3, "DIGEST", "storage-key", Now);

        attachment.ScanStatus.Should().Be(AttachmentScanStatus.Pending);
        attachment.MarkScanClean();
        attachment.ScanStatus.Should().Be(AttachmentScanStatus.Clean);
        attachment.MarkScanInfected();
        attachment.ScanStatus.Should().Be(AttachmentScanStatus.Infected);

        attachment.Archive(Now.AddMinutes(2));
        attachment.IsDeleted.Should().BeTrue();
        attachment.DeletedAtUtc.Should().Be(Now.AddMinutes(2));
    }

    [Fact]
    public void AccessGuard_ShouldDenyPatientWriteButAllowRead()
    {
        var patientId = Guid.NewGuid();
        var user = CurrentUser(patientId, "Patient");

        var writeError = MedicalRecordAccessGuard.Check(
            patientId, Guid.NewGuid(), Guid.NewGuid(), user.Object, requireWrite: true);
        writeError.Should().NotBeNull();
        writeError!.Type.Should().Be(ErrorType.Forbidden);

        MedicalRecordAccessGuard.Check(
            patientId, Guid.NewGuid(), Guid.NewGuid(), user.Object, requireWrite: false).Should().BeNull();
    }

    [Fact]
    public void AccessGuard_ShouldDenyDoctorFromAnotherProvider()
    {
        var userId = Guid.NewGuid();
        var user = CurrentUser(userId, "Doctor");

        var error = MedicalRecordAccessGuard.Check(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), user.Object, requireWrite: false);
        error.Should().NotBeNull();
        error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public void AccessGuard_ShouldDenyStaffOutsideClinicScope()
    {
        var userId = Guid.NewGuid();
        var user = CurrentUser(userId, "ClinicManager");
        user.Setup(u => u.ClinicId).Returns(Guid.NewGuid());

        var error = MedicalRecordAccessGuard.Check(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), user.Object, requireWrite: false);
        error.Should().NotBeNull();
        error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public void AllowedFileTypes_ShouldRejectMismatchedExtensionMimeAndMagicBytes()
    {
        var pdf = "%PDF-1.7"u8.ToArray();

        AllowedFileTypes.IsAllowed("report.pdf", "application/pdf", pdf).Should().BeTrue();
        AllowedFileTypes.IsAllowed("report.exe", "application/pdf", pdf).Should().BeFalse();
        AllowedFileTypes.IsAllowed("report.pdf", "image/png", pdf).Should().BeFalse();
        AllowedFileTypes.IsAllowed("report.pdf", "application/pdf", "not-a-pdf"u8.ToArray()).Should().BeFalse();
    }

    [Fact]
    public void EncryptionService_ShouldRoundTripBytesAndStrings()
    {
        var encryption = new StubAesGcmEncryptionService();
        const string plaintext = "Sensitive clinical content";

        var ciphertext = encryption.EncryptBytes(Encoding.UTF8.GetBytes(plaintext));
        encryption.Decrypt(ciphertext).Should().Be(plaintext);
        encryption.DecryptBytes(ciphertext).Should().Equal(Encoding.UTF8.GetBytes(plaintext));
        encryption.Decrypt(Convert.FromBase64String(encryption.Encrypt(plaintext))).Should().Be(plaintext);
    }

    [Fact]
    public async Task DownloadAttachmentContent_ShouldRejectTamperedSignature()
    {
        var fixture = new DownloadFixture(Now);
        var expires = Now.AddMinutes(5);
        var signature = fixture.Signer.Sign(fixture.Attachment.Id, expires);

        var handler = fixture.CreateHandler();
        var result = await handler.Handle(
            new DownloadAttachmentContentQuery(
                fixture.Appointment.Id,
                fixture.Attachment.Id,
                expires,
                signature + "tampered"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Attachment.InvalidSignature");
    }

    [Fact]
    public async Task DownloadAttachmentContent_ShouldRejectExpiredLink()
    {
        var fixture = new DownloadFixture(Now);
        var expires = Now.AddMinutes(-1);
        var signature = fixture.Signer.Sign(fixture.Attachment.Id, expires);

        var handler = fixture.CreateHandler();
        var result = await handler.Handle(
            new DownloadAttachmentContentQuery(fixture.Appointment.Id, fixture.Attachment.Id, expires, signature),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Attachment.LinkExpired");
    }

    [Fact]
    public async Task CreateMedicalNote_ShouldForbidPatientWrite()
    {
        var clinicId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var provider = new Provider { ClinicId = clinicId, UserId = Guid.NewGuid() };
        var providerId = provider.Id;
        var appointment = Appointment.Hold(
            clinicId, providerId, Guid.NewGuid(), patientId,
            Now.AddHours(1), Now.AddHours(1).AddMinutes(30), 0, "USD", Now);

        var appointments = Mock.Of<IRepository<Appointment>>(r =>
            r.GetByIdAsync(appointment.Id, It.IsAny<CancellationToken>()) == Task.FromResult<Appointment?>(appointment));
        var providers = Mock.Of<IRepository<Provider>>(r =>
            r.GetByIdAsync(providerId, It.IsAny<CancellationToken>()) == Task.FromResult<Provider?>(provider));
        var notes = new Mock<IRepository<MedicalNote>>();

        var handler = new CreateMedicalNoteCommandHandler(
            appointments,
            providers,
            notes.Object,
            Mock.Of<IUnitOfWork>(),
            CurrentUser(patientId, "Patient").Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            new StubAesGcmEncryptionService(),
            Mock.Of<IAuditService>());

        var result = await handler.Handle(
            new CreateMedicalNoteCommand(appointment.Id, "Visit", "Content"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        notes.Verify(n => n.AddAsync(It.IsAny<MedicalNote>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadAttachment_ShouldRejectInvalidMagicBytesBeforeStoring()
    {
        var fixture = new DownloadFixture(Now);
        var content = "not-a-pdf"u8.ToArray();
        var storage = new Mock<IFileStorageService>();
        var handler = fixture.CreateUploadHandler(storage.Object);

        var result = await handler.Handle(
            new UploadAttachmentCommand(
                fixture.Appointment.Id, "report.pdf", "application/pdf", content.Length, content),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Attachment.InvalidFile");
        storage.Verify(s => s.StoreAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadAttachment_ShouldRejectInfectedFile()
    {
        var fixture = new DownloadFixture(Now);
        var content = "%PDF-1.7"u8.ToArray();
        var storage = new Mock<IFileStorageService>();
        var scanner = new Mock<IVirusScanner>();
        scanner.Setup(s => s.ScanAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VirusScanResult(false, null));

        var handler = fixture.CreateUploadHandler(storage.Object, scanner.Object);
        var result = await handler.Handle(
            new UploadAttachmentCommand(
                fixture.Appointment.Id, "report.pdf", "application/pdf", content.Length, content),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Attachment.Infected");
        storage.Verify(s => s.StoreAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<ICurrentUser> CurrentUser(Guid userId, params string[] roles)
    {
        var user = new Mock<ICurrentUser>();
        user.Setup(u => u.IsAuthenticated).Returns(true);
        user.Setup(u => u.UserId).Returns(userId);
        user.Setup(u => u.Roles).Returns(roles);
        user.Setup(u => u.Role).Returns(roles.Length > 0 ? roles[0] : null);
        return user;
    }

    private sealed class DownloadFixture
    {
        public DownloadFixture(DateTime now)
        {
            ClinicId = Guid.NewGuid();
            ProviderUserId = Guid.NewGuid();
            PatientId = Guid.NewGuid();

            Provider = new Provider { ClinicId = ClinicId, UserId = ProviderUserId };
            ProviderId = Provider.Id;
            Appointment = Appointment.Hold(
                ClinicId, ProviderId, Guid.NewGuid(), PatientId,
                now.AddHours(1), now.AddHours(1).AddMinutes(30), 0, "USD", now);
            Attachment = Attachment.Create(
                Appointment.Id, PatientId, ProviderId, ClinicId,
                new StubAesGcmEncryptionService().EncryptBytes(Encoding.UTF8.GetBytes("report.pdf")),
                "application/pdf", 8, "DIGEST", "storage-key", now);
            Signer = new StubUrlSigner();
        }

        public Guid ClinicId { get; }
        public Guid ProviderId { get; }
        public Guid ProviderUserId { get; }
        public Guid PatientId { get; }
        public Appointment Appointment { get; }
        public Provider Provider { get; }
        public Attachment Attachment { get; }
        public StubUrlSigner Signer { get; }

        public DownloadAttachmentContentQueryHandler CreateHandler()
        {
            var attachments = new Mock<IRepository<Attachment>>();
            attachments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Attachment>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([Attachment]);

            return new DownloadAttachmentContentQueryHandler(
                attachments.Object,
                AppointmentRepository(),
                ProviderRepository(),
                CurrentUser(ProviderUserId, "Doctor").Object,
                Mock.Of<IClock>(c => c.UtcNow == new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc)),
                new StubAesGcmEncryptionService(),
                Mock.Of<IFileStorageService>(),
                Signer,
                Mock.Of<IAuditService>());
        }

        public UploadAttachmentCommandHandler CreateUploadHandler(
            IFileStorageService storage,
            IVirusScanner? scanner = null)
        {
            var attachments = new Mock<IRepository<Attachment>>();
            attachments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Attachment>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            var scanMock = new Mock<IVirusScanner>();
            scanMock.Setup(s => s.ScanAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new VirusScanResult(true, null));

            return new UploadAttachmentCommandHandler(
                AppointmentRepository(),
                ProviderRepository(),
                attachments.Object,
                Mock.Of<IUnitOfWork>(),
                CurrentUser(ProviderUserId, "Doctor").Object,
                Mock.Of<IClock>(c => c.UtcNow == new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc)),
                new StubAesGcmEncryptionService(),
                storage,
                scanner ?? scanMock.Object,
                Options.Create(new FileStorageOptions()),
                Mock.Of<IAuditService>());
        }

        private IRepository<Appointment> AppointmentRepository()
            => Mock.Of<IRepository<Appointment>>(r =>
                r.GetByIdAsync(Appointment.Id, It.IsAny<CancellationToken>()) == Task.FromResult<Appointment?>(Appointment));

        private IRepository<Provider> ProviderRepository()
            => Mock.Of<IRepository<Provider>>(r =>
                r.GetByIdAsync(ProviderId, It.IsAny<CancellationToken>()) == Task.FromResult<Provider?>(Provider));
    }

    private sealed class StubAesGcmEncryptionService : IEncryptionService
    {
        private static readonly byte[] Key = Encoding.UTF8.GetBytes("0123456789abcdef0123456789abcdef");

        public byte[] EncryptBytes(byte[] plaintext)
        {
            var nonce = new byte[12];
            RandomNumberGenerator.Fill(nonce);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[16];
            using (var aes = new AesGcm(Key, 16))
            {
                aes.Encrypt(nonce, plaintext, ciphertext, tag);
            }

            var result = new byte[28 + ciphertext.Length];
            Buffer.BlockCopy(nonce, 0, result, 0, 12);
            Buffer.BlockCopy(ciphertext, 0, result, 12, ciphertext.Length);
            Buffer.BlockCopy(tag, 0, result, 12 + ciphertext.Length, 16);
            return result;
        }

        public byte[] DecryptBytes(byte[] ciphertext)
        {
            var nonce = new byte[12];
            var encrypted = new byte[ciphertext.Length - 28];
            var tag = new byte[16];
            Buffer.BlockCopy(ciphertext, 0, nonce, 0, 12);
            Buffer.BlockCopy(ciphertext, 12, encrypted, 0, encrypted.Length);
            Buffer.BlockCopy(ciphertext, 12 + encrypted.Length, tag, 0, 16);

            var plaintext = new byte[encrypted.Length];
            using var aes = new AesGcm(Key, 16);
            aes.Decrypt(nonce, encrypted, tag, plaintext);
            return plaintext;
        }

        public string Encrypt(string plaintext) => Convert.ToBase64String(EncryptBytes(Encoding.UTF8.GetBytes(plaintext)));

        public string Decrypt(byte[] ciphertext) => Encoding.UTF8.GetString(DecryptBytes(ciphertext));
    }

    private sealed class StubUrlSigner : IAttachmentUrlSigner
    {
        private static readonly byte[] Key = Encoding.UTF8.GetBytes("clinicbook-url-signing-test-key");

        public string Sign(Guid attachmentId, DateTime expiresUtc)
        {
            var payload = string.Concat(attachmentId.ToString(), ":", expiresUtc.ToString("O"));
            var hash = HMACSHA256.HashData(Key, Encoding.UTF8.GetBytes(payload));
            return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public bool TryValidate(Guid attachmentId, DateTime expiresUtc, string signature)
        {
            var expected = Sign(attachmentId, expiresUtc);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(signature ?? string.Empty));
        }
    }
}
