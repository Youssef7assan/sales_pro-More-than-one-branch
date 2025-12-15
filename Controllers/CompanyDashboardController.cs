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
	public class CompanyDashboardController : Controller
	{
		private readonly ApplicationDbContext _context;
		private readonly IBranchService _branchService;
		private readonly UserManager<IdentityUser> _userManager;
		private readonly ILogger<CompanyDashboardController> _logger;

		public CompanyDashboardController(
			ApplicationDbContext context,
			IBranchService branchService,
			UserManager<IdentityUser> userManager,
			ILogger<CompanyDashboardController> logger)
		{
			_context = context;
			_branchService = branchService;
			_userManager = userManager;
			_logger = logger;
		}

		// GET: CompanyDashboard/Index
		public async Task<IActionResult> Index()
		{
			var userId = _userManager.GetUserId(User);
			if (string.IsNullOrEmpty(userId))
			{
				return RedirectToAction("Login", "Account", new { area = "Identity" });
			}

			// Check if user is SuperAdmin with company access
			var branchUser = await _context.BranchUsers
				.FirstOrDefaultAsync(bu => bu.UserId == userId && bu.IsActive);

			if (branchUser == null || branchUser.UserType != BranchUserType.SuperAdmin)
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى لوحة تحكم الشركة";
				return RedirectToAction("Index", "BranchDashboard");
			}

			// Check if SuperAdmin has access to all branches or multiple branches
			var hasCompanyAccess = branchUser.CanAccessAllBranches || 
				(!string.IsNullOrEmpty(branchUser.AdditionalBranchIds) && 
				 System.Text.Json.JsonSerializer.Deserialize<List<int>>(branchUser.AdditionalBranchIds)?.Count > 0);

			if (!hasCompanyAccess)
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى لوحة تحكم الشركة";
				return RedirectToAction("Index", "BranchDashboard");
			}

			var companyStatistics = await GetCompanyStatisticsAsync();
			ViewData["CompanyStatistics"] = companyStatistics;

			return View();
		}

		// GET: CompanyDashboard/BranchesComparison
		public async Task<IActionResult> BranchesComparison()
		{
			var userId = _userManager.GetUserId(User);
			if (string.IsNullOrEmpty(userId))
			{
				return RedirectToAction("Login", "Account", new { area = "Identity" });
			}

			// Check if user is SuperAdmin
			var userBranches = await _branchService.GetUserBranchesAsync(userId);
			var isSuperAdmin = userBranches.Any(b =>
			{
				var branchUser = _context.BranchUsers
					.FirstOrDefault(bu => bu.BranchId == b.Id && bu.UserId == userId);
				return branchUser?.UserType == BranchUserType.SuperAdmin;
			});

			if (!isSuperAdmin)
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى مقارنة الفروع";
				return RedirectToAction("Index", "BranchDashboard");
			}

			var branchesComparison = await GetBranchesComparisonAsync();
			ViewData["BranchesComparison"] = branchesComparison;

			return View();
		}

		// GET: CompanyDashboard/AllProducts
		public async Task<IActionResult> AllProducts()
		{
			var userId = _userManager.GetUserId(User);
			if (string.IsNullOrEmpty(userId))
			{
				return RedirectToAction("Login", "Account", new { area = "Identity" });
			}

			// Check if user is SuperAdmin
			var userBranches = await _branchService.GetUserBranchesAsync(userId);
			var isSuperAdmin = userBranches.Any(b =>
			{
				var branchUser = _context.BranchUsers
					.FirstOrDefault(bu => bu.BranchId == b.Id && bu.UserId == userId);
				return branchUser?.UserType == BranchUserType.SuperAdmin;
			});

			if (!isSuperAdmin)
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى جميع المنتجات";
				return RedirectToAction("Index", "BranchDashboard");
			}

			var allProducts = await _context.Products
				.Include(p => p.Category)
				.Include(p => p.Branch)
				.OrderBy(p => p.Branch.Name)
				.ThenBy(p => p.Name)
				.ToListAsync();

			return View(allProducts);
		}

		// GET: CompanyDashboard/AllInvoices
		public async Task<IActionResult> AllInvoices()
		{
			var userId = _userManager.GetUserId(User);
			if (string.IsNullOrEmpty(userId))
			{
				return RedirectToAction("Login", "Account", new { area = "Identity" });
			}

			// Check if user is SuperAdmin
			var userBranches = await _branchService.GetUserBranchesAsync(userId);
			var isSuperAdmin = userBranches.Any(b =>
			{
				var branchUser = _context.BranchUsers
					.FirstOrDefault(bu => bu.BranchId == b.Id && bu.UserId == userId);
				return branchUser?.UserType == BranchUserType.SuperAdmin;
			});

			if (!isSuperAdmin)
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى جميع الفواتير";
				return RedirectToAction("Index", "BranchDashboard");
			}

			var allInvoices = await _context.Invoices
				.Include(i => i.Customer)
				.Include(i => i.Branch)
				.OrderByDescending(i => i.InvoiceDate)
				.Take(100)
				.ToListAsync();

			return View(allInvoices);
		}

		// GET: CompanyDashboard/AllCustomers
		public async Task<IActionResult> AllCustomers()
		{
			var userId = _userManager.GetUserId(User);
			if (string.IsNullOrEmpty(userId))
			{
				return RedirectToAction("Login", "Account", new { area = "Identity" });
			}

			// Check if user is SuperAdmin
			var userBranches = await _branchService.GetUserBranchesAsync(userId);
			var isSuperAdmin = userBranches.Any(b =>
			{
				var branchUser = _context.BranchUsers
					.FirstOrDefault(bu => bu.BranchId == b.Id && bu.UserId == userId);
				return branchUser?.UserType == BranchUserType.SuperAdmin;
			});

			if (!isSuperAdmin)
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية للوصول إلى جميع العملاء";
				return RedirectToAction("Index", "BranchDashboard");
			}

			var allCustomers = await _context.Customers
				.Include(c => c.Branch)
				.OrderBy(c => c.Branch.Name)
				.ThenBy(c => c.Name)
				.ToListAsync();

			return View(allCustomers);
		}

		// API: Get company statistics for charts
		[HttpGet]
		public async Task<IActionResult> GetCompanyChartData()
		{
			try
			{
				var userId = _userManager.GetUserId(User);
				if (string.IsNullOrEmpty(userId))
				{
					return Json(new { success = false, message = "غير مصرح" });
				}

				// Check if user is SuperAdmin
				var userBranches = await _branchService.GetUserBranchesAsync(userId);
				var isSuperAdmin = userBranches.Any(b =>
				{
					var branchUser = _context.BranchUsers
						.FirstOrDefault(bu => bu.BranchId == b.Id && bu.UserId == userId);
					return branchUser?.UserType == BranchUserType.SuperAdmin;
				});

				if (!isSuperAdmin)
				{
					return Json(new { success = false, message = "ليس لديك صلاحية" });
				}

				var chartData = await GetCompanyChartDataAsync();
				return Json(new { success = true, data = chartData });
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error getting company chart data");
				return Json(new { success = false, message = "حدث خطأ أثناء جلب بيانات الرسوم البيانية" });
			}
		}

		#region Private Methods

		private async Task<CompanyStatistics> GetCompanyStatisticsAsync()
		{
			var today = DateTime.Today;
			var thisMonth = new DateTime(today.Year, today.Month, 1);
			var lastMonth = thisMonth.AddMonths(-1);

			var statistics = new CompanyStatistics
			{
				TotalBranches = await _context.Branches.CountAsync(b => b.IsActive),
				TotalProducts = await _context.Products.CountAsync(),
				TotalCustomers = await _context.Customers.CountAsync(),
				TotalInvoices = await _context.Invoices.CountAsync(),
				TodaySales = await _context.Invoices
					.Where(i => i.InvoiceDate.Date == today)
					.SumAsync(i => i.TotalAmount),
				ThisMonthSales = await _context.Invoices
					.Where(i => i.InvoiceDate >= thisMonth)
					.SumAsync(i => i.TotalAmount),
				LastMonthSales = await _context.Invoices
					.Where(i => i.InvoiceDate >= lastMonth && i.InvoiceDate < thisMonth)
					.SumAsync(i => i.TotalAmount),
				LowStockProducts = await _context.Products
					.CountAsync(p => p.Quantity <= 10),
				PendingInvoices = await _context.Invoices
					.CountAsync(i => i.Status == InvoiceStatus.Pending),
				TopPerformingBranch = await GetTopPerformingBranchAsync(),
				BranchStatistics = await GetBranchStatisticsListAsync()
			};

			return statistics;
		}

		private async Task<List<CompanyBranchStatistics>> GetBranchStatisticsListAsync()
		{
			var branches = await _context.Branches.Where(b => b.IsActive).ToListAsync();
			var branchStats = new List<CompanyBranchStatistics>();
			var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

			foreach (var branch in branches)
			{
				var stats = new CompanyBranchStatistics
				{
					BranchId = branch.Id,
					BranchName = branch.Name,
					TotalProducts = await _context.Products.CountAsync(p => p.BranchId == branch.Id),
					TotalCustomers = await _context.Customers.CountAsync(c => c.BranchId == branch.Id),
					TotalInvoices = await _context.Invoices.CountAsync(i => i.BranchId == branch.Id),
					ThisMonthSales = await _context.Invoices
						.Where(i => i.BranchId == branch.Id && i.InvoiceDate >= thisMonth)
						.SumAsync(i => i.TotalAmount),
					LowStockProducts = await _context.Products
						.CountAsync(p => p.BranchId == branch.Id && p.Quantity <= 10)
				};
				branchStats.Add(stats);
			}

			return branchStats.OrderByDescending(bs => bs.ThisMonthSales).ToList();
		}

		private async Task<BranchPerformance> GetTopPerformingBranchAsync()
		{
			var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

			var topBranch = await _context.Invoices
				.Include(i => i.Branch)
				.Where(i => i.InvoiceDate >= thisMonth && i.BranchId.HasValue)
				.GroupBy(i => i.BranchId.Value)
				.Select(g => new BranchPerformance
				{
					BranchId = g.Key,
					BranchName = g.First().Branch.Name,
					TotalSales = g.Sum(i => i.TotalAmount),
					InvoiceCount = g.Count()
				})
				.OrderByDescending(bp => bp.TotalSales)
				.FirstOrDefaultAsync();

			return topBranch ?? new BranchPerformance();
		}

		private async Task<List<BranchComparison>> GetBranchesComparisonAsync()
		{
			var branches = await _context.Branches.Where(b => b.IsActive).ToListAsync();
			var comparison = new List<BranchComparison>();

			var today = DateTime.Today;
			var thisMonth = new DateTime(today.Year, today.Month, 1);
			var lastMonth = thisMonth.AddMonths(-1);

			foreach (var branch in branches)
			{
				var branchComparison = new BranchComparison
				{
					BranchId = branch.Id,
					BranchName = branch.Name,
					ThisMonthSales = await _context.Invoices
						.Where(i => i.BranchId == branch.Id && i.InvoiceDate >= thisMonth)
						.SumAsync(i => i.TotalAmount),
					LastMonthSales = await _context.Invoices
						.Where(i => i.BranchId == branch.Id && i.InvoiceDate >= lastMonth && i.InvoiceDate < thisMonth)
						.SumAsync(i => i.TotalAmount),
					TotalProducts = await _context.Products.CountAsync(p => p.BranchId == branch.Id),
					TotalCustomers = await _context.Customers.CountAsync(c => c.BranchId == branch.Id),
					TotalInvoices = await _context.Invoices.CountAsync(i => i.BranchId == branch.Id),
					LowStockProducts = await _context.Products
						.CountAsync(p => p.BranchId == branch.Id && p.Quantity <= 10)
				};

				// Calculate growth percentage
				if (branchComparison.LastMonthSales > 0)
				{
					branchComparison.GrowthPercentage =
						((branchComparison.ThisMonthSales - branchComparison.LastMonthSales) / branchComparison.LastMonthSales) * 100;
				}

				comparison.Add(branchComparison);
			}

			return comparison.OrderByDescending(bc => bc.ThisMonthSales).ToList();
		}

		private async Task<object> GetCompanyChartDataAsync()
		{
			var last30Days = DateTime.Today.AddDays(-30);
			var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

			// Daily sales across all branches
			var dailySales = await _context.Invoices
				.Where(i => i.InvoiceDate >= last30Days)
				.GroupBy(i => i.InvoiceDate.Date)
				.Select(g => new { Date = g.Key, Sales = g.Sum(i => i.TotalAmount) })
				.OrderBy(x => x.Date)
				.ToListAsync();

			// Sales by branch for current month
			var branchSales = await _context.Invoices
				.Include(i => i.Branch)
				.Where(i => i.InvoiceDate >= thisMonth)
				.GroupBy(i => i.BranchId)
				.Select(g => new
				{
					BranchName = g.First().Branch.Name,
					Sales = g.Sum(i => i.TotalAmount)
				})
				.ToListAsync();

			// Product categories across all branches
			var productCategories = await _context.Products
				.Include(p => p.Category)
				.GroupBy(p => p.Category.Name)
				.Select(g => new { Category = g.Key, Count = g.Count() })
				.ToListAsync();

			return new
			{
				DailySales = dailySales,
				BranchSales = branchSales,
				ProductCategories = productCategories
			};
		}

		#endregion
	}

	// Helper classes for company statistics
	public class CompanyStatistics
	{
		public int TotalBranches { get; set; }
		public int TotalProducts { get; set; }
		public int TotalCustomers { get; set; }
		public int TotalInvoices { get; set; }
		public decimal TodaySales { get; set; }
		public decimal ThisMonthSales { get; set; }
		public decimal LastMonthSales { get; set; }
		public int LowStockProducts { get; set; }
		public int PendingInvoices { get; set; }
		public BranchPerformance TopPerformingBranch { get; set; } = new();
		public List<CompanyBranchStatistics> BranchStatistics { get; set; } = new();
	}

	public class CompanyBranchStatistics
	{
		public int BranchId { get; set; }
		public string BranchName { get; set; } = string.Empty;
		public int TotalProducts { get; set; }
		public int TotalCustomers { get; set; }
		public int TotalInvoices { get; set; }
		public decimal ThisMonthSales { get; set; }
		public int LowStockProducts { get; set; }
	}

	public class BranchPerformance
	{
		public int BranchId { get; set; }
		public string BranchName { get; set; } = string.Empty;
		public decimal TotalSales { get; set; }
		public int InvoiceCount { get; set; }
	}

	public class BranchComparison
	{
		public int BranchId { get; set; }
		public string BranchName { get; set; } = string.Empty;
		public decimal ThisMonthSales { get; set; }
		public decimal LastMonthSales { get; set; }
		public decimal GrowthPercentage { get; set; }
		public int TotalProducts { get; set; }
		public int TotalCustomers { get; set; }
		public int TotalInvoices { get; set; }
		public int LowStockProducts { get; set; }
	}
}
