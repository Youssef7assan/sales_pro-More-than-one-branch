using System.ComponentModel.DataAnnotations;

namespace PesticideShop.Models.ViewModels
{
    // ViewModel for conversation list
    public class ConversationViewModel
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public bool IsGroup { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public MessageViewModel? LastMessage { get; set; }
        public int UnreadCount { get; set; }
        public List<ConversationParticipantViewModel> Participants { get; set; } = new();
        public string? OtherParticipantName { get; set; }
        public string? OtherParticipantId { get; set; }
    }

    // ViewModel for conversation participants
    public class ConversationParticipantViewModel
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime JoinedAt { get; set; }
        public bool IsMuted { get; set; }
        public bool IsOnline { get; set; }
    }

    // ViewModel for messages
    public class MessageViewModel
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public string SenderId { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string? Body { get; set; }
        public string MessageType { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public DateTime? EditedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        public List<MessageAttachmentViewModel> Attachments { get; set; } = new();
        public List<MessageStatusViewModel> Statuses { get; set; } = new();
        public bool IsDeleted { get; set; }
        public bool IsEdited { get; set; }
        public bool IsFromCurrentUser { get; set; }
        public string StatusDisplay { get; set; } = string.Empty;
    }

    // ViewModel for message attachments
    public class MessageAttachmentViewModel
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public string FileUrl { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string FileSizeFormatted { get; set; } = string.Empty;
        public bool IsImage { get; set; }
        public bool IsAudio { get; set; }
        public bool IsVideo { get; set; }
        public bool IsDocument { get; set; }
    }

    // ViewModel for message statuses
    public class MessageStatusViewModel
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime StatusAt { get; set; }
        public bool IsSent { get; set; }
        public bool IsDelivered { get; set; }
        public bool IsRead { get; set; }
    }

    // DTOs for API requests
    public class CreateConversationRequest
    {
        [StringLength(200)]
        public string? Title { get; set; }
        
        [Required]
        public bool IsGroup { get; set; }
        
        [Required]
        public List<string> ParticipantIds { get; set; } = new();
    }

    public class SendMessageRequest
    {
        [Required]
        public int ConversationId { get; set; }
        
        [StringLength(4000)]
        public string? Body { get; set; }
        
        [Required]
        [StringLength(20)]
        public string MessageType { get; set; } = "text";
        
        public List<IFormFile>? Attachments { get; set; }
    }

    public class UpdateMessageRequest
    {
        [Required]
        public int MessageId { get; set; }
        
        [StringLength(4000)]
        public string? Body { get; set; }
    }

    public class AddParticipantsRequest
    {
        [Required]
        public int ConversationId { get; set; }
        
        [Required]
        public List<string> UserIds { get; set; } = new();
    }

    public class UpdateParticipantRoleRequest
    {
        [Required]
        public int ConversationId { get; set; }
        
        [Required]
        public string UserId { get; set; } = string.Empty;
        
        [Required]
        [StringLength(20)]
        public string Role { get; set; } = string.Empty;
    }

    // User ViewModel
    public class UserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
    }

    // Response DTOs
    public class ChatResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    public class PaginatedResponse<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public bool HasNextPage { get; set; }
        public bool HasPreviousPage { get; set; }
        public string? NextCursor { get; set; }
        public string? PreviousCursor { get; set; }
    }
}
