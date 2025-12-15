using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;

namespace PesticideShop.Services
{
    public class PermissionService : IPermissionService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PermissionService> _logger;

        public PermissionService(ApplicationDbContext context, ILogger<PermissionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> HasPermissionAsync(string userId, string permission, int? branchId = null)
        {
            try
            {
                // Super Admin has all permissions
                if (await IsSuperAdminAsync(userId))
                {
                    return true;
                }

                // Get user's branch access
                var userBranches = await GetUserAccessibleBranchesAsync(userId);
                
                // If branchId is specified, check if user has access to that branch
                if (branchId.HasValue && !userBranches.Contains(branchId.Value))
                {
                    return false;
                }

                // Get user permissions for the branch
                var userPermissions = await GetUserPermissionsAsync(userId, branchId);
                
                return userPermissions.Contains(permission);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking permission {Permission} for user {UserId} in branch {BranchId}", 
                    permission, userId, branchId);
                return false;
            }
        }

        public async Task<bool> IsBranchManagerAsync(string userId, int branchId)
        {
            try
            {
                var userType = await GetUserTypeInBranchAsync(userId, branchId);
                return userType == BranchUserType.BranchManager || userType == BranchUserType.SuperAdmin;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {UserId} is branch manager for branch {BranchId}", 
                    userId, branchId);
                return false;
            }
        }

        public async Task<bool> IsSuperAdminAsync(string userId)
        {
            try
            {
                var branchUsers = await _context.BranchUsers
                    .Where(bu => bu.UserId == userId)
                    .ToListAsync();

                return branchUsers.Any(bu => bu.UserType == BranchUserType.SuperAdmin);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {UserId} is super admin", userId);
                return false;
            }
        }

        public async Task<bool> CanAccessBranchAsync(string userId, int branchId)
        {
            try
            {
                // Super Admin can access all branches
                if (await IsSuperAdminAsync(userId))
                {
                    return true;
                }

                var accessibleBranches = await GetUserAccessibleBranchesAsync(userId);
                return accessibleBranches.Contains(branchId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking branch access for user {UserId} to branch {BranchId}", 
                    userId, branchId);
                return false;
            }
        }

        public async Task<List<string>> GetUserPermissionsAsync(string userId, int? branchId = null)
        {
            try
            {
                var permissions = new List<string>();

                // Get user's branch assignments
                var branchUsersQuery = _context.BranchUsers
                    .Where(bu => bu.UserId == userId);

                if (branchId.HasValue)
                {
                    branchUsersQuery = branchUsersQuery.Where(bu => bu.BranchId == branchId.Value);
                }

                var branchUsers = await branchUsersQuery.ToListAsync();

                foreach (var branchUser in branchUsers)
                {
                    // Get base permissions for user type
                    var basePermissions = Permissions.GetPermissionsForUserType(branchUser.UserType);
                    permissions.AddRange(basePermissions);

                    // Add additional permissions if specified
                    if (!string.IsNullOrEmpty(branchUser.AdditionalPermissions))
                    {
                        try
                        {
                            var additionalPermissions = System.Text.Json.JsonSerializer.Deserialize<List<string>>(branchUser.AdditionalPermissions);
                            if (additionalPermissions != null)
                            {
                                permissions.AddRange(additionalPermissions);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error deserializing additional permissions for user {UserId}", userId);
                        }
                    }
                }

                return permissions.Distinct().ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting permissions for user {UserId} in branch {BranchId}", 
                    userId, branchId);
                return new List<string>();
            }
        }

        public async Task<List<int>> GetUserAccessibleBranchesAsync(string userId)
        {
            try
            {
                var branchUsers = await _context.BranchUsers
                    .Where(bu => bu.UserId == userId)
                    .ToListAsync();

                var accessibleBranches = new List<int>();

                foreach (var branchUser in branchUsers)
                {
                    // Super Admin can access all branches
                    if (branchUser.UserType == BranchUserType.SuperAdmin)
                    {
                        var allBranches = await _context.Branches
                            .Where(b => b.IsActive)
                            .Select(b => b.Id)
                            .ToListAsync();
                        accessibleBranches.AddRange(allBranches);
                        break;
                    }

                    // Add the branch
                    accessibleBranches.Add(branchUser.BranchId);

                    // Add additional branches if specified
                    if (!string.IsNullOrEmpty(branchUser.AdditionalBranchIds))
                    {
                        try
                        {
                            var additionalBranchIds = System.Text.Json.JsonSerializer.Deserialize<List<int>>(branchUser.AdditionalBranchIds);
                            if (additionalBranchIds != null)
                            {
                                accessibleBranches.AddRange(additionalBranchIds);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error deserializing additional branch IDs for user {UserId}", userId);
                        }
                    }
                }

                return accessibleBranches.Distinct().ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting accessible branches for user {UserId}", userId);
                return new List<int>();
            }
        }

        public async Task<BranchUserType> GetUserTypeInBranchAsync(string userId, int branchId)
        {
            try
            {
                var branchUser = await _context.BranchUsers
                    .FirstOrDefaultAsync(bu => bu.UserId == userId && bu.BranchId == branchId);

                return branchUser?.UserType ?? BranchUserType.RegularUser;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user type for user {UserId} in branch {BranchId}", 
                    userId, branchId);
                return BranchUserType.RegularUser;
            }
        }
    }
}
