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

public sealed class Phase5BookingEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public Phase5BookingEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task BookingFlow_ShouldHoldConfirmListAndCancel_AndBlockOtherPatients()
    {
        using var admin = _factory.CreateClient(new() { HandleCookies = true });
        var adminEmail = $"booking-admin_{Guid.NewGuid():N}@example.com";
        const string password = "Str0ng!Passw0rd#123";

        var csrf = await GetCsrf(admin);
        (await Post(admin, "/api/v1/auth/register", new
        {
            email = adminEmail,
            password,
            firstName = "Booking",
            lastName = "Admin"
        }, csrf)).StatusCode.Should().Be(HttpStatusCode.Created);

        await PromoteToRoleAsync(adminEmail, "Admin");

        csrf = await GetCsrf(admin);
        (await Post(admin, "/api/v1/auth/login", new { email = adminEmail, password }, csrf)).StatusCode.Should().Be(HttpStatusCode.OK);

        csrf = await GetCsrf(admin);
        var clinicResponse = await Post(admin, "/api/v1/clinics", new { name = "Booking Clinic", timeZone = "UTC", isActive = true }, csrf);
        clinicResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var clinicDoc = JsonDocument.Parse(await clinicResponse.Content.ReadAsStringAsync());
        var clinicId = clinicDoc.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(admin);
        var providerResponse = await Post(admin, "/api/v1/providers", new
        {
            clinicId,
            displayName = "Dr. Booking",
            isActive = true,
            acceptsNewPatients = true
        }, csrf);
        providerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var providerDoc = JsonDocument.Parse(await providerResponse.Content.ReadAsStringAsync());
        var providerId = providerDoc.RootElement.GetProperty("id").GetGuid();

        csrf = await GetCsrf(admin);
        var serviceResponse = await Post(admin, "/api/v1/services", new
        {
            clinicId,
            providerId,
            name = "Free Check",
            description = "No payment required",
            durationMinutes = 30,
            priceMinor = 0,
            currencyCode = "USD",
            isActive = true
        }, csrf);
        serviceResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var serviceDoc = JsonDocument.Parse(await serviceResponse.Content.ReadAsStringAsync());
        var serviceId = serviceDoc.RootElement.GetProperty("id").GetGuid();

        var targetDate = DateTime.UtcNow.Date.AddDays(2);
        csrf = await GetCsrf(admin);
        var scheduleResponse = await Put(admin, $"/api/v1/providers/{providerId}/schedule", new
        {
            days = new[]
            {
                new
                {
                    dayOfWeek = (int)targetDate.DayOfWeek,
                    startTime = "09:00:00",
                    endTime = "11:00:00",
                    isActive = true,
                    breaks = Array.Empty<object>()
                }
            }
        }, csrf);
        scheduleResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var patient = _factory.CreateClient(new() { HandleCookies = true });
        var patientEmail = $"patient_{Guid.NewGuid():N}@example.com";
        csrf = await GetCsrf(patient);
        (await Post(patient, "/api/v1/auth/register", new
        {
            email = patientEmail,
            password,
            firstName = "Pat",
            lastName = "IENT"
        }, csrf)).StatusCode.Should().Be(HttpStatusCode.Created);
        csrf = await GetCsrf(patient);
        (await Post(patient, "/api/v1/auth/login", new { email = patientEmail, password }, csrf)).StatusCode.Should().Be(HttpStatusCode.OK);

        var date = targetDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var slotsResponse = await patient.GetAsync($"/api/v1/providers/{providerId}/slots?date={date}&serviceId={serviceId}&timeZone=UTC");
        slotsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var slotsDoc = JsonDocument.Parse(await slotsResponse.Content.ReadAsStringAsync());
        var slots = slotsDoc.RootElement.GetProperty("slots");
        slots.GetArrayLength().Should().Be(4);
        var startUtc = slots[0].GetProperty("startUtc").GetDateTime();

        csrf = await GetCsrf(patient);
        var holdResponse = await Post(patient, "/api/v1/appointments/hold", new
        {
            providerId,
            serviceId,
            startUtc
        }, csrf, "hold-1");
        holdResponse.StatusCode.Should().Be(
            HttpStatusCode.Created,
            await holdResponse.Content.ReadAsStringAsync());
        using var holdDoc = JsonDocument.Parse(await holdResponse.Content.ReadAsStringAsync());
        var appointmentId = holdDoc.RootElement.GetProperty("id").GetGuid();
        holdDoc.RootElement.GetProperty("status").GetString().Should().Be("Held");

        var afterHold = await patient.GetAsync($"/api/v1/providers/{providerId}/slots?date={date}&serviceId={serviceId}&timeZone=UTC");
        using var afterHoldDoc = JsonDocument.Parse(await afterHold.Content.ReadAsStringAsync());
        afterHoldDoc.RootElement.GetProperty("slots").GetArrayLength().Should().Be(3);

        csrf = await GetCsrf(patient);
        var confirmResponse = await Post(patient, $"/api/v1/appointments/{appointmentId}/confirm", new { }, csrf);
        confirmResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var confirmDoc = JsonDocument.Parse(await confirmResponse.Content.ReadAsStringAsync());
        confirmDoc.RootElement.GetProperty("status").GetString().Should().Be("Confirmed");

        var listResponse = await patient.GetAsync("/api/v1/appointments?page=1&pageSize=20");
        using var listDoc = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        listDoc.RootElement.GetProperty("items").GetArrayLength().Should().Be(1);

        using var otherPatient = _factory.CreateClient(new() { HandleCookies = true });
        var otherEmail = $"other_{Guid.NewGuid():N}@example.com";
        csrf = await GetCsrf(otherPatient);
        (await Post(otherPatient, "/api/v1/auth/register", new
        {
            email = otherEmail,
            password,
            firstName = "Other",
            lastName = "Patient"
        }, csrf)).StatusCode.Should().Be(HttpStatusCode.Created);
        csrf = await GetCsrf(otherPatient);
        (await Post(otherPatient, "/api/v1/auth/login", new { email = otherEmail, password }, csrf)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await otherPatient.GetAsync($"/api/v1/appointments/{appointmentId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        csrf = await GetCsrf(patient);
        var cancelResponse = await Post(patient, $"/api/v1/appointments/{appointmentId}/cancel", new { reason = "Test cancellation" }, csrf);
        cancelResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var cancelDoc = JsonDocument.Parse(await cancelResponse.Content.ReadAsStringAsync());
        cancelDoc.RootElement.GetProperty("status").GetString().Should().Be("Cancelled");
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

    private static async Task<HttpResponseMessage> Post(
        HttpClient client,
        string url,
        object body,
        string csrf,
        string? idempotencyKey = null)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        message.Headers.Add("Origin", "https://localhost");
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            message.Headers.Add("Idempotency-Key", idempotencyKey);
        }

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
