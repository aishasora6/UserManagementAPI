# Middleware Code Examples and Usage Guide

## Quick Reference

### 1. ErrorHandlingMiddleware
**Purpose**: Catch and standardize all exceptions

**How it works**:
```csharp
try
{
    await _next(context);  // Call next middleware
}
catch (Exception ex)
{
    // Log exception
    _logger.LogError(ex, "Unhandled exception...");
    
    // Return standardized JSON response
    context.Response.StatusCode = 500;
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsJsonAsync(new {
        error = "An unexpected error occurred.",
        timestamp = DateTime.UtcNow
    });
}
```

**When it's used**: Any time an unhandled exception occurs in the application

**Example scenarios**:
- Null reference exception in endpoint logic
- Database connection failure
- Invalid JSON in request body
- Any unexpected runtime error

---

### 2. AuthenticationMiddleware
**Purpose**: Validate API access tokens

**How it works**:
```csharp
// 1. Extract token from header
var token = ExtractToken(context.Request.Headers);
//    Looks for: Authorization: Bearer <token>

// 2. Validate token exists and meets requirements
if (string.IsNullOrWhiteSpace(token) || !IsValidToken(token))
{
    // Return 401 Unauthorized
    context.Response.StatusCode = 401;
    await context.Response.WriteAsJsonAsync(new {
        error = "Unauthorized: Invalid token.",
        timestamp = DateTime.UtcNow
    });
    return;
}

// 3. Token is valid, proceed to next middleware
await _next(context);
```

**When it's used**: On every protected endpoint request

**Example requests**:
```
✓ Valid:
GET /users HTTP/1.1
Authorization: Bearer validtoken1234567890

✗ Invalid (no token):
GET /users HTTP/1.1

✗ Invalid (wrong format):
GET /users HTTP/1.1
Authorization: invalidtoken123

✗ Invalid (too short):
GET /users HTTP/1.1
Authorization: Bearer short
```

---

### 3. RequestResponseLoggingMiddleware
**Purpose**: Audit all API activity

**How it works**:
```csharp
// 1. Log incoming request
_logger.LogInformation(
    "Incoming Request: {Method} {Path} from {RemoteIP}",
    context.Request.Method,      // GET, POST, etc.
    context.Request.Path,        // /users, /users/1, etc.
    context.Connection.RemoteIpAddress);

// 2. Buffer response body to capture it
var memoryStream = new MemoryStream();
context.Response.Body = memoryStream;

try
{
    // 3. Process request through remaining middleware
    await _next(context);
    
    // 4. Log response status code
    _logger.LogInformation(
        "Outgoing Response: {Method} {Path} - Status Code {StatusCode}",
        context.Request.Method,
        context.Request.Path,
        context.Response.StatusCode);
}
finally
{
    // 5. Restore original response stream for client
    await memoryStream.CopyToAsync(originalBodyStream);
    context.Response.Body = originalBodyStream;
}
```

**When it's used**: On every single request

**Example log output**:
```
Incoming Request: GET /users from 192.168.1.100
Outgoing Response: GET /users - Status Code 200

Incoming Request: GET /users/999 from 192.168.1.100
Outgoing Response: GET /users/999 - Status Code 404

Incoming Request: POST /users from 192.168.1.100
Outgoing Response: POST /users - Status Code 201
```

---

## Real-World Usage Examples

### Example 1: Successful User Retrieval
```
CLIENT REQUEST:
  GET http://localhost:5120/users
  Authorization: Bearer validtoken1234567890

MIDDLEWARE FLOW:
  1. ErrorHandlingMiddleware: OK (no errors yet)
  2. AuthenticationMiddleware: Token validated ✓
  3. RequestResponseLoggingMiddleware: Log request
     → "Incoming Request: GET /users from 127.0.0.1"
  4. Endpoint: Returns 200 OK with user list
  5. RequestResponseLoggingMiddleware: Log response
     → "Outgoing Response: GET /users - Status Code 200"

SERVER RESPONSE:
  Status: 200 OK
  Body: {
    "meta": {"page": 1, "pageSize": 20, "total": 0},
    "items": []
  }
```

### Example 2: Missing Authentication Token
```
CLIENT REQUEST:
  GET http://localhost:5120/users
  (No Authorization header)

MIDDLEWARE FLOW:
  1. ErrorHandlingMiddleware: OK (no errors)
  2. AuthenticationMiddleware: No token found ✗
     → Returns 401 Unauthorized
  3. RequestResponseLoggingMiddleware: Log request and response
     → "Incoming Request: GET /users from 127.0.0.1"
     → "Outgoing Response: GET /users - Status Code 401"

SERVER RESPONSE:
  Status: 401 Unauthorized
  Body: {
    "error": "Unauthorized: Missing or invalid token.",
    "timestamp": "2025-01-31T10:30:45.1234567Z"
  }
```

### Example 3: Invalid Token (Too Short)
```
CLIENT REQUEST:
  GET http://localhost:5120/users
  Authorization: Bearer short

MIDDLEWARE FLOW:
  1. ErrorHandlingMiddleware: OK
  2. AuthenticationMiddleware: Token "short" fails validation ✗
     (Must be at least 10 characters)
     → Returns 401 Unauthorized
  3. RequestResponseLoggingMiddleware: Logs the failed request
     → "Incoming Request: GET /users from 127.0.0.1"
     → "Outgoing Response: GET /users - Status Code 401"

SERVER RESPONSE:
  Status: 401 Unauthorized
  Body: {
    "error": "Unauthorized: Invalid token.",
    "timestamp": "2025-01-31T10:30:45.1234567Z"
  }
```

### Example 4: Exception in Endpoint
```
CLIENT REQUEST:
  GET http://localhost:5120/users

MIDDLEWARE FLOW:
  1. ErrorHandlingMiddleware: OK (just entering)
  2. AuthenticationMiddleware: Token validated ✓
  3. RequestResponseLoggingMiddleware: Log request
     → "Incoming Request: GET /users from 127.0.0.1"
  4. Endpoint: Throws NullReferenceException
  5. ErrorHandlingMiddleware: Catches exception ✓
     → Logs: "Unhandled exception occurred..."
     → Returns 500 error response
  6. RequestResponseLoggingMiddleware: Log response
     → "Outgoing Response: GET /users - Status Code 500"

SERVER RESPONSE:
  Status: 500 Internal Server Error
  Body: {
    "error": "An unexpected error occurred. Please contact support.",
    "timestamp": "2025-01-31T10:30:45.1234567Z"
  }
```

### Example 5: Health Check (No Authentication)
```
CLIENT REQUEST:
  GET http://localhost:5120/health

MIDDLEWARE FLOW:
  1. ErrorHandlingMiddleware: OK
  2. AuthenticationMiddleware: Checks if path is /health
     → Yes, skip authentication and proceed
  3. RequestResponseLoggingMiddleware: Log request
     → "Incoming Request: GET /health from 127.0.0.1"
  4. Endpoint: Returns healthy status
  5. RequestResponseLoggingMiddleware: Log response
     → "Outgoing Response: GET /health - Status Code 200"

SERVER RESPONSE:
  Status: 200 OK
  Body: {
    "status": "Healthy"
  }
```

---

## PowerShell Usage Examples

### Test with Valid Token
```powershell
$token = "validtoken1234567890"
$headers = @{
    "Authorization" = "Bearer $token"
    "Content-Type" = "application/json"
}

# GET request
$response = Invoke-WebRequest -Uri "http://localhost:5120/users" `
    -Method Get `
    -Headers $headers

Write-Host "Status: $($response.StatusCode)"
Write-Host "Body: $($response.Content)"
```

### Test without Token
```powershell
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5120/users" `
        -Method Get `
        -ErrorAction Stop
} catch {
    # Catches 401 error
    Write-Host "Status: $($_.Exception.Response.StatusCode)"
    # Should show: 401 Unauthorized
}
```

### Create User with Authentication
```powershell
$token = "validtoken1234567890"
$headers = @{
    "Authorization" = "Bearer $token"
    "Content-Type" = "application/json"
}

$body = @{
    FirstName = "John"
    LastName = "Doe"
    Email = "john@example.com"
    Role = "Admin"
} | ConvertTo-Json

$response = Invoke-WebRequest -Uri "http://localhost:5120/users" `
    -Method Post `
    -Headers $headers `
    -Body $body

Write-Host "Status: $($response.StatusCode)"
Write-Host "User Created: $($response.Content)"
```

---

## Middleware Extension Ideas

### Add JWT Support
```csharp
// Replace simple token validation with JWT
var tokenHandler = new JwtSecurityTokenHandler();
var token = tokenHandler.ReadJwtToken(bearerToken);
var isValid = token.ValidFrom <= DateTime.UtcNow && 
              token.ValidTo >= DateTime.UtcNow;
```

### Add Rate Limiting
```csharp
// Track requests per IP and limit to X per minute
var key = context.Connection.RemoteIpAddress.ToString();
if (requestCounter[key] > MAX_REQUESTS_PER_MINUTE)
{
    context.Response.StatusCode = 429; // Too Many Requests
    return;
}
```

### Add Request Body Logging
```csharp
// Log request body for auditing
context.Request.EnableBuffering();
using var reader = new StreamReader(context.Request.Body);
var body = await reader.ReadToEndAsync();
_logger.LogInformation("Request Body: {Body}", body);
context.Request.Body.Position = 0; // Reset for processing
```

### Add Response Compression
```csharp
// Compress responses to reduce bandwidth
if (context.Response.ContentLength > 1024)
{
    context.Response.Headers.Add("Content-Encoding", "gzip");
    // Compress response stream
}
```

---

## Configuration Best Practices

### Appsettings.json
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "UserManagementAPI.Middleware": "Information"
    }
  },
  "Authentication": {
    "TokenMinLength": 10,
    "ExemptPaths": ["/health", "/status"]
  }
}
```

### Reading Configuration in Middleware
```csharp
public class AuthenticationMiddleware
{
    private readonly IConfiguration _config;
    
    public AuthenticationMiddleware(RequestDelegate next, IConfiguration config)
    {
        _config = config;
    }
    
    private bool ShouldExemptFromAuth(PathString path)
    {
        var exemptPaths = _config.GetSection("Authentication:ExemptPaths")
            .Get<string[]>() ?? new[] { "/health" };
        return exemptPaths.Contains(path);
    }
}
```

---

## Troubleshooting

### Issue: Getting 401 for all requests
**Solution**: Check that token meets minimum length requirement (10+ chars)

### Issue: Logs not showing
**Solution**: Verify logging is configured in Program.cs:
```csharp
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
```

### Issue: Response body is empty
**Solution**: Ensure RequestResponseLoggingMiddleware properly restores the response stream

### Issue: Exceptions not being caught
**Solution**: Verify ErrorHandlingMiddleware is registered first in the pipeline

---

## Summary

The three middleware components work together to provide:
- **Security**: Authentication validates every protected request
- **Reliability**: Error handling prevents crashes and ensures consistent responses
- **Auditability**: Logging tracks all API activity for compliance

This architecture provides enterprise-grade API middleware suitable for production deployment.
