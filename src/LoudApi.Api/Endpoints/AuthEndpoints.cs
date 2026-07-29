using System.Security.Claims;
using LoudApi.Api.Dtos;
using LoudApi.Api.Responses;
using LoudApi.Api.Services;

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

            var user = await authService.RegisterAsync(request);
            return user is null
                ? Results.Conflict(new ErrorResponse { Message = "Email already exists." })
                : Results.Created($"/api/users/{user.Id}", user);
        });

        app.MapPost("/api/auth/login", async (LoginRequest request, AuthService authService) =>
        {
            var validationError = ValidateLogin(request);
            if (validationError is not null)
            {
                return Results.BadRequest(new ErrorResponse { Message = validationError });
            }

            var loginResponse = await authService.LoginAsync(request);
            return loginResponse is null
                ? Results.BadRequest(new ErrorResponse { Message = "Invalid email or password." })
                : Results.Ok(loginResponse);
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
}
