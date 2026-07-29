using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LoudApi.Api.Tests;

public sealed class ApplicationSmokeTests : IClassFixture<ApplicationSmokeTests.ApplicationSmokeFactory>
{
    private readonly HttpClient _client;

    public ApplicationSmokeTests(ApplicationSmokeFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });
    }

    [Fact]
    public async Task Homepage_RemainsAvailable()
    {
        using var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/presentation")]
    [InlineData("/presentation/hero")]
    [InlineData("/priorities")]
    [InlineData("/priorities/1")]
    public async Task PlaceholderRoutes_AreNotExposed(string route)
    {
        using var response = await _client.GetAsync(route);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public sealed class ApplicationSmokeFactory : WebApplicationFactory<Program>
    {
        public ApplicationSmokeFactory()
        {
            Environment.SetEnvironmentVariable(
                "Jwt__Key",
                "unit-test-jwt-signing-key-minimum-length-32");
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
        }
    }
}
