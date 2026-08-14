using LoudApi.Api.Data;
using LoudApi.Api.Dtos;
using LoudApi.Api.Models;
using LoudApi.Api.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoudApi.Api.Services;

public sealed class UserService
{
    private readonly AppDbContext _context;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public UserService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResponse<UserResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search,
        string? sortBy,
        string? sortDirection)
    {
        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            query = query.Where(user =>
                user.Name.Contains(searchTerm) || user.Email.Contains(searchTerm));
        }

        var isDescending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = sortBy?.ToLowerInvariant() switch
        {
            "name" => isDescending ? query.OrderByDescending(user => user.Name) : query.OrderBy(user => user.Name),
            "email" => isDescending ? query.OrderByDescending(user => user.Email) : query.OrderBy(user => user.Email),
            "age" => isDescending ? query.OrderByDescending(user => user.Age) : query.OrderBy(user => user.Age),
            "createdat" => isDescending ? query.OrderByDescending(user => user.CreatedAt) : query.OrderBy(user => user.CreatedAt),
            _ => isDescending ? query.OrderByDescending(user => user.Id) : query.OrderBy(user => user.Id),
        };

        var totalItems = await query.CountAsync();
        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => ToResponse(user))
            .ToListAsync();

        return new PagedResponse<UserResponse>
        {
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
            Items = users,
        };
    }

    public async Task<UserResponse?> GetByIdAsync(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == id);
        return user is null ? null : ToResponse(user);
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request)
    {
        var user = new User
        {
            Name = NormalizeName(request.Name),
            Email = NormalizeEmail(request.Email),
            Age = request.Age,
            CreatedAt = DateTime.UtcNow,
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return ToResponse(user);
    }

    public async Task<bool> UpdateAsync(int id, UpdateUserRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == id);
        if (user is null)
        {
            return false;
        }

        user.Name = NormalizeName(request.Name!);
        user.Email = NormalizeEmail(request.Email!);
        user.Age = request.Age;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == id);
        if (user is null)
        {
            return false;
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return true;
    }

    public Task<bool> EmailExistsAsync(string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        return _context.Users.AnyAsync(user => user.Email == normalizedEmail);
    }

    public Task<bool> EmailExistsForAnotherUserAsync(string email, int userId)
    {
        var normalizedEmail = NormalizeEmail(email);
        return _context.Users.AnyAsync(user => user.Email == normalizedEmail && user.Id != userId);
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Age = user.Age,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
        };
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static string NormalizeName(string name)
    {
        return name.Trim();
    }
}
