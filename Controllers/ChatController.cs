using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PesticideShop.Models.ViewModels;
using PesticideShop.Services;
using System.Security.Claims;

namespace PesticideShop.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly IChatService _chatService;
        private readonly ILogger<ChatController> _logger;

        public ChatController(IChatService chatService, ILogger<ChatController> logger)
        {
            _chatService = chatService;
            _logger = logger;
        }

        private string GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        }

        // Main chat page
        public async Task<IActionResult> Index()
        {
            try
            {
                var conversations = await _chatService.GetUserConversationsAsync(GetCurrentUserId());
                return View(conversations.Data ?? new List<ConversationViewModel>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading chat index");
                return View(new List<ConversationViewModel>());
            }
        }

        // Chat conversation page
        public async Task<IActionResult> Conversation(int id)
        {
            try
            {
                var conversation = await _chatService.GetConversationAsync(id, GetCurrentUserId());
                
                if (!conversation.Success || conversation.Data == null)
                {
                    TempData["Error"] = "المحادثة غير موجودة أو ليس لديك صلاحية للوصول إليها";
                    return RedirectToAction("Index");
                }

                return View(conversation.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading conversation");
                TempData["Error"] = "حدث خطأ في تحميل المحادثة";
                return RedirectToAction("Index");
            }
        }

        // Create new conversation
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateConversationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(request);
                }

                var result = await _chatService.CreateConversationAsync(request, GetCurrentUserId());
                
                if (result.Success && result.Data != null)
                {
                    TempData["Success"] = "تم إنشاء المحادثة بنجاح";
                    return RedirectToAction("Conversation", new { id = result.Data.Id });
                }
                
                TempData["Error"] = result.Message;
                return View(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating conversation");
                TempData["Error"] = "حدث خطأ في إنشاء المحادثة";
                return View(request);
            }
        }

        // Get messages for a conversation (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetMessages(int conversationId, int pageNumber = 1, int pageSize = 50, string? cursor = null)
        {
            try
            {
                _logger.LogInformation($"GetMessages called - ConversationId: {conversationId}, UserId: {GetCurrentUserId()}");
                
                var currentUserId = GetCurrentUserId();
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }

                var result = await _chatService.GetMessagesAsync(conversationId, currentUserId, pageNumber, pageSize, cursor);
                
                if (result.Success)
                {
                    _logger.LogInformation($"Messages loaded successfully - Count: {result.Data?.Items?.Count ?? 0}");
                    return Json(new { success = true, data = result.Data });
                }
                
                _logger.LogWarning($"Failed to load messages: {result.Message}");
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting messages for conversation {conversationId}: {ex.Message}");
                return Json(new { success = false, message = $"حدث خطأ في تحميل الرسائل: {ex.Message}" });
            }
        }

        // Send message (AJAX)
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request)
        {
            try
            {
                _logger.LogInformation($"SendMessage called with ConversationId: {request?.ConversationId}, Body: {request?.Body}");
                
                if (request == null)
                {
                    return Json(new { success = false, message = "Request data is null" });
                }

                if (string.IsNullOrEmpty(request.Body) && (request.Attachments == null || !request.Attachments.Any()))
                {
                    return Json(new { success = false, message = "Message body or attachments cannot be empty" });
                }

                var currentUserId = GetCurrentUserId();
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }

                var result = await _chatService.SendMessageAsync(request, currentUserId);
                
                if (result.Success)
                {
                    _logger.LogInformation($"Message sent successfully for conversation {request.ConversationId}");
                    return Json(new { success = true, data = result.Data });
                }
                
                _logger.LogWarning($"Failed to send message: {result.Message}");
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending message for conversation {request?.ConversationId}: {ex.Message}");
                return Json(new { success = false, message = $"حدث خطأ في إرسال الرسالة: {ex.Message}" });
            }
        }

        // Send message with files (AJAX)
        [HttpPost]
        [Route("Chat/SendMessageWithFiles")]
        public async Task<IActionResult> SendMessageWithFiles(int conversationId, string messageType, List<IFormFile> attachments)
        {
            try
            {
                _logger.LogInformation($"SendMessage with files called - ConversationId: {conversationId}, MessageType: {messageType}, Files: {attachments?.Count ?? 0}");
                
                var currentUserId = GetCurrentUserId();
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }

                if (conversationId <= 0)
                {
                    return Json(new { success = false, message = "Invalid conversation ID" });
                }

                if (attachments == null || !attachments.Any())
                {
                    return Json(new { success = false, message = "No files provided" });
                }

                var request = new SendMessageRequest
                {
                    ConversationId = conversationId,
                    Body = messageType == "file" ? "📎 ملف مرفق" : "📷 صورة مرفقة",
                    MessageType = messageType,
                    Attachments = attachments
                };

                var result = await _chatService.SendMessageAsync(request, currentUserId);
                
                if (result.Success)
                {
                    _logger.LogInformation($"Message with files sent successfully for conversation {conversationId}");
                    return Json(new { success = true, data = result.Data });
                }
                
                _logger.LogWarning($"Failed to send message with files: {result.Message}");
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending message with files for conversation {conversationId}: {ex.Message}");
                return Json(new { success = false, message = $"حدث خطأ في إرسال الملفات: {ex.Message}" });
            }
        }

        // Mark message as read (AJAX)
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int messageId)
        {
            try
            {
                var result = await _chatService.MarkAsReadAsync(messageId, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Json(new { success = true });
                }
                
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message as read");
                return Json(new { success = false, message = "حدث خطأ في تحديث حالة الرسالة" });
            }
        }

        // Upload attachments (AJAX)
        [HttpPost]
        public async Task<IActionResult> UploadAttachments(int messageId, List<IFormFile> files)
        {
            try
            {
                var result = await _chatService.UploadAttachmentsAsync(messageId, files, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Json(new { success = true, data = result.Data });
                }
                
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading attachments");
                return Json(new { success = false, message = "حدث خطأ في رفع الملفات" });
            }
        }

        // Get conversation participants (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetParticipants(int conversationId)
        {
            try
            {
                var result = await _chatService.GetConversationParticipantsAsync(conversationId, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Json(new { success = true, data = result.Data });
                }
                
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting participants");
                return Json(new { success = false, message = "حدث خطأ في تحميل المشاركين" });
            }
        }

        // Get online users (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetOnlineUsers(int conversationId)
        {
            try
            {
                var result = await _chatService.GetOnlineUsersAsync(conversationId);
                
                if (result.Success)
                {
                    return Json(new { success = true, data = result.Data });
                }
                
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting online users");
                return Json(new { success = false, message = "حدث خطأ في تحميل المستخدمين المتصلين" });
            }
        }

        // Get unread count (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetUnreadCount(int conversationId)
        {
            try
            {
                var result = await _chatService.GetUnreadCountAsync(conversationId, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Json(new { success = true, count = result.Data });
                }
                
                return Json(new { success = false, count = 0 });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread count");
                return Json(new { success = false, count = 0 });
            }
        }

        // Get all users for conversation creation (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var result = await _chatService.GetAllUsersAsync(GetCurrentUserId());
                
                if (result.Success)
                {
                    return Json(new { success = true, data = result.Data });
                }
                
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users");
                return Json(new { success = false, message = "حدث خطأ في تحميل المستخدمين" });
            }
        }

        // Create conversation via AJAX
        [HttpPost]
        public async Task<IActionResult> CreateConversation([FromBody] CreateConversationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "البيانات المدخلة غير صحيحة" });
                }

                var result = await _chatService.CreateConversationAsync(request, GetCurrentUserId());
                
                if (result.Success && result.Data != null)
                {
                    return Json(new { 
                        success = true, 
                        message = "تم إنشاء المحادثة بنجاح",
                        conversationId = result.Data.Id,
                        redirectUrl = Url.Action("Conversation", new { id = result.Data.Id })
                    });
                }
                
                return Json(new { success = false, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating conversation");
                return Json(new { success = false, message = "حدث خطأ في إنشاء المحادثة" });
            }
        }
    }
}
