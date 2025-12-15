using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Services;
using PesticideShop.Attributes;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class BranchController : Controller
    {
        private readonly IBranchService _branchService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IActivityService _activityService;
        private readonly ILogger<BranchController> _logger;

        public BranchController(
            IBranchService branchService,
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IActivityService activityService,
            ILogger<BranchController> logger)
        {
            _branchService = branchService;
            _context = context;
            _userManager = userManager;
            _activityService = activityService;
            _logger = logger;
        }

        // GET: Branch
        [RequirePermission(Permissions.BRANCH_VIEW)]
        public async Task<IActionResult> Index()
        {
            var branches = await _branchService.GetAllBranchesAsync();
            return View(branches);
        }

        // GET: Branch/GetBranches (for AJAX)
        [AllowAnonymous]
        public async Task<IActionResult> GetBranches()
        {
            var branches = await _branchService.GetAllBranchesAsync();
            var result = branches.Select(b => new { id = b.Id, name = b.Name }).ToList();
            return Json(result);
        }

        // GET: Branch/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var branch = await _branchService.GetBranchByIdAsync(id.Value);
            if (branch == null)
            {
                return NotFound();
            }

            // Get branch statistics
            var statistics = await _branchService.GetBranchStatisticsAsync(id.Value);
            ViewData["Statistics"] = statistics;

            // Get recent activity
            var recentActivity = await _context.ActivityLogs
                .Where(a => a.BranchId == id)
                .OrderByDescending(a => a.Timestamp)
                .Take(10)
                .ToListAsync();
            ViewData["RecentActivity"] = recentActivity;

            return View(branch);
        }

        // GET: Branch/Create
        [RequirePermission(Permissions.BRANCH_CREATE)]
        public async Task<IActionResult> Create()
        {
            // Get all users for manager selection
            try
            {
                var users = await _userManager.Users.ToListAsync();
                ViewBag.ManagerUsers = new SelectList(users, "Id", "UserName");
            }
            catch
            {
                ViewBag.ManagerUsers = new SelectList(new List<IdentityUser>(), "Id", "UserName");
            }
            
            return View();
        }

        // POST: Branch/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequirePermission(Permissions.BRANCH_CREATE)]
        public async Task<IActionResult> Create(Branch branch)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _branchService.CreateBranchAsync(branch);
                    TempData["SuccessMessage"] = $"تم إنشاء الفرع '{branch.Name}' بنجاح";
                    return RedirectToAction(nameof(Index));
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating branch");
                    ModelState.AddModelError("", "حدث خطأ أثناء إنشاء الفرع");
                }
            }

            // Reload users for dropdown
            try
            {
                var users = await _userManager.Users.ToListAsync();
                ViewBag.ManagerUsers = new SelectList(users, "Id", "UserName", branch.ManagerUserId);
            }
            catch
            {
                ViewBag.ManagerUsers = new SelectList(new List<IdentityUser>(), "Id", "UserName", branch.ManagerUserId);
            }
            
            return View(branch);
        }

        // GET: Branch/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var branch = await _branchService.GetBranchByIdAsync(id.Value);
            if (branch == null)
            {
                return NotFound();
            }

            // Get all users for manager selection
            try
            {
                var users = await _userManager.Users.ToListAsync();
                ViewBag.ManagerUsers = new SelectList(users, "Id", "UserName", branch.ManagerUserId);
            }
            catch
            {
                ViewBag.ManagerUsers = new SelectList(new List<IdentityUser>(), "Id", "UserName", branch.ManagerUserId);
            }
            
            return View(branch);
        }

        // POST: Branch/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Branch branch)
        {
            if (id != branch.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _branchService.UpdateBranchAsync(branch);
                    TempData["SuccessMessage"] = $"تم تحديث الفرع '{branch.Name}' بنجاح";
                    return RedirectToAction(nameof(Index));
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating branch");
                    ModelState.AddModelError("", "حدث خطأ أثناء تحديث الفرع");
                }
            }

            // Reload users for dropdown
            try
            {
                var users = await _userManager.Users.ToListAsync();
                ViewBag.ManagerUsers = new SelectList(users, "Id", "UserName", branch.ManagerUserId);
            }
            catch
            {
                ViewBag.ManagerUsers = new SelectList(new List<IdentityUser>(), "Id", "UserName", branch.ManagerUserId);
            }
            
            return View(branch);
        }

        // GET: Branch/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var branch = await _branchService.GetBranchByIdAsync(id.Value);
            if (branch == null)
            {
                return NotFound();
            }

            return View(branch);
        }

        // POST: Branch/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var result = await _branchService.DeleteBranchAsync(id);
                if (result)
                {
                    TempData["SuccessMessage"] = "تم حذف الفرع بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "لم يتم العثور على الفرع";
                }
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting branch");
                TempData["ErrorMessage"] = "حدث خطأ أثناء حذف الفرع";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Branch/ManageUsers/5
        public async Task<IActionResult> ManageUsers(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var branch = await _branchService.GetBranchByIdAsync(id.Value);
            if (branch == null)
            {
                return NotFound();
            }

            var branchUsers = await _branchService.GetBranchUsersAsync(id.Value);
            ViewData["BranchUsers"] = branchUsers;

            // Get all users not in this branch
            try
            {
                var allUsers = await _userManager.Users.ToListAsync();
                var branchUserIds = branchUsers.Select(bu => bu.UserId).ToList();
                var availableUsers = allUsers.Where(u => u != null && !branchUserIds.Contains(u.Id)).ToList();
                
                ViewBag.AvailableUsers = new SelectList(availableUsers, "Id", "UserName");
            }
            catch
            {
                ViewBag.AvailableUsers = new SelectList(new List<IdentityUser>(), "Id", "UserName");
            }
            
            try
            {
                var userTypes = new List<object>
                {
                    new { Value = 0, Name = "مدير عام" },
                    new { Value = 1, Name = "مدير الفرع" },
                    new { Value = 2, Name = "كاشير" },
                    new { Value = 3, Name = "محاسب" },
                    new { Value = 4, Name = "مشرف" },
                    new { Value = 5, Name = "مستخدم عادي" }
                };
                ViewBag.UserTypes = new SelectList(userTypes, "Value", "Name");
            }
            catch
            {
                ViewBag.UserTypes = new SelectList(new List<object>(), "Value", "Name");
            }

            return View(branch);
        }

        // POST: Branch/AddUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser(int branchId, string userId, BranchUserType userType)
        {
            try
            {
                await _branchService.AddUserToBranchAsync(branchId, userId, userType);
                TempData["SuccessMessage"] = "تم إضافة المستخدم للفرع بنجاح";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding user to branch");
                TempData["ErrorMessage"] = "حدث خطأ أثناء إضافة المستخدم";
            }

            return RedirectToAction(nameof(ManageUsers), new { id = branchId });
        }

        // POST: Branch/RemoveUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveUser(int branchId, string userId)
        {
            try
            {
                var result = await _branchService.RemoveUserFromBranchAsync(branchId, userId);
                if (result)
                {
                    TempData["SuccessMessage"] = "تم إزالة المستخدم من الفرع بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "لم يتم العثور على المستخدم في هذا الفرع";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing user from branch");
                TempData["ErrorMessage"] = "حدث خطأ أثناء إزالة المستخدم";
            }

            return RedirectToAction(nameof(ManageUsers), new { id = branchId });
        }

        // GET: Branch/Statistics
        public async Task<IActionResult> Statistics()
        {
            var comparison = await _branchService.GetBranchesComparisonAsync();
            return View(comparison);
        }

        // GET: Branch/Transfers
        [RequirePermission(Permissions.TRANSFER_VIEW)]
        public async Task<IActionResult> Transfers()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction(nameof(Index));
            }

            var transfers = await _branchService.GetBranchTransfersAsync(activeBranchId.Value);
            return View(transfers);
        }

        // GET: Branch/CreateTransfer
        [RequirePermission(Permissions.TRANSFER_CREATE)]
        public async Task<IActionResult> CreateTransfer()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction(nameof(Index));
            }

            // Get all branches except current one
            try
            {
                var branches = await _branchService.GetAllBranchesAsync();
                var otherBranches = branches.Where(b => b.Id != activeBranchId.Value && b.IsActive);
                ViewBag.ToBranches = new SelectList(otherBranches, "Id", "Name");
            }
            catch
            {
                ViewBag.ToBranches = new SelectList(new List<Branch>(), "Id", "Name");
            }

            // Get products from current branch
            try
            {
                var products = await _context.Products
                    .Where(p => p.BranchId == activeBranchId.Value && p.Quantity > 0)
                    .ToListAsync();
                ViewBag.Products = new SelectList(products, "Id", "Name");
            }
            catch
            {
                ViewBag.Products = new SelectList(new List<Product>(), "Id", "Name");
            }

            return View();
        }

        // POST: Branch/CreateTransfer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTransfer(BranchTransfer transfer)
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction(nameof(Index));
            }

            transfer.FromBranchId = activeBranchId.Value;
            transfer.ExecutedBy = _userManager.GetUserId(User);
            transfer.CreatedByUserId = _userManager.GetUserId(User);

            if (ModelState.IsValid)
            {
                try
                {
                    await _branchService.CreateTransferAsync(transfer);
                    TempData["SuccessMessage"] = "تم إنشاء طلب النقل بنجاح";
                    return RedirectToAction(nameof(Transfers));
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating transfer");
                    ModelState.AddModelError("", "حدث خطأ أثناء إنشاء طلب النقل");
                }
            }

            // Reload dropdowns
            try
            {
                var branches = await _branchService.GetAllBranchesAsync();
                var otherBranches = branches.Where(b => b.Id != activeBranchId.Value && b.IsActive);
                ViewBag.ToBranches = new SelectList(otherBranches, "Id", "Name", transfer.ToBranchId);
            }
            catch
            {
                ViewBag.ToBranches = new SelectList(new List<Branch>(), "Id", "Name", transfer.ToBranchId);
            }

            try
            {
                var products = await _context.Products
                    .Where(p => p.BranchId == activeBranchId.Value && p.Quantity > 0)
                    .ToListAsync();
                ViewBag.Products = new SelectList(products, "Id", "Name", transfer.ProductId);
            }
            catch
            {
                ViewBag.Products = new SelectList(new List<Product>(), "Id", "Name", transfer.ProductId);
            }

            return View(transfer);
        }

        // POST: Branch/ConfirmTransfer/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmTransfer(int id)
        {
            try
            {
                var result = await _branchService.ConfirmTransferAsync(id);
                if (result)
                {
                    TempData["SuccessMessage"] = "تم تأكيد طلب النقل بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "لم يتم العثور على طلب النقل أو أنه غير قابل للتأكيد";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming transfer");
                TempData["ErrorMessage"] = "حدث خطأ أثناء تأكيد طلب النقل";
            }

            return RedirectToAction(nameof(Transfers));
        }

        // POST: Branch/ApproveTransfer/5
        [HttpPost]
        [RequirePermission(Permissions.TRANSFER_APPROVE)]
        public async Task<IActionResult> ApproveTransfer(int id)
        {
            try
            {
                var result = await _branchService.ApproveTransferAsync(id);
                if (result)
                {
                    return Json(new { success = true, message = "تم الموافقة على النقل بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "لم يتم العثور على النقل أو أنه غير قابل للموافقة" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving transfer {TransferId}", id);
                return Json(new { success = false, message = "حدث خطأ أثناء الموافقة على النقل" });
            }
        }

        // POST: Branch/RejectTransfer/5
        [HttpPost]
        public async Task<IActionResult> RejectTransfer(int id)
        {
            try
            {
                var result = await _branchService.RejectTransferAsync(id);
                if (result)
                {
                    return Json(new { success = true, message = "تم رفض النقل بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "لم يتم العثور على النقل أو أنه غير قابل للرفض" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting transfer {TransferId}", id);
                return Json(new { success = false, message = "حدث خطأ أثناء رفض النقل" });
            }
        }

        // POST: Branch/CompleteTransfer/5
        [HttpPost]
        public async Task<IActionResult> CompleteTransfer(int id)
        {
            try
            {
                var result = await _branchService.CompleteTransferAsync(id);
                if (result)
                {
                    return Json(new { success = true, message = "تم إكمال النقل بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "لم يتم العثور على النقل أو أنه غير قابل للإكمال" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error completing transfer {TransferId}", id);
                return Json(new { success = false, message = "حدث خطأ أثناء إكمال النقل" });
            }
        }

        // POST: Branch/CancelTransfer/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelTransfer(int id)
        {
            try
            {
                var result = await _branchService.CancelTransferAsync(id);
                if (result)
                {
                    TempData["SuccessMessage"] = "تم إلغاء طلب النقل بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "لم يتم العثور على طلب النقل أو أنه غير قابل للإلغاء";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling transfer");
                TempData["ErrorMessage"] = "حدث خطأ أثناء إلغاء طلب النقل";
            }

            return RedirectToAction(nameof(Transfers));
        }

        // GET: Branch/SelectBranch
        public async Task<IActionResult> SelectBranch()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var userBranches = await _branchService.GetUserBranchesAsync(userId);
            
            if (!userBranches.Any())
            {
                TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى أي فرع";
                return RedirectToAction("Index", "Home");
            }

            if (userBranches.Count() == 1)
            {
                // Auto-select if user has only one branch
                var branch = userBranches.First();
                HttpContext.Session.SetInt32("ActiveBranchId", branch.Id);
                return RedirectToAction("Index", "BranchDashboard");
            }

            return View(userBranches);
        }

        // POST: Branch/SelectBranch
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectBranch(int branchId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                await _branchService.SetUserActiveBranchAsync(userId, branchId);
                HttpContext.Session.SetInt32("ActiveBranchId", branchId);
                TempData["SuccessMessage"] = "تم تحديد الفرع النشط بنجاح";
                return RedirectToAction("Index", "BranchDashboard");
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(SelectBranch));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error selecting branch");
                TempData["ErrorMessage"] = "حدث خطأ أثناء تحديد الفرع";
                return RedirectToAction(nameof(SelectBranch));
            }
        }

        // API: Get branch statistics
        [HttpGet]
        public async Task<IActionResult> GetBranchStatistics(int branchId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var statistics = await _branchService.GetBranchStatisticsAsync(branchId, fromDate, toDate);
                return Json(new { success = true, data = statistics });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting branch statistics");
                return Json(new { success = false, message = "حدث خطأ أثناء جلب إحصائيات الفرع" });
            }
        }

        // API: Get branches comparison
        [HttpGet]
        public async Task<IActionResult> GetBranchesComparison(DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var comparison = await _branchService.GetBranchesComparisonAsync(fromDate, toDate);
                return Json(new { success = true, data = comparison });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting branches comparison");
                return Json(new { success = false, message = "حدث خطأ أثناء جلب مقارنة الفروع" });
            }
        }

        // POST: Branch/ActivateBranch
        [HttpPost]
        public async Task<IActionResult> ActivateBranch(int id)
        {
            try
            {
                var branch = await _branchService.GetBranchByIdAsync(id);
                if (branch == null)
                {
                    return Json(new { success = false, message = "الفرع غير موجود" });
                }

                branch.IsActive = true;
                branch.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                await _activityService.LogActivityAsync(
                    "ActivateBranch",
                    "Branch",
                    $"تم تفعيل الفرع: {branch.Name} ({branch.Code})",
                    $"BranchId: {branch.Id}",
                    User.Identity?.Name ?? "System",
                    branch.Id
                );

                return Json(new { success = true, message = "تم تفعيل الفرع بنجاح" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating branch {BranchId}", id);
                return Json(new { success = false, message = "حدث خطأ أثناء تفعيل الفرع" });
            }
        }

        // POST: Branch/DeactivateBranch
        [HttpPost]
        public async Task<IActionResult> DeactivateBranch(int id)
        {
            try
            {
                var branch = await _branchService.GetBranchByIdAsync(id);
                if (branch == null)
                {
                    return Json(new { success = false, message = "الفرع غير موجود" });
                }

                branch.IsActive = false;
                branch.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                await _activityService.LogActivityAsync(
                    "DeactivateBranch",
                    "Branch",
                    $"تم إلغاء تفعيل الفرع: {branch.Name} ({branch.Code})",
                    $"BranchId: {branch.Id}",
                    User.Identity?.Name ?? "System",
                    branch.Id
                );

                return Json(new { success = true, message = "تم إلغاء تفعيل الفرع بنجاح" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating branch {BranchId}", id);
                return Json(new { success = false, message = "حدث خطأ أثناء إلغاء تفعيل الفرع" });
            }
        }

        // GET: Branch/TransferDetails/5
        public async Task<IActionResult> TransferDetails(int id)
        {
            try
            {
                var transfer = await _branchService.GetTransferByIdAsync(id);
                if (transfer == null)
                {
                    TempData["ErrorMessage"] = "النقل غير موجود";
                    return RedirectToAction("Transfers");
                }

                return View(transfer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting transfer details {TransferId}", id);
                TempData["ErrorMessage"] = "حدث خطأ أثناء جلب تفاصيل النقل";
                return RedirectToAction("Transfers");
            }
        }
    }
}
