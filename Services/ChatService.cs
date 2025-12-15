using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using PesticideShop.Data;
using PesticideShop.Models;
using PesticideShop.Models.ViewModels;
using PesticideShop.Services;

namespace PesticideShop.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatService> _logger;
        private readonly IWebHostEnvironment _environment;

        public ChatService(ApplicationDbContext context, ILogger<ChatService> logger, IWebHostEnvironment environment)
        {
            _context = context;
            _logger = logger;
            _environment = environment;
        }

        public async Task<ChatResponse<ConversationViewModel>> CreateConversationAsync(CreateConversationRequest request, string currentUserId)
        {
            try
            {
                // Add current user to participants
                var allParticipants = new List<string> { currentUserId };
                allParticipants.AddRange(request.ParticipantIds.Where(id => id != currentUserId));

                // For non-group conversations, check if conversation already exists with the same participants
                if (!request.IsGroup && allParticipants.Count == 2)
                {
                    var existingConversation = await _context.Conversations
                        .Include(c => c.Participants)
                        .Where(c => !c.IsGroup && c.Participants.Count == 2)
                        .FirstOrDefaultAsync(c => 
                            c.Participants.Any(p => p.UserId == allParticipants[0]) &&
                            c.Participants.Any(p => p.UserId == allParticipants[1]));

                    if (existingConversation != null)
                    {
                        // Return existing conversation
                        var existingConversationWithDetails = await _context.Conversations
                            .Include(c => c.Participants)
                                .ThenInclude(p => p.User)
                            .Include(c => c.Messages.OrderByDescending(m => m.SentAt).Take(1))
                                .ThenInclude(m => m.Sender)
                            .FirstOrDefaultAsync(c => c.Id == existingConversation.Id);

                        if (existingConversationWithDetails != null)
                        {
                            var existingViewModel = await MapToConversationViewModel(existingConversationWithDetails, currentUserId);
                            return new ChatResponse<ConversationViewModel>
                            {
                                Success = true,
                                Message = "Conversation already exists",
                                Data = existingViewModel
                            };
                        }
                    }
                }

                // Create new conversation
                var conversation = new Conversation
                {
                    Title = request.Title,
                    IsGroup = request.IsGroup,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Conversations.Add(conversation);
                await _context.SaveChangesAsync();

                // Add participants
                foreach (var participantId in allParticipants)
                {
                    var role = participantId == currentUserId ? "owner" : "member";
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

                // Get conversation with participants
                var conversationWithParticipants = await _context.Conversations
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages.OrderByDescending(m => m.SentAt).Take(1))
                    .FirstOrDefaultAsync(c => c.Id == conversation.Id);

                if (conversationWithParticipants == null)
                {
                    return new ChatResponse<ConversationViewModel>
                    {
                        Success = false,
                        Message = "Failed to retrieve created conversation"
                    };
                }

                var conversationViewModel = await MapToConversationViewModel(conversationWithParticipants, currentUserId);

                return new ChatResponse<ConversationViewModel>
                {
                    Success = true,
                    Message = "Conversation created successfully",
                    Data = conversationViewModel
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating conversation");
                return new ChatResponse<ConversationViewModel>
                {
                    Success = false,
                    Message = "Failed to create conversation",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<List<ConversationViewModel>>> GetUserConversationsAsync(string userId)
        {
            try
            {
                var conversations = await _context.Conversations
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages.OrderByDescending(m => m.SentAt).Take(1))
                        .ThenInclude(m => m.Sender)
                    .Where(c => c.Participants.Any(p => p.UserId == userId))
                    .OrderByDescending(c => c.Messages.Any() ? c.Messages.Max(m => m.SentAt) : c.CreatedAt)
                    .ToListAsync();

                // Remove duplicate conversations for the same participants
                var uniqueConversations = new List<Conversation>();
                var processedPairs = new HashSet<string>();

                foreach (var conversation in conversations)
                {
                    if (conversation.IsGroup)
                    {
                        // For group conversations, keep all
                        uniqueConversations.Add(conversation);
                    }
                    else
                    {
                        // For 1-on-1 conversations, check for duplicates
                        var participants = conversation.Participants.Select(p => p.UserId).OrderBy(id => id).ToList();
                        var pairKey = string.Join(",", participants);

                        if (!processedPairs.Contains(pairKey))
                        {
                            processedPairs.Add(pairKey);
                            uniqueConversations.Add(conversation);
                        }
                        else
                        {
                            // This is a duplicate, we can optionally delete it or just skip it
                            _logger.LogInformation($"Skipping duplicate conversation {conversation.Id} for participants: {pairKey}");
                        }
                    }
                }

                var conversationViewModels = new List<ConversationViewModel>();
                foreach (var conversation in uniqueConversations)
                {
                    var viewModel = await MapToConversationViewModel(conversation, userId);
                    conversationViewModels.Add(viewModel);
                }

                return new ChatResponse<List<ConversationViewModel>>
                {
                    Success = true,
                    Data = conversationViewModels
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user conversations");
                return new ChatResponse<List<ConversationViewModel>>
                {
                    Success = false,
                    Message = "Failed to get conversations",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<ConversationViewModel>> GetConversationAsync(int conversationId, string userId)
        {
            try
            {
                var conversation = await _context.Conversations
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages.OrderByDescending(m => m.SentAt).Take(1))
                        .ThenInclude(m => m.Sender)
                    .FirstOrDefaultAsync(c => c.Id == conversationId && c.Participants.Any(p => p.UserId == userId));

                if (conversation == null)
                {
                    return new ChatResponse<ConversationViewModel>
                    {
                        Success = false,
                        Message = "Conversation not found or access denied"
                    };
                }

                var conversationViewModel = await MapToConversationViewModel(conversation, userId);

                return new ChatResponse<ConversationViewModel>
                {
                    Success = true,
                    Data = conversationViewModel
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting conversation");
                return new ChatResponse<ConversationViewModel>
                {
                    Success = false,
                    Message = "Failed to get conversation",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<MessageViewModel>> SendMessageAsync(SendMessageRequest request, string currentUserId)
        {
            try
            {
                _logger.LogInformation($"SendMessageAsync called - ConversationId: {request?.ConversationId}, UserId: {currentUserId}");

                if (request == null)
                {
                    return new ChatResponse<MessageViewModel>
                    {
                        Success = false,
                        Message = "Request is null"
                    };
                }

                if (string.IsNullOrEmpty(currentUserId))
                {
                    return new ChatResponse<MessageViewModel>
                    {
                        Success = false,
                        Message = "User ID is null or empty"
                    };
                }

                if (string.IsNullOrEmpty(request.Body) && (request.Attachments == null || !request.Attachments.Any()))
                {
                    return new ChatResponse<MessageViewModel>
                    {
                        Success = false,
                        Message = "Message body or attachments cannot be empty"
                    };
                }

                // Check if conversation exists
                var conversationExists = await _context.Conversations
                    .AnyAsync(c => c.Id == request.ConversationId);

                if (!conversationExists)
                {
                    return new ChatResponse<MessageViewModel>
                    {
                        Success = false,
                        Message = "Conversation not found"
                    };
                }

                // Verify user is participant
                var isParticipant = await _context.ConversationParticipants
                    .AnyAsync(cp => cp.ConversationId == request.ConversationId && cp.UserId == currentUserId);

                if (!isParticipant)
                {
                    return new ChatResponse<MessageViewModel>
                    {
                        Success = false,
                        Message = "You are not a participant in this conversation"
                    };
                }

                // Create message
                var message = new Message
                {
                    ConversationId = request.ConversationId,
                    SenderId = currentUserId,
                    Body = request.Body,
                    MessageType = request.MessageType,
                    SentAt = DateTime.UtcNow
                };

                _context.Messages.Add(message);
                await _context.SaveChangesAsync();

                // Create message status for sender
                var senderStatus = new MessageStatus
                {
                    MessageId = message.Id,
                    UserId = currentUserId,
                    Status = "sent",
                    StatusAt = DateTime.UtcNow
                };
                _context.MessageStatuses.Add(senderStatus);

                // Create message statuses for other participants
                var otherParticipants = await _context.ConversationParticipants
                    .Where(cp => cp.ConversationId == request.ConversationId && cp.UserId != currentUserId)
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

                // Handle attachments if any
                if (request.Attachments != null && request.Attachments.Any())
                {
                    await UploadAttachmentsAsync(message.Id, request.Attachments, currentUserId);
                }

                // Get complete message with sender info
                var messageWithSender = await _context.Messages
                    .Include(m => m.Sender)
                    .Include(m => m.Attachments)
                    .Include(m => m.Statuses)
                    .FirstOrDefaultAsync(m => m.Id == message.Id);

                if (messageWithSender == null)
                {
                    return new ChatResponse<MessageViewModel>
                    {
                        Success = false,
                        Message = "Failed to retrieve sent message"
                    };
                }

                var messageViewModel = await MapToMessageViewModel(messageWithSender, currentUserId);

                return new ChatResponse<MessageViewModel>
                {
                    Success = true,
                    Message = "Message sent successfully",
                    Data = messageViewModel
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message");
                return new ChatResponse<MessageViewModel>
                {
                    Success = false,
                    Message = "Failed to send message",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<PaginatedResponse<MessageViewModel>>> GetMessagesAsync(int conversationId, string userId, int pageNumber = 1, int pageSize = 50, string? cursor = null)
        {
            try
            {
                _logger.LogInformation($"GetMessagesAsync called - ConversationId: {conversationId}, UserId: {userId}");

                if (string.IsNullOrEmpty(userId))
                {
                    return new ChatResponse<PaginatedResponse<MessageViewModel>>
                    {
                        Success = false,
                        Message = "User ID is null or empty"
                    };
                }

                // Check if conversation exists
                var conversationExists = await _context.Conversations
                    .AnyAsync(c => c.Id == conversationId);

                if (!conversationExists)
                {
                    return new ChatResponse<PaginatedResponse<MessageViewModel>>
                    {
                        Success = false,
                        Message = "Conversation not found"
                    };
                }

                // Verify user is participant
                var isParticipant = await _context.ConversationParticipants
                    .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId);

                if (!isParticipant)
                {
                    return new ChatResponse<PaginatedResponse<MessageViewModel>>
                    {
                        Success = false,
                        Message = "You are not a participant in this conversation"
                    };
                }

                IQueryable<Message> query = _context.Messages
                    .Include(m => m.Sender)
                    .Include(m => m.Attachments)
                    .Include(m => m.Statuses)
                    .Where(m => m.ConversationId == conversationId && m.DeletedAt == null)
                    .OrderBy(m => m.SentAt);

                // Apply cursor-based pagination if cursor is provided
                if (!string.IsNullOrEmpty(cursor) && DateTime.TryParse(cursor, out var cursorDate))
                {
                    query = query.Where(m => m.SentAt > cursorDate);
                }

                var totalCount = await query.CountAsync();
                _logger.LogInformation($"Total messages count: {totalCount}");
                
                var messages = await query
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                _logger.LogInformation($"Retrieved {messages.Count} messages");

                var messageViewModels = new List<MessageViewModel>();
                foreach (var message in messages)
                {
                    try
                    {
                        var viewModel = await MapToMessageViewModel(message, userId);
                        messageViewModels.Add(viewModel);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error mapping message {message.Id}");
                        // Continue with other messages
                    }
                }

                var hasNextPage = (pageNumber * pageSize) < totalCount;
                var hasPreviousPage = pageNumber > 1;
                var nextCursor = hasNextPage && messages.Any() ? messages.Last().SentAt.ToString("O") : null;
                var previousCursor = hasPreviousPage && messages.Any() ? messages.First().SentAt.ToString("O") : null;

                var response = new PaginatedResponse<MessageViewModel>
                {
                    Items = messageViewModels,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    HasNextPage = hasNextPage,
                    HasPreviousPage = hasPreviousPage,
                    NextCursor = nextCursor,
                    PreviousCursor = previousCursor
                };

                return new ChatResponse<PaginatedResponse<MessageViewModel>>
                {
                    Success = true,
                    Data = response
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting messages");
                return new ChatResponse<PaginatedResponse<MessageViewModel>>
                {
                    Success = false,
                    Message = "Failed to get messages",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<bool>> MarkAsReadAsync(int messageId, string userId)
        {
            try
            {
                var messageStatus = await _context.MessageStatuses
                    .FirstOrDefaultAsync(ms => ms.MessageId == messageId && ms.UserId == userId);

                if (messageStatus != null && messageStatus.Status != "read")
                {
                    messageStatus.Status = "read";
                    messageStatus.StatusAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                return new ChatResponse<bool>
                {
                    Success = true,
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message as read");
                return new ChatResponse<bool>
                {
                    Success = false,
                    Message = "Failed to mark message as read",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<bool>> MarkAsDeliveredAsync(int messageId, string userId)
        {
            try
            {
                var messageStatus = await _context.MessageStatuses
                    .FirstOrDefaultAsync(ms => ms.MessageId == messageId && ms.UserId == userId);

                if (messageStatus != null && messageStatus.Status == "sent")
                {
                    messageStatus.Status = "delivered";
                    messageStatus.StatusAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                return new ChatResponse<bool>
                {
                    Success = true,
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message as delivered");
                return new ChatResponse<bool>
                {
                    Success = false,
                    Message = "Failed to mark message as delivered",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<List<MessageAttachmentViewModel>>> UploadAttachmentsAsync(int messageId, List<IFormFile> files, string currentUserId)
        {
            try
            {
                var message = await _context.Messages
                    .Include(m => m.Conversation)
                    .FirstOrDefaultAsync(m => m.Id == messageId);

                if (message == null)
                {
                    return new ChatResponse<List<MessageAttachmentViewModel>>
                    {
                        Success = false,
                        Message = "Message not found"
                    };
                }

                // Verify user is participant
                var isParticipant = await _context.ConversationParticipants
                    .AnyAsync(cp => cp.ConversationId == message.ConversationId && cp.UserId == currentUserId);

                if (!isParticipant)
                {
                    return new ChatResponse<List<MessageAttachmentViewModel>>
                    {
                        Success = false,
                        Message = "You are not a participant in this conversation"
                    };
                }

                var attachments = new List<MessageAttachmentViewModel>();
                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "chat");
                Directory.CreateDirectory(uploadsPath);

                foreach (var file in files)
                {
                    if (file.Length > 0)
                    {
                        var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                        var filePath = Path.Combine(uploadsPath, fileName);
                        var fileUrl = $"/uploads/chat/{fileName}";

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        var attachment = new MessageAttachment
                        {
                            MessageId = messageId,
                            FileUrl = fileUrl,
                            FileName = file.FileName,
                            FileSize = file.Length,
                            ContentType = file.ContentType
                        };

                        _context.MessageAttachments.Add(attachment);
                        attachments.Add(new MessageAttachmentViewModel
                        {
                            Id = attachment.Id,
                            MessageId = attachment.MessageId,
                            FileUrl = attachment.FileUrl,
                            FileName = attachment.FileName,
                            FileSize = attachment.FileSize,
                            ContentType = attachment.ContentType,
                            FileSizeFormatted = attachment.FileSizeFormatted,
                            IsImage = attachment.IsImage,
                            IsAudio = attachment.IsAudio,
                            IsVideo = attachment.IsVideo,
                            IsDocument = attachment.IsDocument
                        });
                    }
                }

                await _context.SaveChangesAsync();

                return new ChatResponse<List<MessageAttachmentViewModel>>
                {
                    Success = true,
                    Data = attachments
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading attachments");
                return new ChatResponse<List<MessageAttachmentViewModel>>
                {
                    Success = false,
                    Message = "Failed to upload attachments",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<bool>> IsUserParticipantAsync(int conversationId, string userId)
        {
            try
            {
                var isParticipant = await _context.ConversationParticipants
                    .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId);

                return new ChatResponse<bool>
                {
                    Success = true,
                    Data = isParticipant
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking user participation");
                return new ChatResponse<bool>
                {
                    Success = false,
                    Message = "Failed to check user participation",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<List<ConversationParticipantViewModel>>> GetConversationParticipantsAsync(int conversationId, string userId)
        {
            try
            {
                // Verify user is participant
                var isParticipant = await _context.ConversationParticipants
                    .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId);

                if (!isParticipant)
                {
                    return new ChatResponse<List<ConversationParticipantViewModel>>
                    {
                        Success = false,
                        Message = "You are not a participant in this conversation"
                    };
                }

                var participants = await _context.ConversationParticipants
                    .Include(cp => cp.User)
                    .Where(cp => cp.ConversationId == conversationId)
                    .ToListAsync();

                var participantViewModels = participants.Select(p => new ConversationParticipantViewModel
                {
                    Id = p.Id,
                    ConversationId = p.ConversationId,
                    UserId = p.UserId,
                    UserName = GetUserDisplayName(p.User),
                    Role = p.Role,
                    JoinedAt = p.JoinedAt,
                    IsMuted = p.IsMuted,
                    IsOnline = false // TODO: Implement online status check
                }).ToList();

                return new ChatResponse<List<ConversationParticipantViewModel>>
                {
                    Success = true,
                    Data = participantViewModels
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting conversation participants");
                return new ChatResponse<List<ConversationParticipantViewModel>>
                {
                    Success = false,
                    Message = "Failed to get conversation participants",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<int>> GetUnreadCountAsync(int conversationId, string userId)
        {
            try
            {
                var unreadCount = await _context.MessageStatuses
                    .Where(ms => ms.Message.ConversationId == conversationId && 
                                ms.UserId == userId && 
                                ms.Status != "read")
                    .CountAsync();

                return new ChatResponse<int>
                {
                    Success = true,
                    Data = unreadCount
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread count");
                return new ChatResponse<int>
                {
                    Success = false,
                    Message = "Failed to get unread count",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ChatResponse<List<ConversationParticipantViewModel>>> GetOnlineUsersAsync(int conversationId)
        {
            try
            {
                var participants = await _context.ConversationParticipants
                    .Include(cp => cp.User)
                    .Where(cp => cp.ConversationId == conversationId)
                    .ToListAsync();

                var onlineUsers = participants
                    .Where(p => false) // TODO: Implement online status check
                    .Select(p => new ConversationParticipantViewModel
                    {
                        Id = p.Id,
                        ConversationId = p.ConversationId,
                        UserId = p.UserId,
                        UserName = p.User.UserName ?? p.User.Email ?? "Unknown",
                        Role = p.Role,
                        JoinedAt = p.JoinedAt,
                        IsMuted = p.IsMuted,
                        IsOnline = true
                    })
                    .ToList();

                return new ChatResponse<List<ConversationParticipantViewModel>>
                {
                    Success = true,
                    Data = onlineUsers
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting online users");
                return new ChatResponse<List<ConversationParticipantViewModel>>
                {
                    Success = false,
                    Message = "Failed to get online users",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        // Helper methods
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

        private async Task<ConversationViewModel> MapToConversationViewModel(Conversation conversation, string currentUserId)
        {
            var lastMessage = conversation.Messages.FirstOrDefault();
            var unreadCount = await GetUnreadCountAsync(conversation.Id, currentUserId);
            
            var participants = conversation.Participants.Select(p => new ConversationParticipantViewModel
            {
                Id = p.Id,
                ConversationId = p.ConversationId,
                UserId = p.UserId,
                UserName = GetUserDisplayName(p.User),
                Role = p.Role,
                JoinedAt = p.JoinedAt,
                IsMuted = p.IsMuted,
                IsOnline = false // TODO: Implement online status check
            }).ToList();

            var otherParticipant = participants.FirstOrDefault(p => p.UserId != currentUserId);

            return new ConversationViewModel
            {
                Id = conversation.Id,
                Title = conversation.Title,
                IsGroup = conversation.IsGroup,
                CreatedBy = conversation.CreatedBy,
                CreatedAt = conversation.CreatedAt,
                LastMessage = lastMessage != null ? await MapToMessageViewModel(lastMessage, currentUserId) : null,
                UnreadCount = unreadCount.Data,
                Participants = participants,
                OtherParticipantName = otherParticipant?.UserName,
                OtherParticipantId = otherParticipant?.UserId
            };
        }

        private async Task<MessageViewModel> MapToMessageViewModel(Message message, string currentUserId)
        {
            try
            {
                var attachments = message.Attachments?.Select(a => new MessageAttachmentViewModel
                {
                    Id = a.Id,
                    MessageId = a.MessageId,
                    FileUrl = a.FileUrl,
                    FileName = a.FileName,
                    FileSize = a.FileSize,
                    ContentType = a.ContentType,
                    FileSizeFormatted = a.FileSizeFormatted,
                    IsImage = a.IsImage,
                    IsAudio = a.IsAudio,
                    IsVideo = a.IsVideo,
                    IsDocument = a.IsDocument
                }).ToList() ?? new List<MessageAttachmentViewModel>();

                var statuses = message.Statuses?.Select(s => new MessageStatusViewModel
                {
                    Id = s.Id,
                    MessageId = s.MessageId,
                    UserId = s.UserId,
                    UserName = s.User?.UserName ?? s.User?.Email ?? "Unknown",
                    Status = s.Status,
                    StatusAt = s.StatusAt,
                    IsSent = s.IsSent,
                    IsDelivered = s.IsDelivered,
                    IsRead = s.IsRead
                }).ToList() ?? new List<MessageStatusViewModel>();

                var userStatus = statuses.FirstOrDefault(s => s.UserId == currentUserId);
                var statusDisplay = userStatus?.Status switch
                {
                    "sent" => "✓",
                    "delivered" => "✓✓",
                    "read" => "✓✓",
                    _ => ""
                };

                return new MessageViewModel
                {
                    Id = message.Id,
                    ConversationId = message.ConversationId,
                    SenderId = message.SenderId,
                    SenderName = message.Sender != null ? GetUserDisplayName(message.Sender) : "مستخدم غير معروف",
                    Body = message.Body,
                    MessageType = message.MessageType,
                    SentAt = message.SentAt,
                    EditedAt = message.EditedAt,
                    DeletedAt = message.DeletedAt,
                    Attachments = attachments,
                    Statuses = statuses,
                    IsDeleted = message.IsDeleted,
                    IsEdited = message.IsEdited,
                    IsFromCurrentUser = message.SenderId == currentUserId,
                    StatusDisplay = statusDisplay
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error mapping message {message.Id} to view model");
                throw;
            }
        }

        // Additional methods for completeness (implement as needed)
        public async Task<ChatResponse<bool>> AddParticipantsAsync(AddParticipantsRequest request, string currentUserId)
        {
            // Implementation for adding participants
            return new ChatResponse<bool> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<bool>> RemoveParticipantAsync(int conversationId, string userIdToRemove, string currentUserId)
        {
            // Implementation for removing participants
            return new ChatResponse<bool> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<bool>> UpdateParticipantRoleAsync(UpdateParticipantRoleRequest request, string currentUserId)
        {
            // Implementation for updating participant role
            return new ChatResponse<bool> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<bool>> LeaveConversationAsync(int conversationId, string userId)
        {
            // Implementation for leaving conversation
            return new ChatResponse<bool> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<MessageViewModel>> UpdateMessageAsync(UpdateMessageRequest request, string currentUserId)
        {
            // Implementation for updating message
            return new ChatResponse<MessageViewModel> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<bool>> DeleteMessageAsync(int messageId, string currentUserId)
        {
            // Implementation for deleting message
            return new ChatResponse<bool> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<List<MessageStatusViewModel>>> GetMessageStatusesAsync(int messageId, string userId)
        {
            // Implementation for getting message statuses
            return new ChatResponse<List<MessageStatusViewModel>> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<bool>> DeleteAttachmentAsync(int attachmentId, string currentUserId)
        {
            // Implementation for deleting attachment
            return new ChatResponse<bool> { Success = false, Message = "Not implemented" };
        }

        public async Task<ChatResponse<List<Models.ViewModels.UserViewModel>>> GetAllUsersAsync(string currentUserId)
        {
            try
            {
                var users = await _context.Users
                    .Where(u => u.Id != currentUserId) // Exclude current user
                    .ToListAsync();

                var userViewModels = users.Select(u => new Models.ViewModels.UserViewModel
                {
                    Id = u.Id,
                    UserName = u.UserName ?? "",
                    Email = u.Email ?? "",
                    DisplayName = GetUserDisplayName(u),
                    IsOnline = false // TODO: Implement online status check
                })
                .OrderBy(u => u.DisplayName)
                .ToList();

                return new ChatResponse<List<Models.ViewModels.UserViewModel>>
                {
                    Success = true,
                    Data = userViewModels
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                return new ChatResponse<List<Models.ViewModels.UserViewModel>>
                {
                    Success = false,
                    Message = "Failed to get users",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}
