using Microsoft.AspNetCore.Identity;
using PesticideShop.Services;

namespace PesticideShop.Middleware
{
    public class BranchContextMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<BranchContextMiddleware> _logger;

        public BranchContextMiddleware(RequestDelegate next, ILogger<BranchContextMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IBranchService branchService, UserManager<IdentityUser> userManager)
        {
            try
            {
                // Skip middleware for non-authenticated users
                if (!context.User.Identity?.IsAuthenticated ?? true)
                {
                    await _next(context);
                    return;
                }

                var userId = userManager.GetUserId(context.User);
                if (string.IsNullOrEmpty(userId))
                {
                    await _next(context);
                    return;
                }

                // Get active branch from session
                var activeBranchId = context.Session.GetInt32("ActiveBranchId");

                // If no active branch in session, try to get user's default branch
                if (activeBranchId == null)
                {
                    var userBranches = await branchService.GetUserBranchesAsync(userId);
                    var defaultBranch = userBranches.FirstOrDefault();
                    
                    if (defaultBranch != null)
                    {
                        activeBranchId = defaultBranch.Id;
                        context.Session.SetInt32("ActiveBranchId", defaultBranch.Id);
                        _logger.LogInformation($"Set default branch {defaultBranch.Id} for user {userId}");
                    }
                }

                // Verify user has access to the active branch
                if (activeBranchId.HasValue)
                {
                    var hasAccess = await branchService.HasUserAccessToBranchAsync(userId, activeBranchId.Value);
                    if (!hasAccess)
                    {
                        _logger.LogWarning($"User {userId} does not have access to branch {activeBranchId.Value}");
                        context.Session.Remove("ActiveBranchId");
                        activeBranchId = null;
                    }
                }

                // Store branch context in HttpContext for easy access
                context.Items["ActiveBranchId"] = activeBranchId;
                context.Items["UserId"] = userId;

                // Add branch context to ViewData for views
                if (context.Request.Path.StartsWithSegments("/api") == false)
                {
                    // This will be available in all views
                    context.Items["BranchContext"] = new BranchContext
                    {
                        ActiveBranchId = activeBranchId,
                        UserId = userId,
                        HasMultipleBranches = await HasMultipleBranches(userId, branchService)
                    };
                }

                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in BranchContextMiddleware");
                await _next(context);
            }
        }

        private async Task<bool> HasMultipleBranches(string userId, IBranchService branchService)
        {
            try
            {
                var userBranches = await branchService.GetUserBranchesAsync(userId);
                return userBranches.Count() > 1;
            }
            catch
            {
                return false;
            }
        }
    }

    public class BranchContext
    {
        public int? ActiveBranchId { get; set; }
        public string? UserId { get; set; }
        public bool HasMultipleBranches { get; set; }
    }

    // Extension method to register the middleware
    public static class BranchContextMiddlewareExtensions
    {
        public static IApplicationBuilder UseBranchContext(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<BranchContextMiddleware>();
        }
    }
}
