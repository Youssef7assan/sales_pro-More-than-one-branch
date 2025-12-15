using Microsoft.AspNetCore.Mvc;
using PesticideShop.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace PesticideShop.ViewComponents
{
    public class UserRoleViewComponent : ViewComponent
    {
        private readonly IPermissionService _permissionService;

        public UserRoleViewComponent(IPermissionService permissionService)
        {
            _permissionService = permissionService;
        }

        public async Task<IViewComponentResult> InvokeAsync(string allowedRoles = null)
        {
            // Check if user is authenticated
            if (!HttpContext.User.Identity?.IsAuthenticated ?? true)
            {
                return Content(string.Empty);
            }

            var userId = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Content(string.Empty);
            }

            // Check if user is super admin (has access to everything)
            if (await _permissionService.IsSuperAdminAsync(userId))
            {
                return View("Authorized");
            }

            // If no specific roles specified, show for all authenticated users
            if (string.IsNullOrEmpty(allowedRoles))
            {
                return View("Authorized");
            }

            // Get user's role in current branch
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (!activeBranchId.HasValue)
            {
                return Content(string.Empty);
            }

            var userType = await _permissionService.GetUserTypeInBranchAsync(userId, activeBranchId.Value);
            
            // Check if user's role is in allowed roles
            var allowedRolesList = allowedRoles.Split(',').Select(r => r.Trim()).ToList();
            var userRoleName = userType.ToString();
            
            if (allowedRolesList.Contains(userRoleName))
            {
                return View("Authorized");
            }

            return Content(string.Empty);
        }
    }
}
