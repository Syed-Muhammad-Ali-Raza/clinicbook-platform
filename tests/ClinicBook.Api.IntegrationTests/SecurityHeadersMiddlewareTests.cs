using ClinicBook.Api.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace ClinicBook.Api.IntegrationTests;

public sealed class SecurityHeadersMiddlewareTests
{
    [Theory]
    [InlineData("text/html; charset=utf-8", "script-src 'self'")]
    [InlineData("application/json", "default-src 'none'")]
    public async Task SetsCspForResponseType(string contentType, string expectedFragment)
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns("Production");

        var context = new DefaultHttpContext
        {
            Response = { Body = new MemoryStream() }
        };

        var middleware = new SecurityHeadersMiddleware(_ =>
        {
            context.Response.ContentType = contentType;
            return Task.CompletedTask;
        }, environment.Object);

        await middleware.InvokeAsync(context);
        await context.Response.StartAsync();

        context.Response.Headers["Content-Security-Policy"].ToString().Should().Contain(expectedFragment);
        context.Response.Headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        context.Response.Headers["X-Frame-Options"].ToString().Should().Be("DENY");
    }
}
