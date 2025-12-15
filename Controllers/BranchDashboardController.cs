using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Services;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class BranchDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBranchService _branchService;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<BranchDashboardController> _logger;

        public BranchDashboardController(
            ApplicationDbContext context,
            IBranchService branchService,
            UserManager<IdentityUser> userManager,
            ILogger<BranchDashboardController> logger)
        {
            _context = context;
            _branchService = branchService;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: BranchDashboard/Index
        public async Task<IActionResult> Index()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var branch = await _branchService.GetBranchByIdAsync(activeBranchId.Value);
            if (branch == null)
            {
                TempData["ErrorMessage"] = "الفرع غير موجود";
                return RedirectToAction("Index", "Branch");
            }

            // Get branch statistics
            var statistics = await GetBranchStatisticsAsync(activeBranchId.Value);
            ViewData["Statistics"] = statistics;
            ViewData["Branch"] = branch;

            return View();
        }

        // GET: BranchDashboard/Products
        public async Task<IActionResult> Products()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var branch = await _branchService.GetBranchByIdAsync(activeBranchId.Value);
            if (branch == null)
            {
                TempData["ErrorMessage"] = "الفرع غير موجود";
                return RedirectToAction("Index", "Branch");
            }

            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.BranchId == activeBranchId.Value)
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewData["Branch"] = branch;
            return View(products);
        }

        // GET: BranchDashboard/Invoices
        public async Task<IActionResult> Invoices()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var branch = await _branchService.GetBranchByIdAsync(activeBranchId.Value);
            if (branch == null)
            {
                TempData["ErrorMessage"] = "الفرع غير موجود";
                return RedirectToAction("Index", "Branch");
            }

            var invoices = await _context.Invoices
                .Include(i => i.Customer)
                .Where(i => i.BranchId == activeBranchId.Value)
                .OrderByDescending(i => i.InvoiceDate)
                .Take(50)
                .ToListAsync();

            ViewData["Branch"] = branch;
            return View(invoices);
        }

        // GET: BranchDashboard/Customers
        public async Task<IActionResult> Customers()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var branch = await _branchService.GetBranchByIdAsync(activeBranchId.Value);
            if (branch == null)
            {
                TempData["ErrorMessage"] = "الفرع غير موجود";
                return RedirectToAction("Index", "Branch");
            }

            var customers = await _context.Customers
                .Where(c => c.BranchId == activeBranchId.Value)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewData["Branch"] = branch;
            return View(customers);
        }

        // GET: BranchDashboard/Statistics
        public async Task<IActionResult> Statistics()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");
            if (activeBranchId == null)
            {
                TempData["ErrorMessage"] = "لم يتم تحديد فرع نشط";
                return RedirectToAction("SelectBranch", "Branch");
            }

            var branch = await _branchService.GetBranchByIdAsync(activeBranchId.Value);
            if (branch == null)
            {
                TempData["ErrorMessage"] = "الفرع غير موجود";
                return RedirectToAction("Index", "Branch");
            }

            var statistics = await GetDetailedBranchStatisticsAsync(activeBranchId.Value);
            ViewData["Statistics"] = statistics;
            ViewData["Branch"] = branch;

            return View();
        }

        // API: Get branch statistics for charts
        [HttpGet]
        public async Task<IActionResult> GetBranchChartData(int? branchId = null)
        {
            try
            {
                var activeBranchId = branchId ?? HttpContext.Session.GetInt32("ActiveBranchId");
                if (activeBranchId == null)
                {
                    return Json(new { success = false, message = "لم يتم تحديد فرع نشط" });
                }

                var chartData = await GetBranchChartDataAsync(activeBranchId.Value);
                return Json(new { success = true, data = chartData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting branch chart data");
                return Json(new { success = false, message = "حدث خطأ أثناء جلب بيانات الرسوم البيانية" });
            }
        }

        #region Private Methods

        private async Task<BranchStatistics> GetBranchStatisticsAsync(int branchId)
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);
            var last30Days = today.AddDays(-30);

            // Get invoice counts for debugging
            var totalInvoices = await _context.Invoices.CountAsync(i => i.BranchId == branchId);
            var todayInvoices = await _context.Invoices.CountAsync(i => i.BranchId == branchId && i.InvoiceDate.Date == today);
            var last30DaysInvoices = await _context.Invoices.CountAsync(i => i.BranchId == branchId && i.InvoiceDate >= last30Days);
            
            _logger.LogInformation($"Branch {branchId} Statistics - Total Invoices: {totalInvoices}, Today: {todayInvoices}, Last 30 Days: {last30DaysInvoices}");

            var statistics = new BranchStatistics
            {
                BranchId = branchId,
                TotalProducts = await _context.Products.CountAsync(p => p.BranchId == branchId),
                TotalCustomers = await _context.Customers.CountAsync(c => c.BranchId == branchId),
                TotalInvoices = totalInvoices,
                TodaySales = await _context.Invoices
                    .Where(i => i.BranchId == branchId && i.InvoiceDate.Date == today)
                    .SumAsync(i => i.TotalAmount),
                ThisMonthSales = await _context.Invoices
                    .Where(i => i.BranchId == branchId && i.InvoiceDate >= thisMonth)
                    .SumAsync(i => i.TotalAmount),
                LastMonthSales = await _context.Invoices
                    .Where(i => i.BranchId == branchId && i.InvoiceDate >= lastMonth && i.InvoiceDate < thisMonth)
                    .SumAsync(i => i.TotalAmount),
                Last30DaysSales = await _context.Invoices
                    .Where(i => i.BranchId == branchId && i.InvoiceDate >= last30Days)
                    .SumAsync(i => i.TotalAmount),
                LowStockProducts = await _context.Products
                    .CountAsync(p => p.BranchId == branchId && p.Quantity <= 10),
                PendingInvoices = await _context.Invoices
                    .CountAsync(i => i.BranchId == branchId && i.Status == InvoiceStatus.Pending)
            };

            _logger.LogInformation($"Branch {branchId} Sales - Today: {statistics.TodaySales}, Last 30 Days: {statistics.Last30DaysSales}, This Month: {statistics.ThisMonthSales}");

            return statistics;
        }

        private async Task<DetailedBranchStatistics> GetDetailedBranchStatisticsAsync(int branchId)
        {
            var today = DateTime.Today;
            var thisWeek = today.AddDays(-7);
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            var statistics = new DetailedBranchStatistics
            {
                BranchId = branchId,
                BasicStats = await GetBranchStatisticsAsync(branchId),
                WeeklySales = await _context.Invoices
                    .Where(i => i.BranchId == branchId && i.InvoiceDate >= thisWeek)
                    .SumAsync(i => i.TotalAmount),
                AverageOrderValue = await _context.Invoices
                    .Where(i => i.BranchId == branchId)
                    .Select(i => (decimal?)i.TotalAmount)
                    .AverageAsync() ?? 0,
                TopProducts = await _context.InvoiceItems
                    .Include(ii => ii.Product)
                    .Where(ii => ii.Invoice.BranchId == branchId)
                    .GroupBy(ii => ii.ProductId)
                    .Select(g => new TopProduct
                    {
                        ProductName = g.Select(x => x.Product != null ? x.Product.Name : "غير محدد").FirstOrDefault() ?? "غير محدد",
                        TotalSold = g.Sum(ii => ii.Quantity),
                        TotalRevenue = g.Sum(ii => ii.Quantity * ii.UnitPrice)
                    })
                    .OrderByDescending(tp => tp.TotalSold)
                    .Take(10)
                    .ToListAsync(),
                RecentInvoices = await _context.Invoices
                    .Include(i => i.Customer)
                    .Where(i => i.BranchId == branchId)
                    .OrderByDescending(i => i.InvoiceDate)
                    .Take(10)
                    .Select(i => new RecentInvoice
                    {
                        Id = i.Id,
                        CustomerName = i.Customer.Name,
                        TotalAmount = i.TotalAmount,
                        InvoiceDate = i.InvoiceDate,
                        Status = i.Status
                    })
                    .ToListAsync()
            };

            return statistics;
        }

        private async Task<object> GetBranchChartDataAsync(int branchId)
        {
            var last30Days = DateTime.Today.AddDays(-30);
            
            var dailySales = await _context.Invoices
                .Where(i => i.BranchId == branchId && i.InvoiceDate >= last30Days)
                .GroupBy(i => i.InvoiceDate.Date)
                .Select(g => new { Date = g.Key, Sales = g.Sum(i => i.TotalAmount) })
                .OrderBy(x => x.Date)
                .ToListAsync();

            var productCategories = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.BranchId == branchId)
                .GroupBy(p => p.Category.Name)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .ToListAsync();

            return new
            {
                DailySales = dailySales,
                ProductCategories = productCategories
            };
        }

        #endregion
    }

    // Helper classes for statistics
    public class BranchStatistics
    {
        public int BranchId { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalInvoices { get; set; }
        public decimal TodaySales { get; set; }
        public decimal ThisMonthSales { get; set; }
        public decimal LastMonthSales { get; set; }
        public decimal Last30DaysSales { get; set; }
        public int LowStockProducts { get; set; }
        public int PendingInvoices { get; set; }
    }

    public class DetailedBranchStatistics
    {
        public int BranchId { get; set; }
        public BranchStatistics BasicStats { get; set; } = new();
        public decimal WeeklySales { get; set; }
        public decimal AverageOrderValue { get; set; }
        public List<TopProduct> TopProducts { get; set; } = new();
        public List<RecentInvoice> RecentInvoices { get; set; } = new();
    }

    public class TopProduct
    {
        public string ProductName { get; set; } = string.Empty;
        public int TotalSold { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RecentInvoice
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public DateTime InvoiceDate { get; set; }
        public InvoiceStatus Status { get; set; }
    }
}
