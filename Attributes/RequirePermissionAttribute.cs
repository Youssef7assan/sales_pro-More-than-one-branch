using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PesticideShop.Services;
using System.Security.Claims;

namespace PesticideShop.Attributes
{
    public class RequirePermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string _permission;
        private readonly bool _requireBranchAccess;

        public RequirePermissionAttribute(string permission, bool requireBranchAccess = true)
        {
            _permission = permission;
            _requireBranchAccess = requireBranchAccess;
        }

        public virtual async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            // Skip if user is not authenticated
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            var userId = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                context.Result = new ForbidResult();
                return;
            }

            // Get permission service
            var permissionService = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
            
            // Get branch ID from session or route
            int? branchId = null;
            if (_requireBranchAccess)
            {
                branchId = context.HttpContext.Session.GetInt32("ActiveBranchId");
                
                // If no branch in session, try to get from route
                if (!branchId.HasValue)
                {
                    if (context.RouteData.Values.TryGetValue("branchId", out var branchIdValue) && 
                        int.TryParse(branchIdValue?.ToString(), out var routeBranchId))
                    {
                        branchId = routeBranchId;
                    }
                }
            }

            // Check if user has permission
            var hasPermission = await permissionService.HasPermissionAsync(userId, _permission, branchId);
            
            if (!hasPermission)
            {
                // Check if user can access the branch
                if (branchId.HasValue)
                {
                    var canAccessBranch = await permissionService.CanAccessBranchAsync(userId, branchId.Value);
                    if (!canAccessBranch)
                    {
                        context.Result = new RedirectToActionResult("AccessDenied", "Error", null);
                        return;
                    }
                }

                // User doesn't have the required permission
                context.Result = new RedirectToActionResult("AccessDenied", "Error", null);
                return;
            }
        }
    }

    // Convenience attributes for common permissions
    public class RequireBranchManagerAttribute : RequirePermissionAttribute
    {
        public RequireBranchManagerAttribute() : base("", false) { }

        public override async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            var userId = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                context.Result = new ForbidResult();
                return;
            }

            var permissionService = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
            
            // Check if user is super admin
            if (await permissionService.IsSuperAdminAsync(userId))
            {
                return; // Super admin has all permissions
            }

            // Get branch ID
            var branchId = context.HttpContext.Session.GetInt32("ActiveBranchId");
            if (!branchId.HasValue)
            {
                context.Result = new ForbidResult();
                return;
            }

            // Check if user is branch manager
            var isBranchManager = await permissionService.IsBranchManagerAsync(userId, branchId.Value);
            if (!isBranchManager)
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Error", null);
                return;
            }
        }
    }

    public class RequireSuperAdminAttribute : RequirePermissionAttribute
    {
        public RequireSuperAdminAttribute() : base("", false) { }

        public override async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            var userId = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                context.Result = new ForbidResult();
                return;
            }

            var permissionService = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
            var isSuperAdmin = await permissionService.IsSuperAdminAsync(userId);
            
            if (!isSuperAdmin)
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Error", null);
                return;
            }
        }
    }
}
