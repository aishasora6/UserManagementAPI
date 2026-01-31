// Program.cs
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading;
using UserManagementAPI;
using UserManagementAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// JSON options: keep property names as-is
builder.Services.Configure<JsonOptions>(opts => opts.SerializerOptions.PropertyNamingPolicy = null);

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Register repository
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

var app = builder.Build();

// Configure middleware pipeline in the correct order:
// 1. Error handling middleware (first - catches all exceptions)
app.UseMiddleware<ErrorHandlingMiddleware>();

// 2. Authentication middleware (validates tokens)
app.UseMiddleware<AuthenticationMiddleware>();

// 3. Request/Response logging middleware (last - logs all requests)
app.UseMiddleware<RequestResponseLoggingMiddleware>();

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

// GET /users with pagination and optional search
app.MapGet("/users", (int? page, int? pageSize, string? q, IUserRepository repo, ILogger<Program> logger) =>
{
    // Validate pagination params
    int p = page.GetValueOrDefault(1);
    int ps = pageSize.GetValueOrDefault(20);
    ps = Math.Clamp(ps, 1, 100);

    var result = repo.GetPage(p, ps, q);
    var meta = new { page = p, pageSize = ps, total = result.TotalCount };
    logger.LogInformation("Returned page {Page} (size {PageSize}) for query '{Query}'", p, ps, q ?? "");
    return Results.Ok(new { meta, items = result.Items });
});

// GET /users/{id}
app.MapGet("/users/{id:int}", (int id, IUserRepository repo, ILogger<Program> logger) =>
{
    var user = repo.Get(id);
    if (user == null)
    {
        logger.LogWarning("User not found: {Id}", id);
        return Results.NotFound(new { error = "User not found", id });
    }
    return Results.Ok(user);
});

// POST /users
app.MapPost("/users", async (UserCreateDto dto, IUserRepository repo, ILogger<Program> logger) =>
{
    // Validate DTO
    var validationErrors = ValidateUserCreateDto(dto);
    if (validationErrors.Any())
    {
        logger.LogWarning("Validation failed for create: {Errors}", string.Join("; ", validationErrors));
        return Results.BadRequest(new { error = "Validation failed", details = validationErrors });
    }

    var user = new User
    {
        FirstName = dto.FirstName!.Trim(),
        LastName = dto.LastName!.Trim(),
        Email = dto.Email!.Trim().ToLowerInvariant(),
        Role = string.IsNullOrWhiteSpace(dto.Role) ? "Employee" : dto.Role!.Trim()
    };

    var created = repo.Add(user);
    logger.LogInformation("Created user {Id} {Email}", created.Id, created.Email);
    return Results.Created($"/users/{created.Id}", created);
});

// PUT /users/{id}
app.MapPut("/users/{id:int}", (int id, UserUpdateDto dto, IUserRepository repo, ILogger<Program> logger) =>
{
    var validationErrors = ValidateUserUpdateDto(dto);
    if (validationErrors.Any())
    {
        logger.LogWarning("Validation failed for update {Id}: {Errors}", id, string.Join("; ", validationErrors));
        return Results.BadRequest(new { error = "Validation failed", details = validationErrors });
    }

    var existing = repo.Get(id);
    if (existing == null)
    {
        logger.LogWarning("Attempt to update non-existent user {Id}", id);
        return Results.NotFound(new { error = "User not found", id });
    }

    existing.FirstName = dto.FirstName?.Trim() ?? existing.FirstName;
    existing.LastName = dto.LastName?.Trim() ?? existing.LastName;
    existing.Email = dto.Email != null ? dto.Email.Trim().ToLowerInvariant() : existing.Email;
    existing.Role = dto.Role?.Trim() ?? existing.Role;

    var ok = repo.Update(id, existing);
    if (!ok)
    {
        logger.LogError("Failed to update user {Id} after existence check", id);
        return Results.StatusCode(500);
    }

    logger.LogInformation("Updated user {Id}", id);
    return Results.NoContent();
});

// DELETE /users/{id}
app.MapDelete("/users/{id:int}", (int id, IUserRepository repo, ILogger<Program> logger) =>
{
    var ok = repo.Delete(id);
    if (!ok)
    {
        logger.LogWarning("Attempt to delete non-existent user {Id}", id);
        return Results.NotFound(new { error = "User not found", id });
    }
    logger.LogInformation("Deleted user {Id}", id);
    return Results.NoContent();
});

#region Validation helpers

static List<string> ValidateUserCreateDto(UserCreateDto dto)
{
    var errors = new List<string>();
    if (string.IsNullOrWhiteSpace(dto.FirstName)) errors.Add("FirstName is required.");
    if (string.IsNullOrWhiteSpace(dto.LastName)) errors.Add("LastName is required.");
    if (string.IsNullOrWhiteSpace(dto.Email)) errors.Add("Email is required.");
    else if (!IsValidEmail(dto.Email)) errors.Add("Email is not a valid email address.");
    return errors;
}

static List<string> ValidateUserUpdateDto(UserUpdateDto dto)
{
    var errors = new List<string>();
    if (dto.Email != null && !IsValidEmail(dto.Email)) errors.Add("Email is not a valid email address.");
    if (dto.FirstName != null && string.IsNullOrWhiteSpace(dto.FirstName)) errors.Add("FirstName cannot be empty.");
    if (dto.LastName != null && string.IsNullOrWhiteSpace(dto.LastName)) errors.Add("LastName cannot be empty.");
    return errors;
}

static bool IsValidEmail(string email)
{
    try
    {
        var _ = new MailAddress(email);
        return true;
    }
    catch
    {
        return false;
    }
}

#endregion

app.Run();


