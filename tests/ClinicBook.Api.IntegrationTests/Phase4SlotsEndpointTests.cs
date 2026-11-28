using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicBook.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicBook.Api.IntegrationTests;

public sealed class Phase4SlotsEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public Phase4SlotsEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task GetProviderSlots_ShouldReturnAvailability_AndRejectUnknownProvider()
    {
        using var client = _factory.CreateClient(new() { HandleCookies = true });
        var email = $"slots_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";

        var csrf = await GetCsrf(client);
        var registration = await Post(client, "/api/v1/auth/register", new { email, password, firstName = "Slot", lastName = "Tester" }, csrf);
        registration.StatusCode.Should().Be(HttpStatusCode.Created);

        await PromoteToRoleAsync(email, "Admin");

        csrf = await GetCsrf(client);
        var login = await Post(client, "/api/v1/auth/login", new { email, password }, csrf);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        csrf = await GetCsrf(client);
        var clinicResponse = await Post(client, "/api/v1/clinics", new { name = "Slots Clinic", timeZone = "UTC", isActive = true }, csrf);
        clinicResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var clinicDocument = JsonDocument.Parse(await clinicResponse.Content.ReadAsStringAsync());
        var clinicId = clinicDocument.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(client);
        var providerResponse = await Post(client, "/api/v1/providers", new { clinicId, displayName = "Dr. Slots", isActive = true, acceptsNewPatients = true }, csrf);
        providerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var providerDocument = JsonDocument.Parse(await providerResponse.Content.ReadAsStringAsync());
        var providerId = providerDocument.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(client);
        var serviceResponse = await Post(client, "/api/v1/services", new
        {
            clinicId,
            providerId,
            name = "Consultation",
            description = "30 minute consultation",
            durationMinutes = 30,
            priceMinor = 5000,
            currencyCode = "USD",
            isActive = true
        }, csrf);
        serviceResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var serviceDocument = JsonDocument.Parse(await serviceResponse.Content.ReadAsStringAsync());
        var serviceId = serviceDocument.RootElement.GetProperty("id").GetGuid();

        var targetDate = DateTime.UtcNow.Date.AddDays(2);
        csrf = await GetCsrf(client);
        var scheduleResponse = await Put(client, $"/api/v1/providers/{providerId}/schedule", new
        {
            days = new[]
            {
                new
                {
                    dayOfWeek = (int)targetDate.DayOfWeek,
                    startTime = "09:00:00",
                    endTime = "17:00:00",
                    isActive = true,
                    breaks = new[] { new { startTime = "12:00:00", endTime = "13:00:00", label = "Lunch" } }
                }
            }
        }, csrf);
        scheduleResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var date = targetDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var slotsResponse = await client.GetAsync($"/api/v1/providers/{providerId}/slots?date={date}&serviceId={serviceId}&timeZone=UTC");
        slotsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var slotsDocument = JsonDocument.Parse(await slotsResponse.Content.ReadAsStringAsync());
        var slots = slotsDocument.RootElement.GetProperty("slots");
        slots.GetArrayLength().Should().Be(14);
        slots[0].GetProperty("displayStart").GetString().Should().Contain("09:00:00");

        var missingResponse = await client.GetAsync($"/api/v1/providers/{Guid.NewGuid()}/slots?date={date}&serviceId={serviceId}");
        missingResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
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

    private static async Task<HttpResponseMessage> Put(HttpClient client, string url, object body, string csrf)
    {
        using var message = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body) };
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        message.Headers.Add("Origin", "https://localhost");
        return await client.SendAsync(message);
    }
}
