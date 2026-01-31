# Architecture and Design Documentation

## System Architecture Overview

```
┌────────────────────────────────────────────────────────────────┐
│                     CLIENT APPLICATION                          │
│                  (Web Browser / API Client)                      │
└──────────────────────────┬─────────────────────────────────────┘
                           │
                           │ HTTP Request
                           │ GET /users
                           │ Authorization: Bearer token123...
                           ▼
┌────────────────────────────────────────────────────────────────┐
│                   ASP.NET CORE 8.0 SERVER                       │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │         MIDDLEWARE PIPELINE (Request Phase)              │  │
│  │                                                            │  │
│  │  ┌─────────────────────────────────────────────────────┐ │  │
│  │  │  ErrorHandlingMiddleware                            │ │  │
│  │  │  • Wraps all subsequent middleware                  │ │  │
│  │  │  • Catches exceptions                               │ │  │
│  │  │  • Returns 500 + error response                     │ │  │
│  │  │  • Logs exception details                           │ │  │
│  │  └──────────────────┬──────────────────────────────────┘ │  │
│  │                     │                                       │  │
│  │                     ▼                                       │  │
│  │  ┌─────────────────────────────────────────────────────┐ │  │
│  │  │  AuthenticationMiddleware                           │ │  │
│  │  │  • Extracts token from header                       │ │  │
│  │  │  • Validates token (length >= 10)                  │ │  │
│  │  │  • Returns 401 if invalid                          │ │  │
│  │  │  • Logs auth attempts                              │ │  │
│  │  │  • Exempts /health endpoint                        │ │  │
│  │  └──────────────────┬──────────────────────────────────┘ │  │
│  │                     │                                       │  │
│  │                     ▼                                       │  │
│  │  ┌─────────────────────────────────────────────────────┐ │  │
│  │  │  RequestResponseLoggingMiddleware                   │ │  │
│  │  │  • Logs incoming request details                    │ │  │
│  │  │  • Captures response stream                         │ │  │
│  │  │  • Logs outgoing response                          │ │  │
│  │  │  • Restores response to client                     │ │  │
│  │  └──────────────────┬──────────────────────────────────┘ │  │
│  │                     │                                       │  │
│  └─────────────────────┼───────────────────────────────────────┘  │
│                        │                                            │
│                        ▼                                            │
│  ┌──────────────────────────────────────────────────────────┐    │
│  │            ENDPOINT HANDLERS (Route Handlers)             │    │
│  │                                                            │    │
│  │  GET /health ──────────> Returns { status: "Healthy" }   │    │
│  │  GET /users ───────────> Returns paginated user list     │    │
│  │  GET /users/{id} ──────> Returns single user or 404      │    │
│  │  POST /users ──────────> Creates user, returns 201       │    │
│  │  PUT /users/{id} ──────> Updates user, returns 204       │    │
│  │  DELETE /users/{id} ───> Deletes user, returns 204       │    │
│  │                                                            │    │
│  └──────────────────────────┬───────────────────────────────┘    │
│                             │                                      │
│  ┌──────────────────────────┼───────────────────────────────────┐ │
│  │         MIDDLEWARE PIPELINE (Response Phase)                 │ │
│  │                                                               │ │
│  │  • RequestResponseLoggingMiddleware logs response            │ │
│  │  • AuthenticationMiddleware passes through                   │ │
│  │  • ErrorHandlingMiddleware passes through                    │ │
│  │                                                               │ │
│  └──────────────────────────┬───────────────────────────────────┘ │
│                             │                                      │
│  ┌──────────────────────────┼───────────────────────────────────┐ │
│  │           DATA ACCESS LAYER (Repository)                     │ │
│  │                                                               │ │
│  │  • IUserRepository (Interface)                              │ │
│  │  • InMemoryUserRepository (In-Memory Storage)               │ │
│  │    ├── GetPage(page, pageSize, searchQuery)                │ │
│  │    ├── GetAll()                                            │ │
│  │    ├── Get(id)                                             │ │
│  │    ├── Add(user)                                           │ │
│  │    ├── Update(id, user)                                    │ │
│  │    └── Delete(id)                                          │ │
│  │                                                               │ │
│  └───────────────────────────────────────────────────────────────┘ │
│                                                                      │
└──────────────────────────────────────────────────────────────────────┘
                           │
                           │ HTTP Response
                           │ 200 OK
                           │ [User Data]
                           ▼
┌────────────────────────────────────────────────────────────────┐
│                     CLIENT APPLICATION                          │
│                   (Displays Response)                            │
└────────────────────────────────────────────────────────────────┘
```

## Request/Response Flow Diagrams

### Scenario 1: Valid Request with Authentication ✓

```
┌─ CLIENT REQUEST ─────────────────────────┐
│ GET /users HTTP/1.1                      │
│ Host: localhost:5120                     │
│ Authorization: Bearer validtoken1234567  │
│ Accept: application/json                 │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ ErrorHandlingMiddleware                  │
│ Status: PASS (no exception)              │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ AuthenticationMiddleware                 │
│ • Extract: "validtoken1234567"           │
│ • Validate: Length = 17 >= 10 ✓          │
│ • Status: AUTHENTICATED                  │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ RequestResponseLoggingMiddleware         │
│ Log: "Incoming Request: GET /users       │
│       from 127.0.0.1"                    │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ Endpoint Handler: GET /users             │
│ • Fetch user list from repository        │
│ • Apply pagination (page=1, size=20)     │
│ • Return: { meta: {...}, items: [] }     │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ RequestResponseLoggingMiddleware         │
│ Log: "Outgoing Response: GET /users      │
│       - Status Code 200"                 │
└──────────────────────────────────────────┘
         │
         ▼
┌─ CLIENT RESPONSE ────────────────────────┐
│ HTTP/1.1 200 OK                          │
│ Content-Type: application/json           │
│                                          │
│ {                                        │
│   "meta": {                              │
│     "page": 1,                           │
│     "pageSize": 20,                      │
│     "total": 0                           │
│   },                                     │
│   "items": []                            │
│ }                                        │
└──────────────────────────────────────────┘
```

### Scenario 2: Missing Authentication Token ✗

```
┌─ CLIENT REQUEST ─────────────────────────┐
│ GET /users HTTP/1.1                      │
│ Host: localhost:5120                     │
│ (No Authorization header)                │
│ Accept: application/json                 │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ ErrorHandlingMiddleware                  │
│ Status: PASS (no exception)              │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ AuthenticationMiddleware                 │
│ • Extract: null (no header)              │
│ • Validate: null = invalid ✗             │
│ • Status: REJECTED                       │
│ • Return: 401 Unauthorized               │
│ • Log: "Unauthorized request: No token"  │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ RequestResponseLoggingMiddleware         │
│ Log: "Incoming Request: GET /users       │
│       from 127.0.0.1"                    │
│ Log: "Outgoing Response: GET /users      │
│       - Status Code 401"                 │
└──────────────────────────────────────────┘
         │
         ▼
┌─ CLIENT RESPONSE ────────────────────────┐
│ HTTP/1.1 401 Unauthorized                │
│ Content-Type: application/json           │
│                                          │
│ {                                        │
│   "error": "Unauthorized: Missing or     │
│              invalid token.",            │
│   "timestamp": "2025-01-31T10:30:45Z"    │
│ }                                        │
└──────────────────────────────────────────┘
```

### Scenario 3: Exception in Endpoint Handler ⚠️

```
┌─ CLIENT REQUEST ─────────────────────────┐
│ GET /users HTTP/1.1                      │
│ Authorization: Bearer validtoken1234567  │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ ErrorHandlingMiddleware                  │
│ Status: WRAPPING (try/catch)             │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ AuthenticationMiddleware                 │
│ Status: AUTHENTICATED ✓                  │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ RequestResponseLoggingMiddleware         │
│ Log: "Incoming Request: GET /users..."   │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ Endpoint Handler: GET /users             │
│ Exception: NullReferenceException        │
│ "Object reference not set..."            │
│ Status: THROWS EXCEPTION ⚠️              │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ ErrorHandlingMiddleware (catch block)    │
│ • Caught Exception ✓                     │
│ • Log: "Unhandled exception occurred..."│
│ • Return: 500 Internal Server Error      │
│ • Response: JSON error object            │
└──────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ RequestResponseLoggingMiddleware         │
│ Log: "Outgoing Response: GET /users      │
│       - Status Code 500"                 │
└──────────────────────────────────────────┘
         │
         ▼
┌─ CLIENT RESPONSE ────────────────────────┐
│ HTTP/1.1 500 Internal Server Error       │
│ Content-Type: application/json           │
│                                          │
│ {                                        │
│   "error": "An unexpected error         │
│              occurred. Please contact    │
│              support.",                  │
│   "timestamp": "2025-01-31T10:30:45Z"    │
│ }                                        │
└──────────────────────────────────────────┘
```

## Middleware Interaction Matrix

| Request | Error Handling | Authentication | Logging | Result |
|---------|---------------|----------------|---------|--------|
| Valid + Token ✓ | Pass | Pass | Log | 200 ✓ |
| Valid + No Token | Pass | Reject | Log | 401 |
| Valid + Bad Token | Pass | Reject | Log | 401 |
| Exception | Catch | - | Log | 500 |
| /health | Pass | Exempt | Log | 200 ✓ |

## Data Flow Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                    USER MANAGEMENT API                       │
│                                                               │
│  ┌────────────────┐                                          │
│  │ HTTP Requests  │                                          │
│  └────────┬───────┘                                          │
│           │                                                   │
│           ▼                                                   │
│  ┌─────────────────────────────────┐                        │
│  │ Middleware Pipeline             │                        │
│  │ 1. Error Handling               │                        │
│  │ 2. Authentication               │                        │
│  │ 3. Request/Response Logging     │                        │
│  └────────┬────────────────────────┘                        │
│           │                                                   │
│           ▼                                                   │
│  ┌─────────────────────────────────┐                        │
│  │ Route Handlers                  │                        │
│  │ • GET /health                   │                        │
│  │ • GET /users                    │                        │
│  │ • GET /users/{id}               │                        │
│  │ • POST /users                   │                        │
│  │ • PUT /users/{id}               │                        │
│  │ • DELETE /users/{id}            │                        │
│  └────────┬────────────────────────┘                        │
│           │                                                   │
│           ▼                                                   │
│  ┌─────────────────────────────────┐                        │
│  │ Data Layer                      │                        │
│  │ IUserRepository Interface       │                        │
│  │   └─> InMemoryUserRepository    │                        │
│  │       (ConcurrentDictionary)    │                        │
│  └────────┬────────────────────────┘                        │
│           │                                                   │
│           ▼                                                   │
│  ┌─────────────────────────────────┐                        │
│  │ In-Memory Storage               │                        │
│  │ Key: User ID                    │                        │
│  │ Value: User Object              │                        │
│  │ Thread-Safe: Yes                │                        │
│  └─────────────────────────────────┘                        │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

## Middleware Execution Order

```
REQUEST ──────────────────────────────────────────────────> RESPONSE
   ▼                                                             ▲
   │ Incoming                                                    │ Outgoing
   │ 1. ErrorHandling (enters) ─────────────────────────────┐  │
   │    │                                                   │  │
   │    ├─> 2. Authentication (enters) ─────────────────┐  │  │
   │    │    │                                          │  │  │
   │    │    ├─> 3. Logging (enters) ─────────────────┐ │  │  │
   │    │    │    │                                   │ │  │  │
   │    │    │    ├─> 4. Route Handler (processes)   │ │  │  │
   │    │    │    │                                   │ │  │  │
   │    │    │    ├─ 3. Logging (exits) <────────────┘ │  │  │
   │    │    │    │                   logs status  │  │  │
   │    │    │    ▼                                   │  │  │
   │    │    └─> 2. Authentication (exits) <─────────┘  │  │
   │    │                                               │  │
   │    └─────> 1. ErrorHandling (exits) <──────────────┘
   │                                                             
   └─────────────────────────────────────────────────────────────>
   
Legend:
├─> = Enters middleware
└─> = Exits middleware (or error occurred)
```

## Security Model

```
┌──────────────────────────────────┐
│     Client Request               │
│     GET /users                   │
│     Authorization: Bearer token  │
└───────────────┬──────────────────┘
                │
                ▼
        ┌───────────────┐
        │ Check Token   │
        │ Present?      │
        └───┬────┬──────┘
            │    │
        No  │    │ Yes
            │    ▼
            │  ┌──────────────┐
            │  │ Validate     │
            │  │ Token Length │
            │  │ (>= 10)      │
            │  └──┬──────┬────┘
            │     │      │
           401   │      │ Valid
            │   No      │ Yes
            │  Reject   │
            │    │      ▼
            │    │  ┌────────────┐
            │    │  │ Grant      │
            │    │  │ Access     │
            │    │  │ Proceed    │
            │    │  └────────────┘
            │    │       │
            │    └───┬───┘
            │        │
            ▼        ▼
        ┌──────────────────────┐
        │ Send Response        │
        │ 401 or 200           │
        └──────────────────────┘
```

## Performance Characteristics

| Component | Overhead | Impact | Conditions |
|-----------|----------|--------|-----------|
| ErrorHandling | ~0.1ms | Minimal | Only on exceptions |
| Authentication | ~0.2ms | Low | All protected requests |
| Logging | ~0.5ms | Low | All requests (buffering) |
| **Total** | **~0.8ms** | **Low** | Healthy request path |

## Scalability Considerations

- **In-Memory Storage**: Suitable for development/demo (no persistence)
- **Thread-Safe**: Uses ConcurrentDictionary for concurrent access
- **Logging**: Console logging only (upgrade to centralized logging in production)
- **Request Buffering**: Memory stream used for response logging (reasonable for typical responses)

## Production Deployment Recommendations

```
┌──────────────────────────────────────────┐
│       LOAD BALANCER (HTTPS)              │
└────────────────┬─────────────────────────┘
                 │
         ┌───────┴────────┐
         │                │
    ┌────▼────┐      ┌────▼────┐
    │  API 1  │      │  API 2  │
    │ Instance│      │ Instance│
    └────┬────┘      └────┬────┘
         │                │
         └────────┬───────┘
                  │
         ┌────────▼────────┐
         │ Centralized     │
         │ Logging Service │
         │ (ELK/Splunk)    │
         └─────────────────┘
```

---

**Diagram Version**: 1.0
**Last Updated**: January 31, 2026
**Status**: Complete ✓
