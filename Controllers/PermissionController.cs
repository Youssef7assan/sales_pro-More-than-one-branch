using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Services;
using PesticideShop.Attributes;
using System.ComponentModel.DataAnnotations;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class PermissionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IPermissionService _permissionService;
        private readonly IBranchService _branchService;
        private readonly ILogger<PermissionController> _logger;

        public PermissionController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IPermissionService permissionService,
            IBranchService branchService,
            ILogger<PermissionController> logger)
        {
            _context = context;
            _userManager = userManager;
            _permissionService = permissionService;
            _branchService = branchService;
            _logger = logger;
        }

        // GET: Permission/Index
        [RequireBranchManager]
        public async Task<IActionResult> Index()
        {
            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Forbid();
            }

            // Get current user's accessible branches
            var currentUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(currentUserId);
            
            // If user is SuperAdmin, show all users; otherwise show only users from their branches
            var allUsers = await _context.Users.ToListAsync();
            var filteredUsers = new List<IdentityUser>();

            if (await _permissionService.IsSuperAdminAsync(currentUserId))
            {
                filteredUsers = allUsers;
            }
            else
            {
                // For branch managers, only show users from their accessible branches
                foreach (var user in allUsers)
                {
                    var userBranches = await _permissionService.GetUserAccessibleBranchesAsync(user.Id);
                    if (userBranches.Any(branchId => currentUserBranches.Contains(branchId)))
                    {
                        filteredUsers.Add(user);
                    }
                }
            }

            var userPermissions = new List<UserPermissionViewModel>();
            
            foreach (var user in filteredUsers)
            {
                var userBranches = await _permissionService.GetUserAccessibleBranchesAsync(user.Id);
                var userType = userBranches.Any() ? 
                    await _permissionService.GetUserTypeInBranchAsync(user.Id, userBranches.First()) : 
                    BranchUserType.RegularUser;

                userPermissions.Add(new UserPermissionViewModel
                {
                    Id = user.Id,
                    Username = user.UserName ?? "غير محدد",
                    Email = user.Email ?? "غير محدد",
                    UserType = userType,
                    BranchName = userBranches.Any() ? 
                        (await _branchService.GetBranchByIdAsync(userBranches.First()))?.Name ?? "غير محدد" : 
                        "غير محدد",
                    CreatedAt = DateTime.Now, // You might want to add this to IdentityUser
                    LastLogin = DateTime.Now // You might want to add this to IdentityUser
                });
            }

            return View(userPermissions);
        }

        // GET: Permission/Edit/5
        [RequireBranchManager]
        public async Task<IActionResult> Edit(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return NotFound();
            }

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            // Check if current user can manage this user
            var currentUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(currentUserId);
            var targetUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(userId);
            
            // SuperAdmin can manage anyone, BranchManager can only manage users in their branches
            if (!await _permissionService.IsSuperAdminAsync(currentUserId) && 
                !targetUserBranches.Any(branchId => currentUserBranches.Contains(branchId)))
            {
                return Forbid();
            }

            var userBranches = await _permissionService.GetUserAccessibleBranchesAsync(userId);
            
            // Get available branches based on current user's permissions
            List<Branch> availableBranches;
            if (await _permissionService.IsSuperAdminAsync(currentUserId))
            {
                availableBranches = (await _branchService.GetAllBranchesAsync()).ToList();
            }
            else
            {
                // Branch managers can only assign users to their accessible branches
                availableBranches = new List<Branch>();
                foreach (var branchId in currentUserBranches)
                {
                    var branch = await _branchService.GetBranchByIdAsync(branchId);
                    if (branch != null)
                    {
                        availableBranches.Add(branch);
                    }
                }
            }

            var model = new EditUserPermissionViewModel
            {
                UserId = userId,
                UserName = user.UserName ?? "غير محدد",
                Email = user.Email ?? "غير محدد",
                AvailableBranches = availableBranches.Select(b => new SelectListItem
                {
                    Value = b.Id.ToString(),
                    Text = b.Name,
                    Selected = userBranches.Contains(b.Id)
                }).ToList(),
                UserType = userBranches.Any() ? 
                    await _permissionService.GetUserTypeInBranchAsync(userId, userBranches.First()) : 
                    BranchUserType.RegularUser
            };

            return View(model);
        }

        // POST: Permission/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireBranchManager]
        public async Task<IActionResult> Edit(EditUserPermissionViewModel model)
        {
            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Forbid();
            }

            // Check if current user can manage this user
            var currentUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(currentUserId);
            var targetUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(model.UserId);
            
            // SuperAdmin can manage anyone, BranchManager can only manage users in their branches
            if (!await _permissionService.IsSuperAdminAsync(currentUserId) && 
                !targetUserBranches.Any(branchId => currentUserBranches.Contains(branchId)))
            {
                return Forbid();
            }

            // Validate that branch managers can only assign users to their accessible branches
            if (!await _permissionService.IsSuperAdminAsync(currentUserId) && 
                model.SelectedBranchIds != null)
            {
                foreach (var branchId in model.SelectedBranchIds)
                {
                    if (!currentUserBranches.Contains(branchId))
                    {
                        ModelState.AddModelError("SelectedBranchIds", "لا يمكنك تعيين المستخدم لفرع لا تملك صلاحية عليه");
                        break;
                    }
                }
            }

            // Validate that branch managers cannot assign SuperAdmin role
            if (!await _permissionService.IsSuperAdminAsync(currentUserId) && 
                model.UserType == BranchUserType.SuperAdmin)
            {
                ModelState.AddModelError("UserType", "لا يمكنك تعيين صلاحية مدير عام");
            }

            // Validate that branch managers cannot assign BranchManager role to users outside their branches
            if (!await _permissionService.IsSuperAdminAsync(currentUserId) && 
                model.UserType == BranchUserType.BranchManager)
            {
                if (model.SelectedBranchIds != null && model.SelectedBranchIds.Any())
                {
                    foreach (var branchId in model.SelectedBranchIds)
                    {
                        if (!currentUserBranches.Contains(branchId))
                        {
                            ModelState.AddModelError("UserType", "لا يمكنك تعيين صلاحية مدير فرع لفرع لا تملك صلاحية عليه");
                            break;
                        }
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                // Get available branches based on current user's permissions
                List<Branch> availableBranches;
                if (await _permissionService.IsSuperAdminAsync(currentUserId))
                {
                    availableBranches = (await _branchService.GetAllBranchesAsync()).ToList();
                }
                else
                {
                    availableBranches = new List<Branch>();
                    foreach (var branchId in currentUserBranches)
                    {
                        var branch = await _branchService.GetBranchByIdAsync(branchId);
                        if (branch != null)
                        {
                            availableBranches.Add(branch);
                        }
                    }
                }

                model.AvailableBranches = availableBranches.Select(b => new SelectListItem
                {
                    Value = b.Id.ToString(),
                    Text = b.Name
                }).ToList();
                return View(model);
            }

            try
            {
                // Remove user from all branches first
                var existingBranchUsers = await _context.BranchUsers
                    .Where(bu => bu.UserId == model.UserId)
                    .ToListAsync();

                _context.BranchUsers.RemoveRange(existingBranchUsers);

                // Add user to selected branches
                if (model.SelectedBranchIds != null && model.SelectedBranchIds.Any())
                {
                    foreach (var branchId in model.SelectedBranchIds)
                    {
                        var branchUser = new BranchUser
                        {
                            UserId = model.UserId,
                            BranchId = branchId,
                            UserType = model.UserType
                        };

                        _context.BranchUsers.Add(branchUser);
                    }
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "تم تحديث صلاحيات المستخدم بنجاح";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user permissions for user {UserId}", model.UserId);
                TempData["ErrorMessage"] = "حدث خطأ أثناء تحديث صلاحيات المستخدم";
                
                // Get available branches based on current user's permissions
                List<Branch> availableBranches;
                if (await _permissionService.IsSuperAdminAsync(currentUserId))
                {
                    availableBranches = (await _branchService.GetAllBranchesAsync()).ToList();
                }
                else
                {
                    availableBranches = new List<Branch>();
                    foreach (var branchId in currentUserBranches)
                    {
                        var branch = await _branchService.GetBranchByIdAsync(branchId);
                        if (branch != null)
                        {
                            availableBranches.Add(branch);
                        }
                    }
                }

                model.AvailableBranches = availableBranches.Select(b => new SelectListItem
                {
                    Value = b.Id.ToString(),
                    Text = b.Name
                }).ToList();
                
                return View(model);
            }
        }

        // GET: Permission/Details/5
        [RequireBranchManager]
        public async Task<IActionResult> Details(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return NotFound();
            }

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            // Check if current user can view this user's details
            var currentUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(currentUserId);
            var targetUserBranches = await _permissionService.GetUserAccessibleBranchesAsync(userId);
            
            // SuperAdmin can view anyone, BranchManager can only view users in their branches
            if (!await _permissionService.IsSuperAdminAsync(currentUserId) && 
                !targetUserBranches.Any(branchId => currentUserBranches.Contains(branchId)))
            {
                return Forbid();
            }

            var userBranches = await _permissionService.GetUserAccessibleBranchesAsync(userId);
            var userPermissions = await _permissionService.GetUserPermissionsAsync(userId);
            var isSuperAdmin = await _permissionService.IsSuperAdminAsync(userId);

            var model = new UserPermissionDetailsViewModel
            {
                UserId = userId,
                UserName = user.UserName ?? "غير محدد",
                Email = user.Email ?? "غير محدد",
                IsSuperAdmin = isSuperAdmin,
                AccessibleBranches = new List<Branch>(),
                Permissions = userPermissions
            };

            // Get branch details
            foreach (var branchId in userBranches)
            {
                var branch = await _branchService.GetBranchByIdAsync(branchId);
                if (branch != null)
                {
                    model.AccessibleBranches.Add(branch);
                }
            }

            return View(model);
        }
    }

    public class EditUserPermissionViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public BranchUserType UserType { get; set; }
        public List<int>? SelectedBranchIds { get; set; }
        public List<SelectListItem> AvailableBranches { get; set; } = new();
    }

    public class UserPermissionDetailsViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsSuperAdmin { get; set; }
        public List<Branch> AccessibleBranches { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }
}
