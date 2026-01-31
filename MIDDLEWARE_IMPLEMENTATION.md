# User Management API - Middleware Implementation

## Overview
This project implements three critical middleware components for the User Management API to comply with TechHive Solutions' corporate policies:

1. **Error Handling Middleware** - Catches unhandled exceptions and returns consistent JSON error responses
2. **Authentication Middleware** - Validates token-based authentication on API endpoints
3. **Request/Response Logging Middleware** - Logs all incoming requests and outgoing responses for auditing

## Middleware Architecture

### Middleware Pipeline Order
The middleware is configured in the correct order for optimal security and performance:

```
1. ErrorHandlingMiddleware (first)
   └─ Catches all exceptions throughout the pipeline
   
2. AuthenticationMiddleware
   └─ Validates tokens before processing requests
   
3. RequestResponseLoggingMiddleware (last)
   └─ Logs all requests and responses
   
4. Endpoint Handlers
   └─ Route-specific logic
```

### Why This Order Matters?
- **Error Handling First**: Catches any exceptions from subsequent middleware
- **Authentication Second**: Rejects unauthorized requests before logging/processing
- **Logging Last**: Logs all requests that pass through previous middleware

## Middleware Components

### 1. ErrorHandlingMiddleware (`Middleware/ErrorHandlingMiddleware.cs`)
**Purpose**: Centralized exception handling across the API

**Features**:
- Catches all unhandled exceptions
- Returns consistent JSON error response format
- Includes timestamp for audit trails
- Logs exception details for debugging

**Response Format**:
```json
{
  "error": "An unexpected error occurred. Please contact support.",
  "timestamp": "2025-01-31T10:30:45.1234567Z"
}
```

### 2. AuthenticationMiddleware (`Middleware/AuthenticationMiddleware.cs`)
**Purpose**: Token-based authentication validation

**Features**:
- Validates Bearer token from Authorization header
- Exempts health check endpoint from authentication
- Returns 401 Unauthorized for missing/invalid tokens
- Includes token validation logging for security audit

**Token Requirements**:
- Must be sent in `Authorization: Bearer <token>` header
- Minimum length: 10 characters
- Logs token access (truncated for security)

**Response for Missing/Invalid Token**:
```json
{
  "error": "Unauthorized: Missing or invalid token.",
  "timestamp": "2025-01-31T10:30:45.1234567Z"
}
```

### 3. RequestResponseLoggingMiddleware (`Middleware/RequestResponseLoggingMiddleware.cs`)
**Purpose**: Audit logging of all API requests and responses

**Features**:
- Logs incoming request details (HTTP method, path, client IP)
- Logs outgoing response status code
- Uses structured logging for easy filtering in monitoring tools
- Preserves response body for client consumption

**Log Entries**:
```
Incoming Request: GET /users from 127.0.0.1
Outgoing Response: GET /users - Status Code 200
```

## Configuration

The middleware is registered in `Program.cs`:

```csharp
// Configure middleware pipeline in the correct order:
// 1. Error handling middleware (first - catches all exceptions)
app.UseMiddleware<ErrorHandlingMiddleware>();

// 2. Authentication middleware (validates tokens)
app.UseMiddleware<AuthenticationMiddleware>();

// 3. Request/Response logging middleware (last - logs all requests)
app.UseMiddleware<RequestResponseLoggingMiddleware>();
```

## Usage Examples

### With Valid Token (Successful)
```powershell
Invoke-WebRequest -Uri "http://localhost:5120/users" `
  -Headers @{"Authorization" = "Bearer validtoken1234567890"}
```
Expected: 200 OK with user list

### Without Token (Unauthorized)
```powershell
Invoke-WebRequest -Uri "http://localhost:5120/users"
```
Expected: 401 Unauthorized with error message

### Health Check (No Auth Required)
```powershell
Invoke-WebRequest -Uri "http://localhost:5120/health"
```
Expected: 200 OK with `{ "status": "Healthy" }`

## Testing

### Run the Test Script
```powershell
cd "C:\Users\user\Documents\works\coursera\UserManagementAPI"
.\test-middleware.ps1
```

The test script validates:
1. ✓ Health check without authentication
2. ✓ Successful requests with valid tokens
3. ✓ Rejected requests without tokens
4. ✓ Rejected requests with invalid tokens
5. ✓ User creation with proper authentication

### View Logs
The console output shows real-time logs from all middleware components:
- Request logging: "Incoming Request: {METHOD} {PATH}"
- Authentication: "Authentication successful" or "Unauthorized request"
- Response logging: "Outgoing Response: {METHOD} {PATH} - Status Code {CODE}"
- Error handling: Detailed exception logs

## Security Considerations

### Token Validation
**Current Implementation**: Simple length-based validation (>=10 chars)
**Production**: Should implement:
- JWT signature validation
- Token expiration checking
- OAuth2/Identity provider integration
- Encrypted secret key management

### Sensitive Data
- Token values are truncated in logs for security (only first 10 chars visible)
- Exception details logged but not returned to clients
- Sensitive fields should be excluded from response logging

## Performance Impact

- **Error Handling**: Minimal overhead, only on exceptions
- **Authentication**: Lightweight header parsing and validation
- **Logging**: Uses memory stream buffering with proper cleanup

The middleware pipeline has been optimized for:
- Early rejection of unauthorized requests
- Efficient memory management in logging middleware
- Minimal overhead on healthy request paths

## Future Enhancements

1. **JWT Support**: Add JWT token validation with claims extraction
2. **Rate Limiting**: Implement middleware to prevent abuse
3. **Request/Response Body Logging**: Capture and log payloads for debugging
4. **Custom Claims**: Extract user information from tokens
5. **Role-Based Access Control**: Middleware-level authorization checks
6. **Performance Metrics**: Track request duration and performance

## File Structure
```
UserManagementAPI/
├── Middleware/
│   ├── ErrorHandlingMiddleware.cs
│   ├── AuthenticationMiddleware.cs
│   └── RequestResponseLoggingMiddleware.cs
├── Program.cs (updated with middleware registration)
├── User.cs
├── UserCreateDto.cs
├── UserUpdateDto.cs
├── IUserRepository.cs
└── InMemoryUserRepository.cs
```

## Compliance

✓ **Logging**: All incoming requests and outgoing responses logged
✓ **Error Handling**: Centralized, consistent error responses in JSON format
✓ **Authentication**: Token-based authentication with standardized validation
✓ **Security**: Middleware pipeline optimized for security and performance

This implementation complies with TechHive Solutions' corporate policies for API security and auditability.
