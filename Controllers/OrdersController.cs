using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Orders
        public async Task<IActionResult> Index()
        {
            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");

            // Get invoices for current branch as "orders"
            var ordersQuery = _context.Invoices
                .Include(i => i.Customer)
                .Include(i => i.Items)
                .ThenInclude(item => item.Product)
                .ThenInclude(p => p.Category)
                .OrderByDescending(i => i.InvoiceDate)
                .AsQueryable();

            if (activeBranchId.HasValue)
            {
                ordersQuery = ordersQuery.Where(i => i.BranchId == activeBranchId.Value);
            }

            var orders = await ordersQuery.ToListAsync();

            return View(orders);
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var activeBranchId = HttpContext.Session.GetInt32("ActiveBranchId");

            var order = await _context.Invoices
                .Include(i => i.Customer)
                .Include(i => i.Items)
                .ThenInclude(item => item.Product)
                .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (activeBranchId.HasValue && order.BranchId != activeBranchId.Value)
            {
                return Forbid();
            }

            return View(order);
        }

        // GET: Orders by Customer
        public async Task<IActionResult> ByCustomer(int? customerId)
        {
            if (customerId == null)
            {
                return RedirectToAction(nameof(Index));
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId);

            if (customer == null)
            {
                return NotFound();
            }

            // Get all invoices for this customer
            var customerOrders = await _context.Invoices
                .Include(i => i.Items)
                .ThenInclude(item => item.Product)
                .ThenInclude(p => p.Category)
                .Where(i => i.CustomerId == customerId)
                .OrderByDescending(i => i.InvoiceDate)
                .ToListAsync();

            ViewData["Customer"] = customer;
            return View("ByCustomer", customerOrders);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var order = await _context.Invoices
                    .Include(i => i.Items)
                    .FirstOrDefaultAsync(i => i.Id == id);

                if (order == null)
                {
                    TempData["ErrorMessage"] = "الأوردر غير موجود";
                    return RedirectToAction(nameof(Index));
                }

                // حذف جميع العناصر المرتبطة بالأوردر
                if (order.Items != null && order.Items.Any())
                {
                    _context.InvoiceItems.RemoveRange(order.Items);
                }

                // حذف الأوردر
                _context.Invoices.Remove(order);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"تم حذف الأوردر رقم {order.OrderNumber} بنجاح";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء حذف الأوردر";
                // يمكن إضافة logging هنا
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Orders/DeleteAll
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAll()
        {
            try
            {
                // حذف جميع عناصر الفواتير أولاً
                var allInvoiceItems = await _context.InvoiceItems.ToListAsync();
                _context.InvoiceItems.RemoveRange(allInvoiceItems);

                // حذف جميع الفواتير
                var allInvoices = await _context.Invoices.ToListAsync();
                _context.Invoices.RemoveRange(allInvoices);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "تم حذف جميع الأوردرات بنجاح";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء حذف جميع الأوردرات";
                // يمكن إضافة logging هنا
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
