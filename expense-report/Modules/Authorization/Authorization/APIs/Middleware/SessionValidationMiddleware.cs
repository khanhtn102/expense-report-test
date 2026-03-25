using System.Net;
using Expense.Shared.Consts.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace Authorization.APIs.Middleware
{
    public class SessionValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _memoryCache;

        // Paths that don't require session validation
        private static readonly string[] ExcludedPaths = new[]
        {
            "/api/auth/signin",
            "/api/auth/credential/signin",
            "/api/auth/credential/register",
            "/api/auth/identity-configuration",
            "/api/auth/refresh-token",
            "/swagger",
            "/health"
        };

        public SessionValidationMiddleware(RequestDelegate next, IMemoryCache memoryCache)
        {
            _next = next;
            _memoryCache = memoryCache;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value?.ToLower() ?? string.Empty;

            // Skip validation for excluded paths (public endpoints)
            if (ExcludedPaths.Any(excludedPath => path.StartsWith(excludedPath.ToLower())))
            {
                await _next(context);
                return;
            }

            // Skip validation if user is not authenticated (public access allowed)
            if (!context.User.Identity?.IsAuthenticated ?? true)
            {
                await _next(context);
                return;
            }

            // User IS authenticated → Session validation is MANDATORY
            // Get session ID from header
            if (!context.Request.Headers.TryGetValue("X-Session-Id", out var sessionIdValues))
            {
                // Authenticated request without session ID → Reject
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Session ID is required for authenticated requests" });
                return;
            }

            var sessionId = sessionIdValues.FirstOrDefault();
            if (string.IsNullOrEmpty(sessionId))
            {
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Invalid session ID" });
                return;
            }

            // Validate session exists in cache
            var cacheKey = $"{CacheKey.SessionPrefix}{sessionId}";

            // TryGetValue automatically applies sliding expiration (extends the expiration time)
            if (!_memoryCache.TryGetValue<string>(cacheKey, out var cachedSessionId))
            {
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Session not found or expired" });
                return;
            }

            // Session is valid and has been automatically extended (sliding expiration)
            // Continue processing the request
            await _next(context);
        }
    }
}
