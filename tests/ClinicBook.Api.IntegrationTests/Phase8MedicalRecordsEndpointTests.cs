using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Xunit;

namespace ClinicBook.Api.IntegrationTests;

public sealed class Phase8MedicalRecordsEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public Phase8MedicalRecordsEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task GetMedicalNotes_ShouldReturnUnauthorized_WhenAnonymous()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });

        var response = await client.GetAsync($"/api/v1/appointments/{Guid.NewGuid()}/medical-notes");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadAttachment_ShouldRejectMultipartRequestWithoutCsrfToken()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent("%PDF-1.7"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "report.pdf");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/appointments/{Guid.NewGuid()}/attachments")
        {
            Content = form
        };
        request.Headers.Add("Origin", "https://localhost");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
