using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicBook.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicBook.Api.IntegrationTests;

public sealed class Phase9AdminEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly string[] ClinicManagerRoles = ["ClinicManager"];

    private readonly CustomWebApplicationFactory _factory;

    public Phase9AdminEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task AdminDashboard_ReportsAuditAndUserManagement_ShouldWork()
    {
        var (client, _) = await CreateAdminClientAsync();
        var from = DateTime.UtcNow.AddDays(-7).ToString("O");
        var to = DateTime.UtcNow.ToString("O");

        var overview = await client.GetAsync($"/api/v1/admin/reports/overview?fromUtc={Uri.EscapeDataString(from)}&toUtc={Uri.EscapeDataString(to)}");
        overview.StatusCode.Should().Be(HttpStatusCode.OK);

        var revenue = await client.GetAsync($"/api/v1/admin/reports/revenue?fromUtc={Uri.EscapeDataString(from)}&toUtc={Uri.EscapeDataString(to)}");
        revenue.StatusCode.Should().Be(HttpStatusCode.OK);

        var noShows = await client.GetAsync($"/api/v1/admin/reports/no-shows?fromUtc={Uri.EscapeDataString(from)}&toUtc={Uri.EscapeDataString(to)}");
        noShows.StatusCode.Should().Be(HttpStatusCode.OK);

        var utilization = await client.GetAsync($"/api/v1/admin/reports/utilization?fromUtc={Uri.EscapeDataString(from)}&toUtc={Uri.EscapeDataString(to)}");
        utilization.StatusCode.Should().Be(HttpStatusCode.OK);

        var auditLogs = await client.GetAsync("/api/v1/admin/audit-logs?page=1&pageSize=10");
        auditLogs.StatusCode.Should().Be(HttpStatusCode.OK);
        using var auditDoc = JsonDocument.Parse(await auditLogs.Content.ReadAsStringAsync());
        auditDoc.RootElement.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);

        var users = await client.GetAsync("/api/v1/admin/users?page=1&pageSize=10");
        users.StatusCode.Should().Be(HttpStatusCode.OK);

        var patientEmail = $"phase9user_{Guid.NewGuid():N}@example.com";
        await RegisterAsync(patientEmail);
        var patient = await client.GetAsync($"/api/v1/admin/users?search={Uri.EscapeDataString(patientEmail)}");
        patient.StatusCode.Should().Be(HttpStatusCode.OK);
        using var patientDoc = JsonDocument.Parse(await patient.Content.ReadAsStringAsync());
        var patientId = patientDoc.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();

        var csrf = await GetCsrf(client);
        var updateUser = await Put(client, $"/api/v1/admin/users/{patientId}", new
        {
            roles = ClinicManagerRoles,
            clinicId = (Guid?)null,
            isActive = true
        }, csrf);
        updateUser.StatusCode.Should().Be(HttpStatusCode.OK);
        using var updatedDoc = JsonDocument.Parse(await updateUser.Content.ReadAsStringAsync());
        updatedDoc.RootElement.GetProperty("roles")[0].GetString().Should().Be("ClinicManager");
    }

    [Fact]
    public async Task AdminClinicManagement_ShouldUpdateAndDeleteClinic()
    {
        var (client, _) = await CreateAdminClientAsync();
        var csrf = await GetCsrf(client);
        var create = await Post(client, "/api/v1/clinics", new { name = "Phase9 Clinic", timeZone = "UTC", isActive = true }, csrf);
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        using var createDoc = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var clinicId = createDoc.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(client);
        var update = await Put(client, $"/api/v1/admin/clinics/{clinicId}", new
        {
            name = "Phase9 Updated",
            address = "1 Main St",
            phone = (string?)null,
            email = (string?)null,
            timeZone = "Europe/London",
            isActive = false
        }, csrf);
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        using var updateDoc = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        updateDoc.RootElement.GetProperty("name").GetString().Should().Be("Phase9 Updated");

        csrf = await GetCsrf(client);
        var delete = await Delete(client, $"/api/v1/admin/clinics/{clinicId}", csrf);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var get = await client.GetAsync($"/api/v1/clinics/{clinicId}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminEndpoints_ShouldRejectNonAdminAndUnauthenticatedUsers()
    {
        using var anonymous = _factory.CreateClient(new() { HandleCookies = true });
        var anonymousResponse = await anonymous.GetAsync("/api/v1/admin/reports/overview");
        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var patient = _factory.CreateClient(new() { HandleCookies = true });
        var email = $"nonadmin_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";
        var csrf = await GetCsrf(patient);
        var register = await Post(patient, "/api/v1/auth/register", new { email, password, firstName = "Non", lastName = "Admin" }, csrf);
        register.StatusCode.Should().Be(HttpStatusCode.Created);
        csrf = await GetCsrf(patient);
        var login = await Post(patient, "/api/v1/auth/login", new { email, password }, csrf);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var forbidden = await patient.GetAsync("/api/v1/admin/audit-logs");
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminMutations_ShouldRequireCsrfToken()
    {
        var (client, _) = await CreateAdminClientAsync();
        var csrf = await GetCsrf(client);
        var create = await Post(client, "/api/v1/clinics", new { name = "CSRF Clinic", timeZone = "UTC", isActive = true }, csrf);
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        using var doc = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var clinicId = doc.RootElement.GetProperty("id").GetGuid();

        using var message = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/clinics/{clinicId}");
        message.Headers.Add("Origin", "https://localhost");
        var response = await client.SendAsync(message);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<(HttpClient Client, string Email)> CreateAdminClientAsync()
    {
        var client = _factory.CreateClient(new() { HandleCookies = true });
        var email = $"phase9admin_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";

        var csrf = await GetCsrf(client);
        var register = await Post(client, "/api/v1/auth/register", new { email, password, firstName = "Admin", lastName = "Phase9" }, csrf);
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        await PromoteToRoleAsync(email, "Admin");

        csrf = await GetCsrf(client);
        var login = await Post(client, "/api/v1/auth/login", new { email, password }, csrf);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        return (client, email);
    }

    private async Task RegisterAsync(string email)
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });
        var csrf = await GetCsrf(client);
        var response = await Post(client, "/api/v1/auth/register", new
        {
            email,
            password = "Str0ng!Passw0rd#123",
            firstName = "Phase9",
            lastName = "User"
        }, csrf);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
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
        var response = await client.GetAsync("/api/v1/auth/csrf");
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("csrfToken").GetString()!;
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string url, object body, string csrf)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        message.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(message);
    }

    private static async Task<HttpResponseMessage> Put(HttpClient client, string url, object body, string csrf)
    {
        using var message = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body) };
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        message.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(message);
    }

    private static async Task<HttpResponseMessage> Delete(HttpClient client, string url, string csrf)
    {
        using var message = new HttpRequestMessage(HttpMethod.Delete, url);
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        message.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(message);
    }
}
