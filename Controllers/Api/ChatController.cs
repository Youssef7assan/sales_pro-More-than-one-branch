using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PesticideShop.Models.ViewModels;
using PesticideShop.Services;
using System.Security.Claims;

namespace PesticideShop.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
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

        // Conversation endpoints
        [HttpPost("conversations")]
        public async Task<IActionResult> CreateConversation([FromBody] CreateConversationRequest request)
        {
            try
            {
                var result = await _chatService.CreateConversationAsync(request, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating conversation");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpGet("conversations")]
        public async Task<IActionResult> GetConversations()
        {
            try
            {
                var result = await _chatService.GetUserConversationsAsync(GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting conversations");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpGet("conversations/{id}")]
        public async Task<IActionResult> GetConversation(int id)
        {
            try
            {
                var result = await _chatService.GetConversationAsync(id, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting conversation");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpGet("conversations/{id}/participants")]
        public async Task<IActionResult> GetConversationParticipants(int id)
        {
            try
            {
                var result = await _chatService.GetConversationParticipantsAsync(id, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting conversation participants");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpGet("conversations/{id}/online-users")]
        public async Task<IActionResult> GetOnlineUsers(int id)
        {
            try
            {
                var result = await _chatService.GetOnlineUsersAsync(id);
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting online users");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpGet("conversations/{id}/unread-count")]
        public async Task<IActionResult> GetUnreadCount(int id)
        {
            try
            {
                var result = await _chatService.GetUnreadCountAsync(id, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread count");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // Message endpoints
        [HttpGet("conversations/{id}/messages")]
        public async Task<IActionResult> GetMessages(int id, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 50, [FromQuery] string? cursor = null)
        {
            try
            {
                var result = await _chatService.GetMessagesAsync(id, GetCurrentUserId(), pageNumber, pageSize, cursor);
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting messages");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpPost("conversations/{id}/messages")]
        public async Task<IActionResult> SendMessage(int id, [FromBody] SendMessageRequest request)
        {
            try
            {
                request.ConversationId = id;
                var result = await _chatService.SendMessageAsync(request, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpPost("messages/{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            try
            {
                var result = await _chatService.MarkAsReadAsync(id, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message as read");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpPost("messages/{id}/delivered")]
        public async Task<IActionResult> MarkAsDelivered(int id)
        {
            try
            {
                var result = await _chatService.MarkAsDeliveredAsync(id, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message as delivered");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpPost("messages/{id}/attachments")]
        public async Task<IActionResult> UploadAttachments(int id, [FromForm] List<IFormFile> files)
        {
            try
            {
                var result = await _chatService.UploadAttachmentsAsync(id, files, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading attachments");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // Utility endpoints
        [HttpGet("conversations/{id}/is-participant")]
        public async Task<IActionResult> IsParticipant(int id)
        {
            try
            {
                var result = await _chatService.IsUserParticipantAsync(id, GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking participant status");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var result = await _chatService.GetAllUsersAsync(GetCurrentUserId());
                
                if (result.Success)
                {
                    return Ok(result);
                }
                
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users");
                return StatusCode(500, new ChatResponse<object>
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { ex.Message }
                });
            }
        }
    }
}
