using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Services;
using System.ComponentModel.DataAnnotations;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly IBranchService _branchService;

        public AdminController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, ApplicationDbContext context, IBranchService branchService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _branchService = branchService;
        }



        // GET: Admin/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Admin/FirstTimeSetup
        [AllowAnonymous]
        public async Task<IActionResult> FirstTimeSetup()
        {
            // Check if any users exist
            var userCount = await _userManager.Users.CountAsync();
            
            // If users exist, redirect to login
            if (userCount > 0)
            {
                return RedirectToAction("Login", "Account", new { area = "Identity" });
            }

            return View();
        }

        // POST: Admin/FirstTimeSetup
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FirstTimeSetup(AdminRegisterViewModel model)
        {
            // Check if any users exist
            var userCount = await _userManager.Users.CountAsync();
            
            // If users exist, redirect to login
            if (userCount > 0)
            {
                return RedirectToAction("Login", "Account", new { area = "Identity" });
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Create the first admin user
                    var user = new IdentityUser 
                    { 
                        UserName = model.Username, 
                        Email = model.Email,
                        EmailConfirmed = true
                    };
                    
                    var result = await _userManager.CreateAsync(user, model.Password);

                    if (result.Succeeded)
                    {
                        // Create default branch
                        var branchService = HttpContext.RequestServices.GetRequiredService<IBranchService>();
                        var defaultBranch = new Branch
                        {
                            Name = "الفرع الرئيسي",
                            Code = "MAIN",
                            Address = "العنوان الرئيسي",
                            City = "المدينة الرئيسية",
                            IsActive = true
                        };
                        
                        var createdBranch = await branchService.CreateBranchAsync(defaultBranch);
                        
                        // Add user to default branch as manager
                        await branchService.AddUserToBranchAsync(createdBranch.Id, user.Id, BranchUserType.SuperAdmin);

                        // Log the activity
                        var activityService = HttpContext.RequestServices.GetRequiredService<IActivityService>();
                        await activityService.LogActivityAsync(
                            "System",
                            "FirstTimeSetup",
                            "تم إعداد النظام لأول مرة",
                            $"تم إنشاء المدير العام: {model.Username} والفرع الرئيسي",
                            "SystemSetup"
                        );

                        TempData["SuccessMessage"] = "تم إعداد النظام بنجاح! يمكنك الآن تسجيل الدخول.";
                        return RedirectToAction("Login", "Account", new { area = "Identity" });
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, $"حدث خطأ أثناء إعداد النظام: {ex.Message}");
                }
            }

            return View(model);
        }

        // GET: Admin/Register
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }



        // POST: Admin/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(AdminRegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Create the user
                    var user = new IdentityUser 
                    { 
                        UserName = model.Username, 
                        Email = model.Email,
                        EmailConfirmed = true // Auto-confirm email for admin users
                    };
                    
                    var result = await _userManager.CreateAsync(user, model.Password);

                    if (result.Succeeded)
                    {
                        // Add user to all branches as Super Admin
                        var branchService = HttpContext.RequestServices.GetRequiredService<IBranchService>();
                        var branches = await branchService.GetAllBranchesAsync();
                        
                        // If no branches exist, create a default branch
                        if (!branches.Any())
                        {
                            var defaultBranch = new Branch
                            {
                                Name = "الفرع الرئيسي",
                                Code = "MAIN",
                                Address = "العنوان الرئيسي",
                                City = "المدينة الرئيسية",
                                IsActive = true
                            };
                            
                            var createdBranch = await branchService.CreateBranchAsync(defaultBranch);
                            branches = new List<Branch> { createdBranch };
                        }
                        
                        foreach (var branch in branches)
                        {
                            try
                            {
                                await branchService.AddUserToBranchAsync(branch.Id, user.Id, BranchUserType.SuperAdmin);
                            }
                            catch (Exception ex)
                            {
                                // Log error but continue
                                Console.WriteLine($"Error adding user to branch {branch.Id}: {ex.Message}");
                            }
                        }

                        // Log the activity
                        var activityService = HttpContext.RequestServices.GetRequiredService<IActivityService>();
                        await activityService.LogActivityAsync(
                            User.Identity?.Name ?? "System",
                            "CreateSuperAdmin",
                            $"تم إنشاء مدير عام جديد: {model.Username}",
                            $"Email: {model.Email}, UserId: {user.Id}",
                            "AdminManagement"
                        );

                        TempData["SuccessMessage"] = $"تم إنشاء حساب المدير العام '{model.Username}' بنجاح! تم ربطه بجميع الفروع.";
                        return RedirectToAction(nameof(Users));
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, $"حدث خطأ أثناء إنشاء الحساب: {ex.Message}");
                }
            }

            return View(model);
        }







        // GET: Admin/Users
        [AllowAnonymous]
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.ToListAsync();
            var branchService = HttpContext.RequestServices.GetRequiredService<IBranchService>();
            
            var userViewModels = new List<UserPermissionViewModel>();
            
            foreach (var user in users)
            {
                var userViewModel = new UserPermissionViewModel
                {
                    Id = user.Id,
                    Username = user.UserName ?? "",
                    Email = user.Email ?? "",
                    CreatedAt = DateTime.Now, // You might want to add this to IdentityUser
                    LastLogin = DateTime.Now, // You might want to add this to IdentityUser
                    IsActive = true
                };
                
                // Get user's branch and permissions
                try
                {
                    var userBranches = await branchService.GetUserBranchesAsync(user.Id);
                    if (userBranches != null && userBranches.Any())
                    {
                        var firstBranch = userBranches.First();
                        userViewModel.BranchName = firstBranch?.Name ?? "غير محدد";
                        
                        // Get user type from branch
                        if (firstBranch != null)
                        {
                            var branchUser = await branchService.GetBranchUserAsync(firstBranch.Id, user.Id);
                            if (branchUser != null)
                            {
                                userViewModel.UserType = branchUser.UserType;
                            }
                            else
                            {
                                userViewModel.UserType = BranchUserType.RegularUser;
                            }
                        }
                        else
                        {
                            userViewModel.UserType = BranchUserType.RegularUser;
                        }
                    }
                    else
                    {
                        userViewModel.BranchName = "غير محدد";
                        userViewModel.UserType = BranchUserType.RegularUser;
                    }
                }
                catch
                {
                    userViewModel.BranchName = "غير محدد";
                    userViewModel.UserType = BranchUserType.RegularUser;
                }
                
                userViewModels.Add(userViewModel);
            }

            return View(userViewModels);
        }

        // GET: Admin/AddUser
        [AllowAnonymous]
        public IActionResult AddUser()
        {
            return View();
        }

        // POST: Admin/EditUser
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> EditUser(string userId, string username, string email)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "المستخدم غير موجود";
                    return RedirectToAction(nameof(Users));
                }

                user.UserName = username;
                user.Email = email;
                
                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "تم تحديث بيانات المستخدم بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "حدث خطأ أثناء تحديث المستخدم";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ: {ex.Message}";
            }

            return RedirectToAction(nameof(Users));
        }

        // POST: Admin/DeleteUser
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "المستخدم غير موجود";
                    return RedirectToAction(nameof(Users));
                }

                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "تم حذف المستخدم بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "حدث خطأ أثناء حذف المستخدم";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ: {ex.Message}";
            }

            return RedirectToAction(nameof(Users));
        }

        // POST: Admin/ChangePermissions
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ChangePermissions(string userId, int userType, int branchId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "المستخدم غير موجود";
                    return RedirectToAction(nameof(Users));
                }

                var branchService = HttpContext.RequestServices.GetRequiredService<IBranchService>();
                
                // Remove user from all branches first
                var userBranches = await branchService.GetUserBranchesAsync(userId);
                foreach (var branch in userBranches)
                {
                    try
                    {
                        await branchService.RemoveUserFromBranchAsync(branch.Id, userId);
                    }
                    catch { /* Ignore errors */ }
                }

                // Add user to selected branch with new permissions
                await branchService.AddUserToBranchAsync(branchId, userId, (BranchUserType)userType);

                TempData["SuccessMessage"] = "تم تحديث صلاحيات المستخدم بنجاح";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ: {ex.Message}";
            }

            return RedirectToAction(nameof(Users));
        }

        // POST: Admin/AddUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser(AdminRegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new IdentityUser { UserName = model.Username, Email = model.Email };
                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "تم إنشاء حساب المستخدم بنجاح!";
                    return RedirectToAction(nameof(Users));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }


        // GET: Admin/CreateDefaultBranch
        [AllowAnonymous]
        public async Task<IActionResult> CreateDefaultBranch()
        {
            try
            {
                var branchService = HttpContext.RequestServices.GetRequiredService<IBranchService>();
                var branches = await branchService.GetAllBranchesAsync();
                
                if (!branches.Any())
                {
                    var defaultBranch = new Branch
                    {
                        Name = "الفرع الرئيسي",
                        Code = "MAIN",
                        Address = "العنوان الرئيسي",
                        City = "المدينة الرئيسية",
                        IsActive = true
                    };
                    
                    await branchService.CreateBranchAsync(defaultBranch);
                    TempData["SuccessMessage"] = "تم إنشاء الفرع الرئيسي بنجاح!";
                }
                else
                {
                    TempData["InfoMessage"] = "يوجد فروع بالفعل في النظام.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ: {ex.Message}";
            }
            
            return RedirectToAction(nameof(Users));
        }

        // GET: Admin/ResetStatistics
        [AllowAnonymous]
        public async Task<IActionResult> ResetStatistics()
        {
            return View();
        }

        // POST: Admin/ResetStatistics
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> ResetStatisticsConfirmed()
        {
            try
            {
                // Clear all customer transactions
                var customerTransactions = await _context.CustomerTransactions.ToListAsync();
                _context.CustomerTransactions.RemoveRange(customerTransactions);

                

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Statistics have been reset successfully! All transactions have been cleared.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error resetting statistics: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/ChangePermissionsAdvanced
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePermissionsAdvanced(string userId, int branchId, BranchUserType userType, bool canAccessAllBranches = false, string? additionalBranchIds = null)
        {
            try
            {
                // Log the received parameters
                System.Diagnostics.Debug.WriteLine($"ChangePermissionsAdvanced called with: userId={userId}, branchId={branchId}, userType={userType}, canAccessAllBranches={canAccessAllBranches}, additionalBranchIds={additionalBranchIds}");
                
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                // Check if user already exists in this branch
                var existingBranchUser = await _context.BranchUsers
                    .FirstOrDefaultAsync(bu => bu.UserId == userId && bu.BranchId == branchId);

                if (existingBranchUser != null)
                {
                    // Update existing record
                    System.Diagnostics.Debug.WriteLine($"Updating existing BranchUser: UserId={userId}, BranchId={branchId}");
                    existingBranchUser.UserType = userType;
                    existingBranchUser.CanAccessAllBranches = canAccessAllBranches;
                    existingBranchUser.AdditionalBranchIds = additionalBranchIds;
                    existingBranchUser.IsActive = true;
                }
                else
                {
                    // Remove user from all other branches first
                    var userBranches = await _branchService.GetUserBranchesAsync(userId);
                    foreach (var branch in userBranches)
                    {
                        try
                        {
                            await _branchService.RemoveUserFromBranchAsync(branch.Id, userId);
                        }
                        catch { /* Ignore errors */ }
                    }

                    // Add user to new branch with advanced permissions
                    var branchUser = new BranchUser
                    {
                        UserId = userId,
                        BranchId = branchId,
                        UserType = userType,
                        CanAccessAllBranches = canAccessAllBranches,
                        AdditionalBranchIds = additionalBranchIds,
                        CreatedAt = DateTime.Now,
                        IsActive = true
                    };

                    System.Diagnostics.Debug.WriteLine($"About to add new BranchUser: UserId={branchUser.UserId}, BranchId={branchUser.BranchId}, UserType={branchUser.UserType}");
                    
                    _context.BranchUsers.Add(branchUser);
                }
                
                System.Diagnostics.Debug.WriteLine("BranchUser changes prepared, about to save changes...");
                await _context.SaveChangesAsync();

                System.Diagnostics.Debug.WriteLine("Permissions updated successfully");
                return Json(new { success = true, message = "تم تحديث الصلاحيات بنجاح" });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating permissions: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Inner exception: {ex.InnerException?.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // GET: Admin/GetUserBranches
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetUserBranches(string userId)
        {
            try
            {
                var branchUser = await _context.BranchUsers
                    .Include(bu => bu.Branch)
                    .FirstOrDefaultAsync(bu => bu.UserId == userId);

                if (branchUser == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                var allBranches = await _context.Branches
                    .Where(b => b.IsActive)
                    .Select(b => new { b.Id, b.Name })
                    .ToListAsync();

                var userBranches = new List<object>();
                if (branchUser.CanAccessAllBranches)
                {
                    userBranches = allBranches.Select(b => new { b.Id, b.Name, Selected = true }).Cast<object>().ToList();
                }
                else
                {
                    var allowedBranchIds = branchUser.AllowedBranchIds;
                    userBranches = allBranches.Select(b => new { 
                        b.Id, 
                        b.Name, 
                        Selected = allowedBranchIds.Contains(b.Id) 
                    }).Cast<object>().ToList();
                }

                return Json(new { 
                    success = true, 
                    canAccessAll = branchUser.CanAccessAllBranches,
                    branches = userBranches 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // GET: Admin/GetBranches (for AJAX)
        [AllowAnonymous]
        public async Task<IActionResult> GetBranches()
        {
            try
            {
                var branches = await _branchService.GetAllBranchesAsync();
                var result = branches.Select(b => new { id = b.Id, name = b.Name }).ToList();
                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new List<object>());
            }
        }
    }
} 