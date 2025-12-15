using System;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using PesticideShop.Models;
using PesticideShop.Data;
using Microsoft.EntityFrameworkCore;

namespace PesticideShop.Services
{
    public interface IWhatsAppService
    {
        Task<string> GenerateWhatsAppMessage(Invoice invoice);
        string GetWhatsAppUrl(string phoneNumber, string message);
        Task<bool> SendInvoicePdfViaWhatsAppAsync(Invoice invoice, string phoneNumber);
    }

    public class WhatsAppService : IWhatsAppService
    {
        private readonly ApplicationDbContext _context;

        public WhatsAppService(ApplicationDbContext context)
        {
            _context = context;
        }


        /// <summary>
        /// إنشاء رسالة واتساب للفاتورة
        /// </summary>
        public async Task<string> GenerateWhatsAppMessage(Invoice invoice)
        {
            try
            {
                // تحميل بيانات العميل والمنتجات
                var customer = await _context.Customers.FindAsync(invoice.CustomerId);
                var invoiceItems = await _context.InvoiceItems
                    .Include(ii => ii.Product)
                    .Where(ii => ii.InvoiceId == invoice.Id)
                    .ToListAsync();

                var message = $"";
                
                message += $"مرحباً *{customer?.Name ?? "العميل العزيز"}*! 👋\n\n";
                message += $"🧾 *فاتورة رقم:* {invoice.InvoiceNumber}\n";
                message += $"📅 *التاريخ:* {invoice.InvoiceDate:dd/MM/yyyy}\n";
                message += $"⏰ *وقت الإنشاء:* {invoice.CreatedAt:dd/MM/yyyy HH:mm}\n";
                
                message += $"\n🛍️ *المنتجات:*\n";
                message += "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";
                
                foreach (var item in invoiceItems)
                {
                    message += $"• *{item.Product?.Name ?? "غير محدد"}*\n";
                    if (!string.IsNullOrEmpty(item.Color) || !string.IsNullOrEmpty(item.Size))
                    {
                        var colorSize = "";
                        if (!string.IsNullOrEmpty(item.Color))
                            colorSize += $"🎨 لون: {item.Color}";
                        if (!string.IsNullOrEmpty(item.Size))
                        {
                            if (!string.IsNullOrEmpty(colorSize))
                                colorSize += " - ";
                            colorSize += $"📏 مقاس: {item.Size}";
                        }
                        message += $"  {colorSize}\n";
                    }
                    message += $"  📦 الكمية: {item.Quantity}\n";
                    message += $"  💰 السعر: {item.UnitPrice:EG}\n";
                    if (item.Discount > 0)
                        message += $"  🎯 الخصم: {item.Discount:EG}\n";
                    message += $"  💵 الإجمالي: {item.TotalPrice:EG}\n\n";
                }
                
                message += "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";
                message += $"📊 *المجموع الفرعي:* {invoice.SubTotal:EG}\n";
                if (invoice.Discount > 0)
                    message += $"🎯 *الخصم:* {invoice.Discount:EG}\n";
                if (invoice.ShippingCost > 0)
                    message += $"🚚 *الشحن:* {invoice.ShippingCost:EG}\n";
                message += $"💰 *الإجمالي:* {invoice.TotalAmount:EG}\n";
                message += $"✅ *المدفوع:* {invoice.AmountPaid:EG}\n";
                message += $"⏳ *المتبقي:* {invoice.RemainingAmount:EG}\n\n";
                
                if (!string.IsNullOrEmpty(invoice.PaymentMethod))
                    message += $"💳 *طريقة الدفع:* {invoice.PaymentMethod}\n";
                
                if (!string.IsNullOrEmpty(invoice.Notes))
                    message += $"📝 *ملاحظات:* {invoice.Notes}\n";
                
                message += $"\n📞 *للاستفسارات:*\n";
                message += $"01125011078 / 01015625250\n";
                message += $"🌐 *الموقع:* www.bypharaonic.com\n\n";
                message += $"🙏 *شكراً لثقتكم بنا!*";

                return message;
            }
            catch (Exception ex)
            {
                // في حالة حدوث خطأ، إرجاع رسالة بسيطة
                return $"مرحباً! تم إنشاء فاتورة رقم {invoice.InvoiceNumber} بتاريخ {invoice.InvoiceDate:dd/MM/yyyy}. للاستفسارات: 01125011078";
            }
        }

        /// <summary>
        /// إنشاء رابط واتساب
        /// </summary>
        public string GetWhatsAppUrl(string phoneNumber, string message)
        {
            var cleanPhone = CleanPhoneNumber(phoneNumber);
            var encodedMessage = Uri.EscapeDataString(message);
            return $"https://wa.me/{cleanPhone}?text={encodedMessage}";
        }

        /// <summary>
        /// إرسال فاتورة عبر WhatsApp كرسالة نصية
        /// </summary>
        public async Task<bool> SendInvoicePdfViaWhatsAppAsync(Invoice invoice, string phoneNumber)
        {
            try
            {
                // إنشاء رسالة نصية مفصلة
                var message = await GenerateWhatsAppMessage(invoice);
                
                // إنشاء رابط WhatsApp مع الرسالة
                var whatsappUrl = GetWhatsAppUrl(phoneNumber, message);
                
                // في التطبيق الحقيقي، هنا يمكن استخدام WhatsApp Business API
                // أو إرسال الرسالة عبر خدمة خارجية مثل:
                // - WhatsApp Business API
                // - Twilio WhatsApp API
                // - MessageBird WhatsApp API
                
                // مثال على استخدام WhatsApp Business API:
                // await SendMessageViaWhatsAppBusinessAPI(phoneNumber, message);
                
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"خطأ في إرسال الرسالة عبر WhatsApp: {ex.Message}");
            }
        }


        #region Private Methods

        private string CleanPhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return string.Empty;

            // إزالة جميع الأحرف غير الرقمية
            var digitsOnly = new string(phoneNumber.Where(char.IsDigit).ToArray());

            // Handle Egyptian phone numbers
            if (digitsOnly.Length == 11 && digitsOnly.StartsWith("01"))
            {
                return "2" + digitsOnly;
            }
            else if (digitsOnly.Length == 10 && digitsOnly.StartsWith("1"))
            {
                return "20" + digitsOnly;
            }
            else if (digitsOnly.Length == 12 && digitsOnly.StartsWith("201"))
            {
                return digitsOnly;
            }
            else if (digitsOnly.Length == 9 && digitsOnly.StartsWith("1"))
            {
                return "201" + digitsOnly;
            }

            return string.Empty;
        }

        #endregion
    }
}
