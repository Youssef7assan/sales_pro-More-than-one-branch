using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace PesticideShop.Middleware
{
    public class FirstTimeSetupMiddleware
    {
        private readonly RequestDelegate _next;

        public FirstTimeSetupMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, UserManager<IdentityUser> userManager)
        {
            // Check if this is the first time setup
            var userCount = await userManager.Users.CountAsync();
            
            // If no users exist and not already on first-time setup page
            if (userCount == 0 && 
                !context.Request.Path.StartsWithSegments("/Admin/FirstTimeSetup") &&
                !context.Request.Path.StartsWithSegments("/Identity") &&
                !context.Request.Path.StartsWithSegments("/Error") &&
                !context.Request.Path.StartsWithSegments("/css") &&
                !context.Request.Path.StartsWithSegments("/js") &&
                !context.Request.Path.StartsWithSegments("/lib") &&
                !context.Request.Path.StartsWithSegments("/image"))
            {
                context.Response.Redirect("/Admin/FirstTimeSetup");
                return;
            }

            await _next(context);
        }
    }

    public static class FirstTimeSetupMiddlewareExtensions
    {
        public static IApplicationBuilder UseFirstTimeSetup(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<FirstTimeSetupMiddleware>();
        }
    }
}
