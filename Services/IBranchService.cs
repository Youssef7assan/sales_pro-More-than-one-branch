using PesticideShop.Models;

namespace PesticideShop.Services
{
    public interface IBranchService
    {
        // Branch CRUD operations
        Task<IEnumerable<Branch>> GetAllBranchesAsync();
        Task<Branch?> GetBranchByIdAsync(int id);
        Task<Branch?> GetBranchByCodeAsync(string code);
        Task<Branch> CreateBranchAsync(Branch branch);
        Task<Branch> UpdateBranchAsync(Branch branch);
        Task<bool> DeleteBranchAsync(int id);
        Task<bool> ActivateBranchAsync(int id);
        Task<bool> DeactivateBranchAsync(int id);

        // Branch User Management
        Task<IEnumerable<BranchUser>> GetBranchUsersAsync(int branchId);
        Task<BranchUser?> GetBranchUserAsync(int branchId, string userId);
        Task<BranchUser> AddUserToBranchAsync(int branchId, string userId, BranchUserType userType);
        Task<bool> RemoveUserFromBranchAsync(int branchId, string userId);
        Task<bool> UpdateUserBranchRoleAsync(int branchId, string userId, BranchUserType userType);
        Task<IEnumerable<Branch>> GetUserBranchesAsync(string userId);
        Task<Branch?> GetUserActiveBranchAsync(string userId);

        // Branch Context Management
        Task SetUserActiveBranchAsync(string userId, int branchId);
        Task<int?> GetUserActiveBranchIdAsync(string userId);
        Task<bool> HasUserAccessToBranchAsync(string userId, int branchId);

        // Branch Statistics
        Task<BranchStatistics> GetBranchStatisticsAsync(int branchId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<BranchComparison>> GetBranchesComparisonAsync(DateTime? fromDate = null, DateTime? toDate = null);

        // Branch Transfer Management
        Task<BranchTransfer> CreateTransferAsync(BranchTransfer transfer);
        Task<IEnumerable<BranchTransfer>> GetBranchTransfersAsync(int branchId);
        Task<bool> ApproveTransferAsync(int transferId);
        Task<bool> RejectTransferAsync(int transferId);
        Task<bool> ConfirmTransferAsync(int transferId);
        Task<bool> CompleteTransferAsync(int transferId);
        Task<bool> CancelTransferAsync(int transferId);
        Task<BranchTransfer?> GetTransferByIdAsync(int transferId);

        // Branch Data Filtering
        IQueryable<T> FilterByBranch<T>(IQueryable<T> query, int? branchId) where T : class;
        Task<bool> IsDataAccessibleAsync<T>(int dataId, int? branchId) where T : class;
    }

    public class BranchStatistics
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int TotalProducts { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalInvoices { get; set; }
        public decimal TotalSales { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal ProfitMargin { get; set; }
        public int TotalTransactions { get; set; }
        public decimal AverageTransactionValue { get; set; }
        public int LowStockProducts { get; set; }
        public decimal OutstandingDebts { get; set; }
        public DateTime LastActivity { get; set; }
        
        // Additional sales statistics
        public decimal TodaySales { get; set; }
        public decimal ThisMonthSales { get; set; }
        public decimal LastMonthSales { get; set; }
        public decimal Last30DaysSales { get; set; }
        public int PendingInvoices { get; set; }
    }

    public class BranchComparison
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string BranchCode { get; set; } = string.Empty;
        public decimal Sales { get; set; }
        public decimal Profit { get; set; }
        public decimal ProfitMargin { get; set; }
        public int Transactions { get; set; }
        public int Customers { get; set; }
        public decimal AverageTransactionValue { get; set; }
        public int Rank { get; set; }
        public string Performance { get; set; } = string.Empty; // "Excellent", "Good", "Average", "Poor"
    }
}
