using System.Security.Claims;
using LoudApi.Api.Dtos;
using LoudApi.Api.Responses;
using LoudApi.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LoudApi.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", async (RegisterUserRequest request, AuthService authService) =>
        {
            var validationError = ValidateRegister(request);
            if (validationError is not null)
            {
                return Results.BadRequest(new ErrorResponse { Message = validationError });
            }

            UserResponse? user;
            try
            {
                user = await authService.RegisterAsync(request);
            }
            catch (Exception exception) when (IsDatabaseException(exception))
            {
                return Results.Json(
                    new ErrorResponse { Message = "Database is unavailable. Try again later." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            return user is null
                ? Results.Conflict(new ErrorResponse { Message = "Email already exists." })
                : Results.Created($"/api/users/{user.Id}", user);
        });

        app.MapPost("/api/auth/login", async (
            LoginRequest request,
            AuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment) =>
        {
            var validationError = ValidateLogin(request);
            if (validationError is not null)
            {
                return Results.BadRequest(new ErrorResponse { Message = validationError });
            }

            LoginResponse? loginResponse;
            try
            {
                loginResponse = await authService.LoginAsync(request);
            }
            catch (Exception exception) when (IsDatabaseException(exception))
            {
                return Results.Json(
                    new ErrorResponse { Message = "Database is unavailable. Try again later." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            if (loginResponse is null)
            {
                return Results.BadRequest(new ErrorResponse { Message = "Invalid email or password." });
            }

            httpContext.Response.Cookies.Append(
                AuthService.TokenCookieName,
                loginResponse.Token,
                CreateAuthCookieOptions(loginResponse.ExpiresAt, httpContext.Request.IsHttps, environment));

            return Results.Ok(new { loginResponse.ExpiresAt });
        });

        app.MapPost("/api/auth/logout", (HttpContext httpContext, IHostEnvironment environment) =>
        {
            httpContext.Response.Cookies.Delete(
                AuthService.TokenCookieName,
                CreateAuthCookieOptions(DateTime.UtcNow.AddDays(-1), httpContext.Request.IsHttps, environment));

            return Results.NoContent();
        });

        app.MapGet("/api/auth/me", (ClaimsPrincipal user) =>
            Results.Ok(new
            {
                Id = user.FindFirstValue(ClaimTypes.NameIdentifier),
                Name = user.FindFirstValue(ClaimTypes.Name),
                Email = user.FindFirstValue(ClaimTypes.Email),
            }))
            .RequireAuthorization();
    }

    private static string? ValidateRegister(RegisterUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return "Name is required.";
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return "Email is required.";
        }

        if (request.Age <= 0)
        {
            return "Age must be greater than zero.";
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return "Password is required.";
        }

        return request.Password.Length < 6 ? "Password must have at least 6 characters." : null;
    }

    private static string? ValidateLogin(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return "Email is required.";
        }

        return string.IsNullOrWhiteSpace(request.Password) ? "Password is required." : null;
    }

    private static CookieOptions CreateAuthCookieOptions(
        DateTime expiresAt,
        bool isHttpsRequest,
        IHostEnvironment environment)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttpsRequest || !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Expires = new DateTimeOffset(expiresAt),
            Path = "/",
        };
    }

    private static bool IsDatabaseException(Exception exception)
    {
        return exception is SqlException
            || exception is DbUpdateException
            || exception.GetBaseException() is SqlException;
    }
}
