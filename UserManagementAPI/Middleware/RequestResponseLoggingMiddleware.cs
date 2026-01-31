namespace UserManagementAPI.Middleware;

public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Log incoming request
        _logger.LogInformation(
            "Incoming Request: {Method} {Path} from {RemoteIP}",
            context.Request.Method,
            context.Request.Path,
            context.Connection.RemoteIpAddress?.ToString() ?? "Unknown");

        // Capture original response body stream
        var originalBodyStream = context.Response.Body;

        using (var memoryStream = new MemoryStream())
        {
            // Replace response body stream with memory stream
            context.Response.Body = memoryStream;

            try
            {
                // Call next middleware
                await _next(context);

                // Log response details after request processing
                _logger.LogInformation(
                    "Outgoing Response: {Method} {Path} - Status Code {StatusCode}",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode);

                // Copy memory stream content back to original stream
                await memoryStream.CopyToAsync(originalBodyStream);
            }
            finally
            {
                // Ensure response body stream is restored
                context.Response.Body = originalBodyStream;
            }
        }
    }
}
