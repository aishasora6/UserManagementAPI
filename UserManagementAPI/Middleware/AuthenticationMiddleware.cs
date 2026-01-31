using System.Net;

namespace UserManagementAPI.Middleware;

public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthenticationMiddleware> _logger;

    public AuthenticationMiddleware(RequestDelegate next, ILogger<AuthenticationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip authentication for health check endpoint
        if (context.Request.Path == "/health")
        {
            await _next(context);
            return;
        }

        // Extract token from Authorization header
        var token = ExtractToken(context.Request.Headers);

        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("Unauthorized request: No token provided for {Method} {Path}", 
                context.Request.Method, context.Request.Path);
            
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
            context.Response.ContentType = "application/json";
            
            var response = new
            {
                error = "Unauthorized: Missing or invalid token.",
                timestamp = DateTime.UtcNow
            };
            
            await context.Response.WriteAsJsonAsync(response);
            return;
        }

        if (!IsValidToken(token))
        {
            _logger.LogWarning("Unauthorized request: Invalid token for {Method} {Path}", 
                context.Request.Method, context.Request.Path);
            
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
            context.Response.ContentType = "application/json";
            
            var response = new
            {
                error = "Unauthorized: Invalid token.",
                timestamp = DateTime.UtcNow
            };
            
            await context.Response.WriteAsJsonAsync(response);
            return;
        }

        _logger.LogInformation("Authentication successful for {Method} {Path} with token {Token}", 
            context.Request.Method, context.Request.Path, token[..Math.Min(10, token.Length)] + "...");

        await _next(context);
    }

    private static string? ExtractToken(IHeaderDictionary headers)
    {
        if (!headers.TryGetValue("Authorization", out var authHeader))
            return null;

        var authValue = authHeader.ToString();
        if (!authValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return null;

        return authValue["Bearer ".Length..];
    }

    private static bool IsValidToken(string token)
    {
        // For demo purposes: accept any non-empty token that matches a simple pattern
        // In production, validate against a secret key, JWT signature, or identity provider
        return !string.IsNullOrWhiteSpace(token) && token.Length >= 10;
    }
}
