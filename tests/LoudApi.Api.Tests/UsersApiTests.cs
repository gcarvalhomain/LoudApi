using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LoudApi.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace LoudApi.Api.Tests;

public sealed class UsersApiTests : IClassFixture<UsersApiTests.UsersApiFactory>
{
    private readonly HttpClient _client;

    public UsersApiTests(UsersApiFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });
    }

    [Fact]
    public async Task Register_CreatesUserWithoutReturningPasswordHash()
    {
        var request = new
        {
            Name = "Ada Lovelace",
            Email = "ada@example.com",
            Age = 28,
            Password = "secret123",
        };

        using var response = await _client.PostAsJsonAsync("/api/auth/register", request);

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Expected 201 Created, got {(int)response.StatusCode} {response.StatusCode}. Body: {body}");

        var json = JsonNode.Parse(body)!.AsObject();

        Assert.Equal("Ada Lovelace", json["name"]!.GetValue<string>());
        Assert.Equal("ada@example.com", json["email"]!.GetValue<string>());
        Assert.Equal(28, json["age"]!.GetValue<int>());
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CorsPreflight_AllowsFrontendRequests()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("POST", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Login_ReturnsTokenThatCanReadCurrentUser()
    {
        var registerRequest = new
        {
            Name = "Grace Hopper",
            Email = "grace@example.com",
            Age = 35,
            Password = "secret123",
        };

        using var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        using var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            Email = "grace@example.com",
            Password = "secret123",
        });

        var loginBody = await loginResponse.Content.ReadAsStringAsync();
        Assert.True(
            loginResponse.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK, got {(int)loginResponse.StatusCode} {loginResponse.StatusCode}. Body: {loginBody}");

        var loginJson = JsonNode.Parse(loginBody)!.AsObject();
        var token = loginJson["token"]!.GetValue<string>();

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var meResponse = await _client.SendAsync(meRequest);
        var meBody = await meResponse.Content.ReadAsStringAsync();
        Assert.True(
            meResponse.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK, got {(int)meResponse.StatusCode} {meResponse.StatusCode}. Body: {meBody}");

        var meJson = JsonNode.Parse(meBody)!.AsObject();
        Assert.Equal("Grace Hopper", meJson["name"]!.GetValue<string>());
        Assert.Equal("grace@example.com", meJson["email"]!.GetValue<string>());
    }

    public sealed class UsersApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"users-api-tests-{Guid.NewGuid()}";

        public UsersApiFactory()
        {
            Environment.SetEnvironmentVariable(
                "Jwt__Key",
                "unit-test-jwt-signing-key-minimum-length-32");
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<DbContextOptions>();

                var dbContextConfigurationDescriptors = services
                    .Where(descriptor => descriptor.ServiceType.FullName?.Contains("DbContextOptionsConfiguration") == true)
                    .ToList();

                foreach (var descriptor in dbContextConfigurationDescriptors)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }
    }
}
