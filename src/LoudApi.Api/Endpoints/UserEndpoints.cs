using LoudApi.Api.Dtos;
using LoudApi.Api.Responses;
using LoudApi.Api.Services;

namespace LoudApi.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        app.MapGet("/api/users", async (
            int? page,
            int? pageSize,
            string? search,
            string? sortBy,
            string? sortDirection,
            UserService userService) =>
        {
            var currentPage = page ?? 1;
            var currentPageSize = pageSize ?? 10;

            if (currentPage <= 0)
            {
                return Results.BadRequest(new ErrorResponse { Message = "Page must be greater than zero." });
            }

            if (currentPageSize <= 0)
            {
                return Results.BadRequest(new ErrorResponse { Message = "Page size must be greater than zero." });
            }

            if (currentPageSize > 50)
            {
                return Results.BadRequest(new ErrorResponse { Message = "Page size cannot be greater than 50." });
            }

            var users = await userService.GetAllAsync(
                currentPage,
                currentPageSize,
                search,
                sortBy,
                sortDirection);

            return Results.Ok(users);
        })
        .RequireAuthorization("AdminOnly");

        app.MapGet("/api/users/{id:int}", async (int id, UserService userService) =>
        {
            var user = await userService.GetByIdAsync(id);
            return user is null
                ? Results.NotFound(new ErrorResponse { Message = "User not found." })
                : Results.Ok(user);
        })
        .RequireAuthorization("AdminOnly");

        app.MapPost("/api/users", async (CreateUserRequest request, UserService userService) =>
        {
            var validationError = ValidateCreateUser(request);
            if (validationError is not null)
            {
                return Results.BadRequest(new ErrorResponse { Message = validationError });
            }

            if (await userService.EmailExistsAsync(request.Email))
            {
                return Results.Conflict(new ErrorResponse { Message = "Email already exists." });
            }

            var user = await userService.CreateAsync(request);
            return Results.Created($"/api/users/{user.Id}", user);
        })
        .RequireAuthorization("AdminOnly");

        app.MapPut("/api/users/{id:int}", async (int id, UpdateUserRequest request, UserService userService) =>
        {
            var validationError = ValidateUser(request.Name, request.Email, request.Age);
            if (validationError is not null)
            {
                return Results.BadRequest(new ErrorResponse { Message = validationError });
            }

            if (await userService.EmailExistsForAnotherUserAsync(request.Email!, id))
            {
                return Results.BadRequest(new ErrorResponse { Message = "Email already exists." });
            }

            var updated = await userService.UpdateAsync(id, request);
            if (!updated)
            {
                return Results.NotFound(new ErrorResponse { Message = "User not found." });
            }

            var user = await userService.GetByIdAsync(id);
            return Results.Ok(user);
        })
        .RequireAuthorization("AdminOnly");

        app.MapDelete("/api/users/{id:int}", async (int id, UserService userService) =>
        {
            var deleted = await userService.DeleteAsync(id);
            return deleted
                ? Results.NoContent()
                : Results.NotFound(new ErrorResponse { Message = "User not found." });
        })
        .RequireAuthorization("AdminOnly");
    }

    private static string? ValidateUser(string? name, string? email, int age)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Name is required.";
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return "Email is required.";
        }

        return age <= 0 ? "Age must be greater than zero." : null;
    }

    private static string? ValidateCreateUser(CreateUserRequest request)
    {
        var validationError = ValidateUser(request.Name, request.Email, request.Age);
        if (validationError is not null)
        {
            return validationError;
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return "Password is required.";
        }

        return request.Password.Length < 6 ? "Password must have at least 6 characters." : null;
    }
}
