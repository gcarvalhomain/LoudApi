using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LoudApi.Api.Data;
using LoudApi.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace LoudApi.Api.Tests;

public sealed class UsersApiTests : IClassFixture<UsersApiTests.UsersApiFactory>
{
    private const string AuthCookieName = "velo.authToken";

    private readonly HttpClient _client;
    private readonly UsersApiFactory _factory;

    public UsersApiTests(UsersApiFactory factory)
    {
        _factory = factory;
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
    public async Task Register_NormalizesUserInputAndRejectsDuplicateEmail()
    {
        using var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            Name = "  Ada Lovelace  ",
            Email = "  ADA.NORMALIZED@EXAMPLE.COM  ",
            Age = 28,
            Password = "secret123",
        });

        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = JsonNode.Parse(body)!.AsObject();
        Assert.Equal("Ada Lovelace", json["name"]!.GetValue<string>());
        Assert.Equal("ada.normalized@example.com", json["email"]!.GetValue<string>());

        using var duplicateResponse = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            Name = "Ada Duplicate",
            Email = "ada.normalized@example.com",
            Age = 28,
            Password = "secret123",
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    [Fact]
    public async Task Register_DoesNotRedirectToHttpsInDevelopmentHttp()
    {
        using var httpClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://localhost"),
        });

        using var response = await httpClient.PostAsJsonAsync("/api/auth/register", new
        {
            Name = "Http Local",
            Email = $"http-local-{Guid.NewGuid():N}@example.com",
            Age = 25,
            Password = "secret123",
        });

        Assert.NotEqual(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_WhenDatabaseIsUnavailable_ReturnsServiceUnavailable()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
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
                        options.UseSqlServer(
                            "Server=localhost,1;Database=UnavailableDb;User Id=bad;Password=bad;TrustServerCertificate=True;Encrypt=False;Connect Timeout=1"));
                });
            });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://localhost"),
        });

        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            Name = "Database Down",
            Email = $"database-down-{Guid.NewGuid():N}@example.com",
            Age = 25,
            Password = "secret123",
        });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.ServiceUnavailable,
            $"Expected 503 ServiceUnavailable, got {(int)response.StatusCode} {response.StatusCode}. Body: {body}");
        Assert.Contains("Database is unavailable", body);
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
        Assert.Equal("http://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        Assert.Contains("POST", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Login_SetsHttpOnlyCookieThatCanReadCurrentUser()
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

        Assert.DoesNotContain("\"token\"", loginBody, StringComparison.OrdinalIgnoreCase);
        var authCookie = GetAuthCookie(loginResponse);
        Assert.Contains("httponly", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", authCookie, StringComparison.OrdinalIgnoreCase);

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Add("Cookie", GetCookieHeaderValue(authCookie));

        using var meResponse = await _client.SendAsync(meRequest);
        var meBody = await meResponse.Content.ReadAsStringAsync();
        Assert.True(
            meResponse.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK, got {(int)meResponse.StatusCode} {meResponse.StatusCode}. Body: {meBody}");

        var meJson = JsonNode.Parse(meBody)!.AsObject();
        Assert.Equal("Grace Hopper", meJson["name"]!.GetValue<string>());
        Assert.Equal("grace@example.com", meJson["email"]!.GetValue<string>());
    }

    [Fact]
    public async Task Login_OnDevelopmentHttp_DoesNotSetSecureCookie()
    {
        using var httpClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://localhost"),
        });
        var email = $"http-cookie-{Guid.NewGuid():N}@example.com";

        using var registerResponse = await httpClient.PostAsJsonAsync("/api/auth/register", new
        {
            Name = "Http Cookie",
            Email = email,
            Age = 25,
            Password = "secret123",
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        using var loginResponse = await httpClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "secret123",
        });

        var authCookie = GetAuthCookie(loginResponse);
        Assert.Contains("httponly", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure", authCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UsersEndpoints_RequireAdminAuthorization()
    {
        using var anonymousListResponse = await _client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousListResponse.StatusCode);

        await SeedUserAsync("regular@example.com", "secret123", "User");
        var regularCookie = await LoginAndGetAuthCookieAsync("regular@example.com", "secret123");

        using var regularRequest = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        regularRequest.Headers.Add("Cookie", GetCookieHeaderValue(regularCookie));

        using var regularResponse = await _client.SendAsync(regularRequest);
        Assert.Equal(HttpStatusCode.Forbidden, regularResponse.StatusCode);
    }

    [Fact]
    public async Task AdminCanCreateUserWithPasswordAndCreatedUserCanLogin()
    {
        await SeedUserAsync("admin@example.com", "secret123", "Admin");
        var adminCookie = await LoginAndGetAuthCookieAsync("admin@example.com", "secret123");

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/users");
        createRequest.Headers.Add("Cookie", GetCookieHeaderValue(adminCookie));
        createRequest.Content = JsonContent.Create(new
        {
            Name = "Created User",
            Email = "created@example.com",
            Age = 24,
            Password = "secret123",
        });

        using var createResponse = await _client.SendAsync(createRequest);
        var createBody = await createResponse.Content.ReadAsStringAsync();
        Assert.True(
            createResponse.StatusCode == HttpStatusCode.Created,
            $"Expected 201 Created, got {(int)createResponse.StatusCode} {createResponse.StatusCode}. Body: {createBody}");

        _ = await LoginAndGetAuthCookieAsync("created@example.com", "secret123");
    }

    [Fact]
    public void InvalidJwtExpirationConfiguration_FailsAtStartup()
    {
        var previousExpiration = Environment.GetEnvironmentVariable("Jwt__ExpirationInMinutes");

        try
        {
            Environment.SetEnvironmentVariable("Jwt__ExpirationInMinutes", "invalid");
            using var factory = new WebApplicationFactory<Program>();

            var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
            Assert.Contains("Jwt:ExpirationInMinutes", exception.ToString());
        }
        finally
        {
            Environment.SetEnvironmentVariable("Jwt__ExpirationInMinutes", previousExpiration);
        }
    }

    private async Task SeedUserAsync(string email, string password, string role)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new User
        {
            Name = role,
            Email = email.Trim().ToLowerInvariant(),
            Age = 30,
            Role = role,
            CreatedAt = DateTime.UtcNow,
        };

        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }

    private async Task<string> LoginAndGetAuthCookieAsync(string email, string password)
    {
        using var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = password,
        });

        var loginBody = await loginResponse.Content.ReadAsStringAsync();
        Assert.True(
            loginResponse.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK, got {(int)loginResponse.StatusCode} {loginResponse.StatusCode}. Body: {loginBody}");

        return GetAuthCookie(loginResponse);
    }

    private static string GetAuthCookie(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var setCookies), "Expected auth cookie.");
        return Assert.Single(
            setCookies,
            cookie => cookie.StartsWith($"{AuthCookieName}=", StringComparison.OrdinalIgnoreCase));
    }

    private static string GetCookieHeaderValue(string setCookie)
    {
        return setCookie.Split(';', 2)[0];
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
