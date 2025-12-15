using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Models.ViewModels;
using System.Security.Claims;

namespace PesticideShop.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatHub> _logger;
        private static readonly Dictionary<string, string> _userConnections = new();

        public ChatHub(ApplicationDbContext context, ILogger<ChatHub> logger)
        {
            _context = context;
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                _userConnections[userId] = Context.ConnectionId;
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
                
                // Notify other users that this user is online
                await Clients.Others.SendAsync("UserOnline", userId);
                
                _logger.LogInformation($"User {userId} connected with connection {Context.ConnectionId}");
            }
            
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                _userConnections.Remove(userId);
                
                // Notify other users that this user is offline
                await Clients.Others.SendAsync("UserOffline", userId);
                
                _logger.LogInformation($"User {userId} disconnected from connection {Context.ConnectionId}");
            }
            
            await base.OnDisconnectedAsync(exception);
        }

        public async Task JoinConversation(int conversationId)
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            // Verify user is participant in this conversation
            var isParticipant = await _context.ConversationParticipants
                .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId);

            if (isParticipant)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"Conversation_{conversationId}");
                _logger.LogInformation($"User {userId} joined conversation {conversationId}");
            }
        }

        public async Task LeaveConversation(int conversationId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Conversation_{conversationId}");
            var userId = GetUserId();
            _logger.LogInformation($"User {userId} left conversation {conversationId}");
        }

        public async Task SendMessage(int conversationId, string body, string messageType = "text")
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            try
            {
                // Verify user is participant
                var isParticipant = await _context.ConversationParticipants
                    .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId);

                if (!isParticipant)
                {
                    await Clients.Caller.SendAsync("Error", "You are not a participant in this conversation");
                    return;
                }

                // Create message
                var message = new Message
                {
                    ConversationId = conversationId,
                    SenderId = userId,
                    Body = body,
                    MessageType = messageType,
                    SentAt = DateTime.UtcNow
                };

                _context.Messages.Add(message);
                await _context.SaveChangesAsync();

                // Get sender info
                var sender = await _context.Users.FindAsync(userId);
                if (sender == null) return;

                // Get sender display name
                var senderName = GetUserDisplayName(sender);

                // Create message status for sender
                var senderStatus = new MessageStatus
                {
                    MessageId = message.Id,
                    UserId = userId,
                    Status = "sent",
                    StatusAt = DateTime.UtcNow
                };
                _context.MessageStatuses.Add(senderStatus);

                // Create message statuses for other participants
                var otherParticipants = await _context.ConversationParticipants
                    .Where(cp => cp.ConversationId == conversationId && cp.UserId != userId)
                    .Select(cp => cp.UserId)
                    .ToListAsync();

                foreach (var participantId in otherParticipants)
                {
                    var status = new MessageStatus
                    {
                        MessageId = message.Id,
                        UserId = participantId,
                        Status = "delivered",
                        StatusAt = DateTime.UtcNow
                    };
                    _context.MessageStatuses.Add(status);
                }

                await _context.SaveChangesAsync();

                // Create message view model
                var messageViewModel = new MessageViewModel
                {
                    Id = message.Id,
                    ConversationId = message.ConversationId,
                    SenderId = message.SenderId,
                    SenderName = senderName,
                    Body = message.Body,
                    MessageType = message.MessageType,
                    SentAt = message.SentAt,
                    IsFromCurrentUser = true,
                    StatusDisplay = "sent"
                };

                // Send to all participants in the conversation
                await Clients.Group($"Conversation_{conversationId}").SendAsync("ReceiveMessage", messageViewModel);

                _logger.LogInformation($"Message sent by {userId} in conversation {conversationId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending message in conversation {conversationId}");
                await Clients.Caller.SendAsync("Error", "Failed to send message");
            }
        }

        public async Task MarkAsRead(int messageId)
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            try
            {
                var messageStatus = await _context.MessageStatuses
                    .FirstOrDefaultAsync(ms => ms.MessageId == messageId && ms.UserId == userId);

                if (messageStatus != null && messageStatus.Status != "read")
                {
                    messageStatus.Status = "read";
                    messageStatus.StatusAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    // Notify sender that message was read
                    var message = await _context.Messages
                        .Include(m => m.Conversation)
                        .FirstOrDefaultAsync(m => m.Id == messageId);

                    if (message != null)
                    {
                        await Clients.Group($"Conversation_{message.ConversationId}")
                            .SendAsync("MessageRead", messageId, userId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error marking message {messageId} as read");
            }
        }

        public async Task MarkAsDelivered(int messageId)
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            try
            {
                var messageStatus = await _context.MessageStatuses
                    .FirstOrDefaultAsync(ms => ms.MessageId == messageId && ms.UserId == userId);

                if (messageStatus != null && messageStatus.Status == "sent")
                {
                    messageStatus.Status = "delivered";
                    messageStatus.StatusAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    // Notify sender that message was delivered
                    var message = await _context.Messages
                        .Include(m => m.Conversation)
                        .FirstOrDefaultAsync(m => m.Id == messageId);

                    if (message != null)
                    {
                        await Clients.Group($"Conversation_{message.ConversationId}")
                            .SendAsync("MessageDelivered", messageId, userId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error marking message {messageId} as delivered");
            }
        }

        public async Task StartTyping(int conversationId)
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            await Clients.GroupExcept($"Conversation_{conversationId}", Context.ConnectionId)
                .SendAsync("UserTyping", userId, conversationId);
        }

        public async Task StopTyping(int conversationId)
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            await Clients.GroupExcept($"Conversation_{conversationId}", Context.ConnectionId)
                .SendAsync("UserStoppedTyping", userId, conversationId);
        }

        public async Task CreateConversation(string title, bool isGroup, List<string> participantIds)
        {
            var userId = GetUserId();
            if (string.IsNullOrEmpty(userId))
                return;

            try
            {
                // Add current user to participants
                var allParticipants = new List<string> { userId };
                allParticipants.AddRange(participantIds.Where(id => id != userId));

                // Create conversation
                var conversation = new Conversation
                {
                    Title = title,
                    IsGroup = isGroup,
                    CreatedBy = userId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Conversations.Add(conversation);
                await _context.SaveChangesAsync();

                // Add participants
                foreach (var participantId in allParticipants)
                {
                    var role = participantId == userId ? "owner" : "member";
                    var participant = new ConversationParticipant
                    {
                        ConversationId = conversation.Id,
                        UserId = participantId,
                        Role = role,
                        JoinedAt = DateTime.UtcNow
                    };
                    _context.ConversationParticipants.Add(participant);
                }

                await _context.SaveChangesAsync();

                // Notify all participants
                foreach (var participantId in allParticipants)
                {
                    if (_userConnections.ContainsKey(participantId))
                    {
                        await Clients.Client(_userConnections[participantId])
                            .SendAsync("ConversationCreated", conversation.Id);
                    }
                }

                _logger.LogInformation($"Conversation {conversation.Id} created by {userId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating conversation");
                await Clients.Caller.SendAsync("Error", "Failed to create conversation");
            }
        }

        private string? GetUserId()
        {
            return Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private string GetUserDisplayName(IdentityUser user)
        {
            // Try to get a meaningful display name
            if (!string.IsNullOrEmpty(user.UserName))
            {
                return user.UserName;
            }
            
            if (!string.IsNullOrEmpty(user.Email))
            {
                // Extract name from email if possible
                var emailName = user.Email.Split('@')[0];
                return emailName;
            }
            
            return "مستخدم غير معروف";
        }

        public static bool IsUserOnline(string userId)
        {
            return _userConnections.ContainsKey(userId);
        }

        public static string? GetUserConnectionId(string userId)
        {
            return _userConnections.TryGetValue(userId, out var connectionId) ? connectionId : null;
        }
    }
}
