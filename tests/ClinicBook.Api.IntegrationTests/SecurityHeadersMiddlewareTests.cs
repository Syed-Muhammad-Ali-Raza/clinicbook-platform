using ClinicBook.Api.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace ClinicBook.Api.IntegrationTests;

public sealed class SecurityHeadersMiddlewareTests
{
    [Theory]
    [InlineData("/", "script-src 'self'")]
    [InlineData("/api/v1/providers", "default-src 'none'")]
    public async Task SetsCspForRequestType(string path, string expectedFragment)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, new TestWebHostEnvironment());

        await middleware.InvokeAsync(context);

        context.Response.Headers["Content-Security-Policy"].ToString().Should().Contain(expectedFragment);
        context.Response.Headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        context.Response.Headers["X-Frame-Options"].ToString().Should().Be("DENY");
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "ClinicBook.Api.IntegrationTests";

        public string EnvironmentName { get; set; } = "Production";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        public string WebRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
