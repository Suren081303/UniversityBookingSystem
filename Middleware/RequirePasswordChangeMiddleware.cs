using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using UniversityBookingSystem.Models;

public class RequirePasswordChangeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequirePasswordChangeMiddleware> _logger;

    public RequirePasswordChangeMiddleware(RequestDelegate next, ILogger<RequirePasswordChangeMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context, UserManager<ApplicationUser> userManager)
    {
        // Prevent caching of authenticated pages
        context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
        context.Response.Headers["Pragma"] = "no-cache";
        context.Response.Headers["Expires"] = "-1";

        var path = (context.Request.Path.Value ?? string.Empty).ToLowerInvariant();
        _logger.LogDebug("RequirePasswordChangeMiddleware: incoming path {Path}", path);

        // Allow common static assets and the ChangePassword and Logout actions to proceed.
        if (path.StartsWith("/css")
            || path.StartsWith("/js")
            || path.StartsWith("/images")
            || path.StartsWith("/lib")
            || path.StartsWith("/favicon.ico")
            || path.StartsWith("/account/changepassword")
            || path.StartsWith("/account/logout"))
        {
            await _next(context);
            return;
        }

        // If user requests the login page, ensure any existing auth cookie is cleared so the login view is shown.
        if (path.StartsWith("/account/login") || path == "/" || path.StartsWith("/home"))
        {
            // Sign out the Identity cookie (if present) so the request is treated as unauthenticated.
            // This avoids the middleware redirecting an already-authenticated-but-must-change-password user
            // before the login controller can run.
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            _logger.LogInformation("RequirePasswordChangeMiddleware: Signed out identity cookie for login/root request ({Path})", path);

            await _next(context);
            return;
        }

        // For other requests, if user is authenticated and must change password, redirect to ChangePassword
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user != null && user.MustChangePassword)
            {
                _logger.LogInformation("RequirePasswordChangeMiddleware: Authenticated user {UserId} must change password; redirecting.", user.Id);
                context.Response.Redirect("/Account/ChangePassword?firstLogin=true");
                return;
            }
        }

        await _next(context);
    }
}