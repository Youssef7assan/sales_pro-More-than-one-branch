using PesticideShop.Models.ViewModels;

namespace PesticideShop.Services
{
    public interface IChatService
    {
        // Conversation methods
        Task<ChatResponse<ConversationViewModel>> CreateConversationAsync(CreateConversationRequest request, string currentUserId);
        Task<ChatResponse<List<ConversationViewModel>>> GetUserConversationsAsync(string userId);
        Task<ChatResponse<ConversationViewModel>> GetConversationAsync(int conversationId, string userId);
        Task<ChatResponse<bool>> AddParticipantsAsync(AddParticipantsRequest request, string currentUserId);
        Task<ChatResponse<bool>> RemoveParticipantAsync(int conversationId, string userIdToRemove, string currentUserId);
        Task<ChatResponse<bool>> UpdateParticipantRoleAsync(UpdateParticipantRoleRequest request, string currentUserId);
        Task<ChatResponse<bool>> LeaveConversationAsync(int conversationId, string userId);

        // Message methods
        Task<ChatResponse<MessageViewModel>> SendMessageAsync(SendMessageRequest request, string currentUserId);
        Task<ChatResponse<PaginatedResponse<MessageViewModel>>> GetMessagesAsync(int conversationId, string userId, int pageNumber = 1, int pageSize = 50, string? cursor = null);
        Task<ChatResponse<MessageViewModel>> UpdateMessageAsync(UpdateMessageRequest request, string currentUserId);
        Task<ChatResponse<bool>> DeleteMessageAsync(int messageId, string currentUserId);

        // Status methods
        Task<ChatResponse<bool>> MarkAsReadAsync(int messageId, string userId);
        Task<ChatResponse<bool>> MarkAsDeliveredAsync(int messageId, string userId);
        Task<ChatResponse<List<MessageStatusViewModel>>> GetMessageStatusesAsync(int messageId, string userId);

        // Attachment methods
        Task<ChatResponse<List<MessageAttachmentViewModel>>> UploadAttachmentsAsync(int messageId, List<IFormFile> files, string currentUserId);
        Task<ChatResponse<bool>> DeleteAttachmentAsync(int attachmentId, string currentUserId);

        // Utility methods
        Task<ChatResponse<bool>> IsUserParticipantAsync(int conversationId, string userId);
        Task<ChatResponse<List<ConversationParticipantViewModel>>> GetConversationParticipantsAsync(int conversationId, string userId);
        Task<ChatResponse<int>> GetUnreadCountAsync(int conversationId, string userId);
        Task<ChatResponse<List<ConversationParticipantViewModel>>> GetOnlineUsersAsync(int conversationId);
        Task<ChatResponse<List<Models.ViewModels.UserViewModel>>> GetAllUsersAsync(string currentUserId);
    }
}
