using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace ClinicBook.Api.IntegrationTests;

public sealed class Phase7NotificationsEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public Phase7NotificationsEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task GetNotifications_ShouldReturn401_WhenUnauthenticated()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });

        var response = await client.GetAsync("/api/v1/notifications");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MarkRead_ShouldReturnForbidden_WhenCsrfMissing()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });
        var email = $"notif_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";

        var csrf = await GetCsrf(client);
        (await Post(client, "/api/v1/auth/register", new
        {
            email,
            password,
            firstName = "Notif",
            lastName = "User"
        }, csrf)).StatusCode.Should().Be(HttpStatusCode.Created);

        csrf = await GetCsrf(client);
        (await Post(client, "/api/v1/auth/login", new { email, password }, csrf)).StatusCode.Should().Be(HttpStatusCode.OK);

        using var message = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/notifications/{Guid.NewGuid()}/read");
        message.Headers.Add("Origin", "https://localhost");
        var response = await client.SendAsync(message);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<string> GetCsrf(HttpClient client)
    {
        var response = await client.GetAsync("/api/v1/auth/csrf");
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("csrfToken").GetString()!;
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string url, object body, string csrf)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        message.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(message);
    }
}
