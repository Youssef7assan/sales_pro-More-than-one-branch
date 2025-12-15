using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using System.Linq.Expressions;

namespace PesticideShop.Services
{
    public class BranchService : IBranchService
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityService _activityService;
        private readonly ILogger<BranchService> _logger;

        public BranchService(ApplicationDbContext context, IActivityService activityService, ILogger<BranchService> logger)
        {
            _context = context;
            _activityService = activityService;
            _logger = logger;
        }

        #region Branch CRUD Operations

        public async Task<IEnumerable<Branch>> GetAllBranchesAsync()
        {
            return await _context.Branches
                .Include(b => b.Manager)
                .Include(b => b.BranchUsers)
                .ThenInclude(bu => bu.User)
                .Include(b => b.Products)
                .Include(b => b.Customers)
                .Include(b => b.Invoices)
                .OrderBy(b => b.Name)
                .ToListAsync();
        }

        public async Task<Branch?> GetBranchByIdAsync(int id)
        {
            return await _context.Branches
                .Include(b => b.Manager)
                .Include(b => b.BranchUsers)
                .ThenInclude(bu => bu.User)
                .Include(b => b.Products)
                .Include(b => b.Customers)
                .Include(b => b.Invoices)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<Branch?> GetBranchByCodeAsync(string code)
        {
            return await _context.Branches
                .Include(b => b.Manager)
                .FirstOrDefaultAsync(b => b.Code == code);
        }

        public async Task<Branch> CreateBranchAsync(Branch branch)
        {
            // Check if code already exists
            var existingBranch = await GetBranchByCodeAsync(branch.Code);
            if (existingBranch != null)
            {
                throw new InvalidOperationException($"كود الفرع '{branch.Code}' موجود بالفعل");
            }

            branch.CreatedAt = DateTime.Now;
            _context.Branches.Add(branch);
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "CreateBranch",
                $"تم إنشاء فرع جديد: {branch.Name} ({branch.Code})",
                $"BranchId: {branch.Id}",
                "BranchManagement"
            );

            return branch;
        }

        public async Task<Branch> UpdateBranchAsync(Branch branch)
        {
            var existingBranch = await GetBranchByIdAsync(branch.Id);
            if (existingBranch == null)
            {
                throw new InvalidOperationException("الفرع غير موجود");
            }

            // Check if code already exists for another branch
            var branchWithSameCode = await GetBranchByCodeAsync(branch.Code);
            if (branchWithSameCode != null && branchWithSameCode.Id != branch.Id)
            {
                throw new InvalidOperationException($"كود الفرع '{branch.Code}' موجود بالفعل");
            }

            existingBranch.Name = branch.Name;
            existingBranch.Code = branch.Code;
            existingBranch.Address = branch.Address;
            existingBranch.City = branch.City;
            existingBranch.Phone = branch.Phone;
            existingBranch.ManagerUserId = branch.ManagerUserId;
            existingBranch.IsActive = branch.IsActive;
            existingBranch.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "UpdateBranch",
                $"تم تحديث فرع: {branch.Name} ({branch.Code})",
                $"BranchId: {branch.Id}",
                "BranchManagement"
            );

            return existingBranch;
        }

        public async Task<bool> DeleteBranchAsync(int id)
        {
            var branch = await GetBranchByIdAsync(id);
            if (branch == null)
            {
                return false;
            }

            // Check if branch has any data
            var hasProducts = await _context.Products.AnyAsync(p => p.BranchId == id);
            var hasCustomers = await _context.Customers.AnyAsync(c => c.BranchId == id);
            var hasInvoices = await _context.Invoices.AnyAsync(i => i.BranchId == id);

            if (hasProducts || hasCustomers || hasInvoices)
            {
                throw new InvalidOperationException("لا يمكن حذف الفرع لأنه يحتوي على بيانات مرتبطة");
            }

            _context.Branches.Remove(branch);
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "DeleteBranch",
                $"تم حذف فرع: {branch.Name} ({branch.Code})",
                $"BranchId: {id}",
                "BranchManagement"
            );

            return true;
        }

        public async Task<bool> ActivateBranchAsync(int id)
        {
            var branch = await GetBranchByIdAsync(id);
            if (branch == null)
            {
                return false;
            }

            branch.IsActive = true;
            branch.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "ActivateBranch",
                $"تم تفعيل فرع: {branch.Name} ({branch.Code})",
                $"BranchId: {id}",
                "BranchManagement"
            );

            return true;
        }

        public async Task<bool> DeactivateBranchAsync(int id)
        {
            var branch = await GetBranchByIdAsync(id);
            if (branch == null)
            {
                return false;
            }

            branch.IsActive = false;
            branch.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "DeactivateBranch",
                $"تم إلغاء تفعيل فرع: {branch.Name} ({branch.Code})",
                $"BranchId: {id}",
                "BranchManagement"
            );

            return true;
        }

        #endregion

        #region Branch User Management

        public async Task<IEnumerable<BranchUser>> GetBranchUsersAsync(int branchId)
        {
            try
            {
                return await _context.BranchUsers
                    .Include(bu => bu.User)
                    .Include(bu => bu.Branch)
                    .Where(bu => bu.BranchId == branchId && bu.IsActive)
                    .OrderBy(bu => bu.UserType)
                    .ToListAsync();
            }
            catch
            {
                return new List<BranchUser>();
            }
        }

        public async Task<BranchUser?> GetBranchUserAsync(int branchId, string userId)
        {
            return await _context.BranchUsers
                .Include(bu => bu.User)
                .Include(bu => bu.Branch)
                .FirstOrDefaultAsync(bu => bu.BranchId == branchId && bu.UserId == userId);
        }

        public async Task<BranchUser> AddUserToBranchAsync(int branchId, string userId, BranchUserType userType)
        {
            // Check if user is already in this branch
            var existingBranchUser = await _context.BranchUsers
                .FirstOrDefaultAsync(bu => bu.BranchId == branchId && bu.UserId == userId);

            if (existingBranchUser != null)
            {
                if (existingBranchUser.IsActive)
                {
                    throw new InvalidOperationException("المستخدم موجود بالفعل في هذا الفرع");
                }
                else
                {
                    // Reactivate existing user
                    existingBranchUser.IsActive = true;
                    existingBranchUser.UserType = userType;
                    existingBranchUser.CreatedAt = DateTime.Now;
                    await _context.SaveChangesAsync();
                    return existingBranchUser;
                }
            }

            var branchUser = new BranchUser
            {
                BranchId = branchId,
                UserId = userId,
                UserType = userType,
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            _context.BranchUsers.Add(branchUser);
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "AddUserToBranch",
                $"تم إضافة مستخدم لفرع: {branchId}",
                $"UserId: {userId}, UserType: {userType}",
                "BranchManagement"
            );

            return branchUser;
        }

        public async Task<bool> RemoveUserFromBranchAsync(int branchId, string userId)
        {
            var branchUser = await _context.BranchUsers
                .FirstOrDefaultAsync(bu => bu.BranchId == branchId && bu.UserId == userId);

            if (branchUser == null)
            {
                return false;
            }

            branchUser.IsActive = false;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "RemoveUserFromBranch",
                $"تم إزالة مستخدم من فرع: {branchId}",
                $"UserId: {userId}",
                "BranchManagement"
            );

            return true;
        }

        public async Task<bool> UpdateUserBranchRoleAsync(int branchId, string userId, BranchUserType userType)
        {
            var branchUser = await _context.BranchUsers
                .FirstOrDefaultAsync(bu => bu.BranchId == branchId && bu.UserId == userId);

            if (branchUser == null)
            {
                return false;
            }

            branchUser.UserType = userType;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "UpdateUserBranchRole",
                $"تم تحديث صلاحية مستخدم في فرع: {branchId}",
                $"UserId: {userId}, NewUserType: {userType}",
                "BranchManagement"
            );

            return true;
        }

        public async Task<IEnumerable<Branch>> GetUserBranchesAsync(string userId)
        {
            // Fetch one active BranchUser record to check role and permissions
            var branchUser = await _context.BranchUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(bu => bu.UserId == userId && bu.IsActive);

            // If user is SuperAdmin with access to all branches => return all active branches
            if (branchUser != null && branchUser.UserType == BranchUserType.SuperAdmin && branchUser.CanAccessAllBranches)
            {
                return await _context.Branches
                    .Where(b => b.IsActive)
                    .Include(b => b.Products)
                    .Include(b => b.Customers)
                    .Include(b => b.Invoices)
                    .OrderBy(b => b.Name)
                    .ToListAsync();
            }

            // Otherwise, return the main branch + any additional allowed branches
            var query = _context.BranchUsers
                .Include(bu => bu.Branch)
                .Where(bu => bu.UserId == userId && bu.IsActive && bu.Branch.IsActive)
                .Select(bu => bu.Branch);

            var branches = await query.ToListAsync();

            // Reload branches with related collections for accurate counts
            var branchIds = branches.Select(b => b.Id).ToList();
            var branchesWithCounts = await _context.Branches
                .Where(b => branchIds.Contains(b.Id))
                .Include(b => b.Products)
                .Include(b => b.Customers)
                .Include(b => b.Invoices)
                .OrderBy(b => b.Name)
                .ToListAsync();

            // If additional branches are specified, merge them
            if (branchUser != null && !string.IsNullOrWhiteSpace(branchUser.AdditionalBranchIds))
            {
                try
                {
                    var additionalIds = System.Text.Json.JsonSerializer.Deserialize<List<int>>(branchUser.AdditionalBranchIds) ?? new List<int>();
                    if (additionalIds.Count > 0)
                    {
                        var additionalBranches = await _context.Branches
                            .Where(b => b.IsActive && additionalIds.Contains(b.Id))
                            .Include(b => b.Products)
                            .Include(b => b.Customers)
                            .Include(b => b.Invoices)
                            .ToListAsync();
                        // Merge unique
                        var all = branchesWithCounts.Concat(additionalBranches)
                            .GroupBy(b => b.Id)
                            .Select(g => g.First())
                            .OrderBy(b => b.Name)
                            .ToList();
                        return all;
                    }
                }
                catch
                {
                    // Ignore JSON parsing errors and fallback to branches from relation only
                }
            }

            return branchesWithCounts.OrderBy(b => b.Name).ToList();
        }

        public async Task<Branch?> GetUserActiveBranchAsync(string userId)
        {
            // This would typically be stored in session or user preferences
            // For now, we'll return the first active branch for the user
            return await _context.BranchUsers
                .Include(bu => bu.Branch)
                .Where(bu => bu.UserId == userId && bu.IsActive && bu.Branch.IsActive)
                .Select(bu => bu.Branch)
                .FirstOrDefaultAsync();
        }

        #endregion

        #region Branch Context Management

        public async Task SetUserActiveBranchAsync(string userId, int branchId)
        {
            // Check if user has access to this branch
            var hasAccess = await HasUserAccessToBranchAsync(userId, branchId);
            if (!hasAccess)
            {
                throw new UnauthorizedAccessException("ليس لديك صلاحية للوصول إلى هذا الفرع");
            }

            // Store in session or user preferences
            // For now, we'll log this action
            await _activityService.LogActivityAsync(
                userId,
                "SetActiveBranch",
                $"تم تعيين الفرع النشط: {branchId}",
                $"UserId: {userId}",
                "BranchContext"
            );
        }

        public async Task<int?> GetUserActiveBranchIdAsync(string userId)
        {
            // This would typically be retrieved from session or user preferences
            // For now, we'll return the first active branch for the user
            var branch = await GetUserActiveBranchAsync(userId);
            return branch?.Id;
        }

        public async Task<bool> HasUserAccessToBranchAsync(string userId, int branchId)
        {
            var branchUser = await _context.BranchUsers
                .FirstOrDefaultAsync(bu => bu.UserId == userId && bu.IsActive);

            if (branchUser == null)
                return false;

            // SuperAdmin with access to all branches
            if (branchUser.UserType == BranchUserType.SuperAdmin && branchUser.CanAccessAllBranches)
                return true;

            // Check if user has access to this specific branch
            if (branchUser.BranchId == branchId)
                return true;

            // Check additional branches
            if (!string.IsNullOrEmpty(branchUser.AdditionalBranchIds))
            {
                try
                {
                    var additionalIds = System.Text.Json.JsonSerializer.Deserialize<List<int>>(branchUser.AdditionalBranchIds);
                    if (additionalIds != null && additionalIds.Contains(branchId))
                        return true;
                }
                catch
                {
                    // If JSON parsing fails, just check the main branch
                }
            }

            return false;
        }

        #endregion

        #region Branch Statistics

        public async Task<BranchStatistics> GetBranchStatisticsAsync(int branchId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var branch = await GetBranchByIdAsync(branchId);
            if (branch == null)
            {
                throw new InvalidOperationException("الفرع غير موجود");
            }

            var from = fromDate ?? DateTime.Now.AddDays(-30);
            var to = toDate ?? DateTime.Now;

            var statistics = new BranchStatistics
            {
                BranchId = branchId,
                BranchName = branch.Name,
                TotalProducts = await _context.Products.CountAsync(p => p.BranchId == branchId),
                TotalCustomers = await _context.Customers.CountAsync(c => c.BranchId == branchId),
                TotalInvoices = await _context.Invoices.CountAsync(i => i.BranchId == branchId),
                TotalSales = await _context.CustomerTransactions
                    .Where(t => t.Customer.BranchId == branchId && t.Date >= from && t.Date <= to)
                    .SumAsync(t => t.TotalPrice),
                TotalTransactions = await _context.CustomerTransactions
                    .CountAsync(t => t.Customer.BranchId == branchId && t.Date >= from && t.Date <= to),
                LowStockProducts = await _context.Products
                    .CountAsync(p => p.BranchId == branchId && p.Quantity <= 10),
                OutstandingDebts = await _context.CustomerTransactions
                    .Where(t => t.Customer.BranchId == branchId && t.Quantity > 0)
                    .SumAsync(t => t.TotalPrice - t.AmountPaid),
                LastActivity = await _context.ActivityLogs
                    .Where(a => a.BranchId == branchId)
                    .MaxAsync(a => (DateTime?)a.Timestamp) ?? DateTime.MinValue
            };

            // Calculate profit (simplified)
            var transactions = await _context.CustomerTransactions
                .Include(t => t.Product)
                .Where(t => t.Customer.BranchId == branchId && t.Date >= from && t.Date <= to)
                .ToListAsync();

            statistics.TotalProfit = transactions.Sum(t =>
            {
                if (t.Product?.CartonPrice > 0)
                {
                    var profitPerUnit = t.Price - (t.Product.CartonPrice ?? 0);
                    return profitPerUnit * t.Quantity;
                }
                return 0;
            });

            statistics.ProfitMargin = statistics.TotalSales > 0 ? (statistics.TotalProfit / statistics.TotalSales) * 100 : 0;
            statistics.AverageTransactionValue = statistics.TotalTransactions > 0 ? statistics.TotalSales / statistics.TotalTransactions : 0;

            return statistics;
        }

        public async Task<IEnumerable<BranchComparison>> GetBranchesComparisonAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var from = fromDate ?? DateTime.Now.AddDays(-30);
            var to = toDate ?? DateTime.Now;

            var branches = await GetAllBranchesAsync();
            var comparisons = new List<BranchComparison>();

            foreach (var branch in branches.Where(b => b.IsActive))
            {
                var stats = await GetBranchStatisticsAsync(branch.Id, from, to);
                comparisons.Add(new BranchComparison
                {
                    BranchId = branch.Id,
                    BranchName = branch.Name,
                    BranchCode = branch.Code,
                    Sales = stats.TotalSales,
                    Profit = stats.TotalProfit,
                    ProfitMargin = stats.ProfitMargin,
                    Transactions = stats.TotalTransactions,
                    Customers = stats.TotalCustomers,
                    AverageTransactionValue = stats.AverageTransactionValue
                });
            }

            // Rank branches by sales
            var rankedComparisons = comparisons
                .OrderByDescending(c => c.Sales)
                .ToList();

            for (int i = 0; i < rankedComparisons.Count; i++)
            {
                rankedComparisons[i].Rank = i + 1;
                rankedComparisons[i].Performance = GetPerformanceLevel(rankedComparisons[i].Sales, rankedComparisons[i].ProfitMargin);
            }

            return rankedComparisons;
        }

        private string GetPerformanceLevel(decimal sales, decimal profitMargin)
        {
            if (sales > 100000 && profitMargin > 20) return "ممتاز";
            if (sales > 50000 && profitMargin > 15) return "جيد جداً";
            if (sales > 20000 && profitMargin > 10) return "جيد";
            if (sales > 10000 && profitMargin > 5) return "متوسط";
            return "ضعيف";
        }

        #endregion

        #region Branch Transfer Management

        public async Task<BranchTransfer> CreateTransferAsync(BranchTransfer transfer)
        {
            // Validate transfer
            if (transfer.FromBranchId == transfer.ToBranchId)
            {
                throw new InvalidOperationException("لا يمكن نقل المنتج لنفس الفرع");
            }

            var product = await _context.Products.FindAsync(transfer.ProductId);
            if (product == null)
            {
                throw new InvalidOperationException("المنتج غير موجود");
            }

            if (product.Quantity < transfer.Quantity)
            {
                throw new InvalidOperationException("الكمية المطلوبة غير متوفرة");
            }

            transfer.TransferDate = DateTime.Now;
            transfer.Status = TransferStatus.Pending;
            transfer.CreatedAt = DateTime.Now;

            _context.BranchTransfers.Add(transfer);
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "CreateTransfer",
                $"تم إنشاء طلب نقل: {transfer.Quantity} من {transfer.FromBranchId} إلى {transfer.ToBranchId}",
                $"ProductId: {transfer.ProductId}, TransferId: {transfer.Id}",
                "BranchTransfer"
            );

            return transfer;
        }

        public async Task<IEnumerable<BranchTransfer>> GetBranchTransfersAsync(int branchId)
        {
            return await _context.BranchTransfers
                .Include(bt => bt.FromBranch)
                .Include(bt => bt.ToBranch)
                .Include(bt => bt.Product)
                .Where(bt => bt.FromBranchId == branchId || bt.ToBranchId == branchId)
                .OrderByDescending(bt => bt.TransferDate)
                .ToListAsync();
        }

        public async Task<bool> ApproveTransferAsync(int transferId)
        {
            var transfer = await _context.BranchTransfers.FindAsync(transferId);
            if (transfer == null || transfer.Status != TransferStatus.Pending)
            {
                return false;
            }

            transfer.Status = TransferStatus.Approved;
            transfer.ApprovalDate = DateTime.Now;
            transfer.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "ApproveTransfer",
                "BranchTransfer",
                $"تم الموافقة على النقل: {transferId}",
                $"TransferId: {transferId}",
                "System",
                transfer.FromBranchId
            );

            return true;
        }

        public async Task<bool> RejectTransferAsync(int transferId)
        {
            var transfer = await _context.BranchTransfers.FindAsync(transferId);
            if (transfer == null || transfer.Status != TransferStatus.Pending)
            {
                return false;
            }

            transfer.Status = TransferStatus.Rejected;
            transfer.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "RejectTransfer",
                "BranchTransfer",
                $"تم رفض النقل: {transferId}",
                $"TransferId: {transferId}",
                "System",
                transfer.FromBranchId
            );

            return true;
        }

        public async Task<bool> ConfirmTransferAsync(int transferId)
        {
            var transfer = await _context.BranchTransfers.FindAsync(transferId);
            if (transfer == null || transfer.Status != TransferStatus.Pending)
            {
                return false;
            }

            transfer.Status = TransferStatus.Confirmed;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "ConfirmTransfer",
                "BranchTransfer",
                $"تم تأكيد طلب النقل: {transferId}",
                $"TransferId: {transferId}",
                "System",
                transfer.FromBranchId
            );

            return true;
        }

        public async Task<bool> CompleteTransferAsync(int transferId)
        {
            var transfer = await _context.BranchTransfers
                .Include(bt => bt.Product)
                .FirstOrDefaultAsync(bt => bt.Id == transferId);

            if (transfer == null || transfer.Status != TransferStatus.Approved)
            {
                return false;
            }

            // Update product quantities
            var product = transfer.Product;
            if (product.Quantity < transfer.Quantity)
            {
                throw new InvalidOperationException("الكمية المطلوبة غير متوفرة");
            }

            product.Quantity -= transfer.Quantity;

            // Add to destination branch (create new product entry or update existing)
            var destinationProduct = await _context.Products
                .FirstOrDefaultAsync(p => p.Name == product.Name && p.BranchId == transfer.ToBranchId);

            if (destinationProduct != null)
            {
                destinationProduct.Quantity += transfer.Quantity;
            }
            else
            {
                // Create new product entry for destination branch
                var newProduct = new Product
                {
                    Name = product.Name,
                    QRCode = $"{product.QRCode}_{transfer.ToBranchId}",
                    CategoryId = product.CategoryId,
                    BranchId = transfer.ToBranchId,
                    Color = product.Color,
                    Size = product.Size,
                    Quantity = transfer.Quantity,
                    Price = product.Price,
                    CostPrice = product.CostPrice,
                    CartonPrice = product.CartonPrice,
                    DateAdded = DateTime.Now,
                    Notes = $"منقول من فرع {transfer.FromBranchId}"
                };
                _context.Products.Add(newProduct);
            }

            transfer.Status = TransferStatus.Completed;
            transfer.CompletionDate = DateTime.Now;
            transfer.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "CompleteTransfer",
                $"تم إكمال طلب النقل: {transferId}",
                $"TransferId: {transferId}, Quantity: {transfer.Quantity}",
                "BranchTransfer"
            );

            return true;
        }

        public async Task<bool> CancelTransferAsync(int transferId)
        {
            var transfer = await _context.BranchTransfers.FindAsync(transferId);
            if (transfer == null || transfer.Status == TransferStatus.Completed)
            {
                return false;
            }

            transfer.Status = TransferStatus.Cancelled;
            await _context.SaveChangesAsync();

            await _activityService.LogActivityAsync(
                "System",
                "CancelTransfer",
                $"تم إلغاء طلب النقل: {transferId}",
                $"TransferId: {transferId}",
                "BranchTransfer"
            );

            return true;
        }

        #endregion

        #region Branch Data Filtering

        public IQueryable<T> FilterByBranch<T>(IQueryable<T> query, int? branchId) where T : class
        {
            if (branchId == null) return query;

            // Use reflection to check if the entity has BranchId property
            var branchIdProperty = typeof(T).GetProperty("BranchId");
            if (branchIdProperty != null)
            {
                var parameter = Expression.Parameter(typeof(T), "x");
                var property = Expression.Property(parameter, branchIdProperty);
                var constant = Expression.Constant(branchId);
                var equal = Expression.Equal(property, constant);
                var lambda = Expression.Lambda<Func<T, bool>>(equal, parameter);

                return query.Where(lambda);
            }

            return query;
        }

        public async Task<bool> IsDataAccessibleAsync<T>(int dataId, int? branchId) where T : class
        {
            if (branchId == null) return true;

            var branchIdProperty = typeof(T).GetProperty("BranchId");
            if (branchIdProperty == null) return true;

            // This is a simplified check - in a real implementation, you'd need to handle different entity types
            return true; // Placeholder implementation
        }

        public async Task<BranchTransfer?> GetTransferByIdAsync(int transferId)
        {
            return await _context.BranchTransfers
                .Include(bt => bt.FromBranch)
                .Include(bt => bt.ToBranch)
                .Include(bt => bt.Product)
                .Include(bt => bt.CreatedByUser)
                .Include(bt => bt.ApprovedByUser)
                .FirstOrDefaultAsync(bt => bt.Id == transferId);
        }

        #endregion
    }
}
