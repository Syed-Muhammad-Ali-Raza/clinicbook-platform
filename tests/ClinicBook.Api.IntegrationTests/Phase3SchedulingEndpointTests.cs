using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicBook.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicBook.Api.IntegrationTests;

public sealed class Phase3SchedulingEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public Phase3SchedulingEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task ProviderScheduling_Flow_ShouldWork()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });
        var email = $"admin_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";

        var csrf = await GetCsrf(client);
        var reg = await Post(client, "/api/v1/auth/register", new { email, password, firstName = "Admin", lastName = "User" }, csrf);
        reg.StatusCode.Should().Be(HttpStatusCode.Created);

        await PromoteToRoleAsync(email, "Admin");

        csrf = await GetCsrf(client);
        var login = await Post(client, "/api/v1/auth/login", new { email, password }, csrf);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        csrf = await GetCsrf(client);
        var clinicResp = await Post(client, "/api/v1/clinics", new { name = "Clinic A", timeZone = "UTC", isActive = true }, csrf);
        clinicResp.StatusCode.Should().Be(HttpStatusCode.Created);
        using var clinicDoc = JsonDocument.Parse(await clinicResp.Content.ReadAsStringAsync());
        var clinicId = clinicDoc.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(client);
        var specResp = await Post(client, "/api/v1/specialties", new { name = $"Cardio-{Guid.NewGuid():N}"[..20], description = "Heart" }, csrf);
        specResp.StatusCode.Should().Be(HttpStatusCode.Created);
        using var specDoc = JsonDocument.Parse(await specResp.Content.ReadAsStringAsync());
        var specialtyId = specDoc.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(client);
        var providerResp = await Post(client, "/api/v1/providers", new { clinicId, displayName = "Dr. Test", bio = "Bio", isActive = true, acceptsNewPatients = true, specialtyIds = new[] { specialtyId } }, csrf);
        providerResp.StatusCode.Should().Be(HttpStatusCode.Created);
        using var providerDoc = JsonDocument.Parse(await providerResp.Content.ReadAsStringAsync());
        var providerId = providerDoc.RootElement.GetProperty("id").GetGuid();

        var listResp = await client.GetAsync("/api/v1/providers?search=Dr.");
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);

        csrf = await GetCsrf(client);
        var scheduleResp = await Put(client, "/api/v1/providers/" + providerId + "/schedule", new
        {
            days = new[]
            {
                new { dayOfWeek = 1, startTime = "09:00:00", endTime = "17:00:00", isActive = true, breaks = new[] { new { startTime = "12:00:00", endTime = "13:00:00", label = "Lunch" } } }
            }
        }, csrf);
        scheduleResp.StatusCode.Should().Be(HttpStatusCode.OK);

        csrf = await GetCsrf(client);
        var timeOffResp = await Post(client, $"/api/v1/providers/{providerId}/time-off", new { startUtc = DateTime.UtcNow.AddDays(2), endUtc = DateTime.UtcNow.AddDays(3), reason = "Vacation" }, csrf);
        timeOffResp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateClinic_WithoutAdminRole_ShouldFail()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });
        var email = $"user_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";
        var csrf = await GetCsrf(client);
        await Post(client, "/api/v1/auth/register", new { email, password, firstName = "U", lastName = "S" }, csrf);
        csrf = await GetCsrf(client);
        await Post(client, "/api/v1/auth/login", new { email, password }, csrf);

        csrf = await GetCsrf(client);
        var resp = await Post(client, "/api/v1/clinics", new { name = "Nope", timeZone = "UTC", isActive = true }, csrf);
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task PromoteToRoleAsync(string email, string role)
    {
        using var scope = _factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new ApplicationRole { Name = role });
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        await userManager.AddToRoleAsync(user!, role);
    }

    private static async Task<string> GetCsrf(HttpClient client)
    {
        var resp = await client.GetAsync("/api/v1/auth/csrf");
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("csrfToken").GetString()!;
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string url, object body, string csrf)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        msg.Headers.Add("X-CSRF-TOKEN", csrf);
        msg.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(msg);
    }

    private static async Task<HttpResponseMessage> Put(HttpClient client, string url, object body, string csrf)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body) };
        msg.Headers.Add("X-CSRF-TOKEN", csrf);
        msg.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(msg);
    }
}
