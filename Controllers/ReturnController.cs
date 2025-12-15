using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Services;
using System.ComponentModel.DataAnnotations;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class ReturnController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly FinancialService _financialService;

        public ReturnController(ApplicationDbContext context, FinancialService financialService)
        {
            _context = context;
            _financialService = financialService;
        }

        private async Task LoadProductsAsync()
        {
            ViewBag.Products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.Quantity > 0)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        // GET: Return
        public async Task<IActionResult> Index()
        {
            var returns = await _context.ReturnTrackings
                .Include(r => r.Product)
                .OrderByDescending(r => r.ReturnDate)
                .ToListAsync();

            return View(returns);
        }

        // GET: Return/Create
        public async Task<IActionResult> Create(string? originalInvoiceNumber = null)
        {
            ViewBag.OriginalInvoiceNumber = originalInvoiceNumber;
            await LoadProductsAsync();

            return View();
        }

        // POST: Return/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReturnRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await LoadProductsAsync();
                    return View(request);
                }

                // Validate original invoice exists
                var originalInvoice = await _context.Invoices
                    .Include(i => i.Items)
                    .ThenInclude(ii => ii.Product)
                    .FirstOrDefaultAsync(i => i.InvoiceNumber == request.OriginalInvoiceNumber);

                if (originalInvoice == null)
                {
                    ModelState.AddModelError("OriginalInvoiceNumber", "الفاتورة الأصلية غير موجودة");
                    await LoadProductsAsync();
                    return View(request);
                }

                // Validate product exists in original invoice
                var originalItem = originalInvoice.Items
                    .FirstOrDefault(i => i.ProductId == request.ProductId);

                if (originalItem == null)
                {
                    ModelState.AddModelError("ProductId", "المنتج المحدد غير موجود في الفاتورة الأصلية");
                    await LoadProductsAsync();
                    return View(request);
                }

                // Check if quantity is available for return
                var previousReturns = await _context.ReturnTrackings
                    .Where(r => r.OriginalInvoiceNumber == request.OriginalInvoiceNumber 
                               && r.ProductId == request.ProductId)
                    .SumAsync(r => r.ReturnedQuantity);

                var availableForReturn = Math.Abs(originalItem.Quantity) - previousReturns;
                if (request.ReturnedQuantity > availableForReturn)
                {
                    ModelState.AddModelError("ReturnedQuantity", 
                        $"الكمية المتاحة للإرجاع: {availableForReturn}");
                    await LoadProductsAsync();
                    return View(request);
                }

                // Get product details
                var product = await _context.Products.FindAsync(request.ProductId);

                if (product == null)
                {
                    ModelState.AddModelError("", "منتج غير صحيح");
                    await LoadProductsAsync();
                    return View(request);
                }

                // Use return invoice number from request (already includes RTN prefix)
                var returnInvoiceNumber = request.ReturnInvoiceNumber;

                // Create return tracking record
                var returnTracking = new ReturnTracking
                {
                    OriginalInvoiceNumber = request.OriginalInvoiceNumber,
                    ReturnInvoiceNumber = returnInvoiceNumber,
                    ProductId = request.ProductId,
                    ReturnedQuantity = request.ReturnedQuantity,
                    ReturnReason = request.ReturnReason,
                    ReturnDate = DateTime.Now,
                    CreatedBy = User.Identity?.Name ?? "Unknown",
                    Notes = request.Notes
                };

                _context.ReturnTrackings.Add(returnTracking);

                // Create return invoice
                var returnInvoice = new Invoice
                {
                    CustomerId = originalInvoice.CustomerId,
                    InvoiceNumber = returnInvoiceNumber,
                    OrderNumber = $"RTN-{originalInvoice.OrderNumber}",
                    OrderOrigin = originalInvoice.OrderOrigin,
                    InvoiceDate = DateTime.Now,
                    Type = InvoiceType.Return,
                    Status = InvoiceStatus.Paid,
                    AmountPaid = 0,
                    TotalAmount = 0,
                    RemainingAmount = 0,
                    OriginalInvoiceNumber = request.OriginalInvoiceNumber,
                    ReturnReason = request.ReturnReason,
                    CashierName = User.Identity?.Name ?? "نظام",
                    CreatedAt = DateTime.Now,
                    Notes = $"إرجاع {request.ReturnedQuantity} من {product.Name}"
                };

                _context.Invoices.Add(returnInvoice);
                await _context.SaveChangesAsync();

                // Calculate the actual price paid by customer (after discount)
                var actualPricePaid = originalItem.UnitPrice - (originalItem.Discount / Math.Abs(originalItem.Quantity));
                
                // Add invoice items (negative quantity for return)
                var returnItem = new InvoiceItem
                {
                    InvoiceId = returnInvoice.Id,
                    ProductId = request.ProductId,
                    Quantity = -request.ReturnedQuantity,
                    UnitPrice = actualPricePaid, // السعر الفعلي الذي دفعه العميل
                    TotalPrice = -actualPricePaid * request.ReturnedQuantity, // السعر الفعلي للإرجاع
                    CreatedAt = DateTime.Now,
                    Notes = "منتج مرتجع"
                };

                _context.InvoiceItems.Add(returnItem);

                // Create CustomerTransaction for return (negative quantity)
                var customerTransaction = new CustomerTransaction
                {
                    CustomerId = originalInvoice.CustomerId,
                    ProductId = request.ProductId,
                    Quantity = -request.ReturnedQuantity, // Negative quantity for return
                    Price = actualPricePaid, // السعر الفعلي الذي دفعه العميل
                    TotalPrice = -actualPricePaid * request.ReturnedQuantity, // السعر الفعلي للإرجاع
                    Discount = 0, // No discount on returns - original discount is not considered a loss
                    ShippingCost = 0,
                    AmountPaid = 0,
                    Date = DateTime.Now,
                    Notes = $"إرجاع {request.ReturnedQuantity} من {product.Name}"
                };

                _context.CustomerTransactions.Add(customerTransaction);

                // Update inventory
                product.Quantity += request.ReturnedQuantity; // Return product to inventory

                await _context.SaveChangesAsync();

                // Log activity
                var activityLog = new ActivityLog
                {
                    Action = "Return Product",
                    Details = $"إرجاع {request.ReturnedQuantity} من {product.Name} للفاتورة {request.OriginalInvoiceNumber}",
                    UserId = User.Identity?.Name ?? "Unknown",
                    Timestamp = DateTime.Now
                };
                _context.ActivityLogs.Add(activityLog);
                await _context.SaveChangesAsync();

                // Update financial statistics and daily inventory
                await _financialService.UpdateFinancialsAfterReturnAsync(returnTracking);

                TempData["SuccessMessage"] = "تم الإرجاع بنجاح وتحديث الإحصائيات";
                return RedirectToAction("Details", "Invoice", new { id = returnInvoice.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
                await LoadProductsAsync();
                return View(request);
            }
        }

        // GET: Return/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var returnTracking = await _context.ReturnTrackings
                .Include(r => r.Product)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (returnTracking == null)
            {
                return NotFound();
            }

            return View(returnTracking);
        }

        // API: Get invoice items for validation
        [HttpGet]
        public async Task<IActionResult> GetInvoiceItems(string invoiceNumber)
        {
            try
            {
                var invoice = await _context.Invoices
                    .Include(i => i.Items)
                    .ThenInclude(ii => ii.Product)
                    .FirstOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber);

                if (invoice == null)
                {
                    return Json(new { success = false, message = "الفاتورة غير موجودة" });
                }

                var items = invoice.Items.Select(i => new
                {
                    productId = i.ProductId,
                    productName = i.Product?.Name,
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice,
                    color = i.Color,
                    size = i.Size,
                    canReturn = i.Quantity > 0 // Only positive quantities can be returned
                }).ToList();

                return Json(new { success = true, items });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // DELETE: Delete all returns
        [HttpDelete]
        public async Task<IActionResult> DeleteAll()
        {
            try
            {
                // Get all returns
                var returns = await _context.ReturnTrackings.ToListAsync();

                if (!returns.Any())
                {
                    return Json(new { success = true, message = "لا توجد مرتجعات للحذف" });
                }

                var returnCount = returns.Count;

                // Delete all returns
                _context.ReturnTrackings.RemoveRange(returns);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"تم حذف جميع المرتجعات بنجاح ({returnCount} مرتجع)" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"فشل في حذف المرتجعات: {ex.Message}" });
            }
        }

        // DELETE: Delete single return
        [HttpDelete]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var returnTracking = await _context.ReturnTrackings.FindAsync(id);

                if (returnTracking == null)
                {
                    return Json(new { success = false, message = "المرتجع غير موجود" });
                }

                _context.ReturnTrackings.Remove(returnTracking);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "تم حذف المرتجع بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"فشل في حذف المرتجع: {ex.Message}" });
            }
        }
    }

    // Return request model
    public class ReturnRequest
    {
        [Required(ErrorMessage = "رقم الفاتورة الأصلية مطلوب")]
        public string OriginalInvoiceNumber { get; set; } = "";

        [Required(ErrorMessage = "رقم فاتورة الإرجاع مطلوب")]
        public string ReturnInvoiceNumber { get; set; } = "";

        [Required(ErrorMessage = "المنتج مطلوب")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "الكمية مطلوبة")]
        [Range(1, int.MaxValue, ErrorMessage = "الكمية يجب أن تكون أكبر من صفر")]
        public int ReturnedQuantity { get; set; }

        public string? ReturnReason { get; set; }
        public string? Notes { get; set; }
    }
}
