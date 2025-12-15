// Chat System JavaScript
class ChatSystem {
    constructor() {
        this.connection = null;
        this.currentConversationId = null;
        this.isTyping = false;
        this.typingTimer = null;
        this.messageQueue = [];
        this.isConnected = false;
    }

    // Initialize SignalR connection
    async initializeSignalR() {
        try {
            this.connection = new signalR.HubConnectionBuilder()
                .withUrl("/chathub")
                .withAutomaticReconnect()
                .build();

            this.setupSignalREvents();
            
            await this.connection.start();
            this.isConnected = true;
            console.log("SignalR connected successfully");
            
            // Process any queued messages
            this.processMessageQueue();
            
        } catch (error) {
            console.error("SignalR connection error:", error);
            this.isConnected = false;
            // Retry connection after 5 seconds
            setTimeout(() => this.initializeSignalR(), 5000);
        }
    }

    // Setup SignalR event handlers
    setupSignalREvents() {
        // Connection events
        this.connection.onclose(() => {
            this.isConnected = false;
            console.log("SignalR connection closed");
        });

        this.connection.onreconnecting(() => {
            console.log("SignalR reconnecting...");
        });

        this.connection.onreconnected(() => {
            this.isConnected = true;
            console.log("SignalR reconnected");
            if (this.currentConversationId) {
                this.joinConversation(this.currentConversationId);
            }
        });

        // Chat events
        this.connection.on("ReceiveMessage", (message) => {
            this.handleNewMessage(message);
        });

        this.connection.on("UserTyping", (userId, conversationId) => {
            this.showTypingIndicator(userId, conversationId);
        });

        this.connection.on("UserStoppedTyping", (userId, conversationId) => {
            this.hideTypingIndicator(userId, conversationId);
        });

        this.connection.on("MessageDelivered", (messageId, userId) => {
            this.updateMessageStatus(messageId, "delivered");
        });

        this.connection.on("MessageRead", (messageId, userId) => {
            this.updateMessageStatus(messageId, "read");
        });

        this.connection.on("UserOnline", (userId) => {
            this.updateUserStatus(userId, true);
        });

        this.connection.on("UserOffline", (userId) => {
            this.updateUserStatus(userId, false);
        });

        this.connection.on("ConversationCreated", (conversationId) => {
            this.handleNewConversation(conversationId);
        });

        this.connection.on("Error", (error) => {
            this.showError(error);
        });
    }

    // Join a conversation
    async joinConversation(conversationId) {
        if (this.isConnected && this.connection) {
            try {
                await this.connection.invoke("JoinConversation", conversationId);
                this.currentConversationId = conversationId;
                console.log(`Joined conversation ${conversationId}`);
            } catch (error) {
                console.error("Error joining conversation:", error);
            }
        }
    }

    // Leave a conversation
    async leaveConversation(conversationId) {
        if (this.isConnected && this.connection) {
            try {
                await this.connection.invoke("LeaveConversation", conversationId);
                if (this.currentConversationId === conversationId) {
                    this.currentConversationId = null;
                }
                console.log(`Left conversation ${conversationId}`);
            } catch (error) {
                console.error("Error leaving conversation:", error);
            }
        }
    }

    // Send a message
    async sendMessage(conversationId, body, messageType = "text", attachments = []) {
        if (this.isConnected && this.connection) {
            try {
                await this.connection.invoke("SendMessage", conversationId, body, messageType);
                console.log("Message sent successfully");
                return true;
            } catch (error) {
                console.error("Error sending message:", error);
                this.showError("فشل في إرسال الرسالة");
                return false;
            }
        } else {
            // Queue message for later sending
            this.messageQueue.push({ conversationId, body, messageType, attachments });
            this.showError("غير متصل بالخادم. سيتم إرسال الرسالة عند إعادة الاتصال.");
            return false;
        }
    }

    // Mark message as read
    async markAsRead(messageId) {
        if (this.isConnected && this.connection) {
            try {
                await this.connection.invoke("MarkAsRead", messageId);
            } catch (error) {
                console.error("Error marking message as read:", error);
            }
        }
    }

    // Mark message as delivered
    async markAsDelivered(messageId) {
        if (this.isConnected && this.connection) {
            try {
                await this.connection.invoke("MarkAsDelivered", messageId);
            } catch (error) {
                console.error("Error marking message as delivered:", error);
            }
        }
    }

    // Start typing indicator
    async startTyping(conversationId) {
        if (this.isConnected && this.connection && !this.isTyping) {
            try {
                await this.connection.invoke("StartTyping", conversationId);
                this.isTyping = true;
            } catch (error) {
                console.error("Error starting typing:", error);
            }
        }
    }

    // Stop typing indicator
    async stopTyping(conversationId) {
        if (this.isConnected && this.connection && this.isTyping) {
            try {
                await this.connection.invoke("StopTyping", conversationId);
                this.isTyping = false;
            } catch (error) {
                console.error("Error stopping typing:", error);
            }
        }
    }

    // Handle new message
    handleNewMessage(message) {
        // Add message to UI
        this.addMessageToUI(message);
        
        // Scroll to bottom
        this.scrollToBottom();
        
        // Mark as read if conversation is active
        if (this.currentConversationId === message.conversationId) {
            this.markAsRead(message.id);
        }
        
        // Play notification sound
        this.playNotificationSound();
        
        // Update conversation list
        this.updateConversationList(message);
    }

    // Add message to UI
    addMessageToUI(message) {
        const messagesList = document.getElementById('messagesList');
        if (!messagesList) return;

        const messageElement = this.createMessageElement(message);
        messagesList.appendChild(messageElement);
    }

    // Create message element
    createMessageElement(message) {
        const messageDiv = document.createElement('div');
        messageDiv.className = `message ${message.isFromCurrentUser ? 'sent' : 'received'}`;
        messageDiv.setAttribute('data-message-id', message.id);

        const messageContent = document.createElement('div');
        messageContent.className = 'message-content';

        // Message text
        if (message.body) {
            const messageText = document.createElement('div');
            messageText.className = 'message-text';
            messageText.innerHTML = this.escapeHtml(message.body);
            messageContent.appendChild(messageText);
        }

        // Attachments
        if (message.attachments && message.attachments.length > 0) {
            message.attachments.forEach(attachment => {
                const attachmentDiv = document.createElement('div');
                attachmentDiv.className = 'message-attachment';
                attachmentDiv.innerHTML = `
                    <i class="fas fa-paperclip"></i> 
                    <a href="${attachment.fileUrl}" target="_blank">${attachment.fileName}</a>
                    <small class="text-muted">(${attachment.fileSizeFormatted})</small>
                `;
                messageContent.appendChild(attachmentDiv);
            });
        }

        // Message info
        const messageInfo = document.createElement('div');
        messageInfo.className = 'message-info';
        
        const timeSpan = document.createElement('span');
        timeSpan.textContent = this.formatTime(message.sentAt);
        messageInfo.appendChild(timeSpan);

        if (message.isFromCurrentUser) {
            const statusSpan = document.createElement('span');
            statusSpan.className = `status-indicator ${this.getStatusClass(message.statusDisplay)}`;
            statusSpan.textContent = message.statusDisplay;
            messageInfo.appendChild(statusSpan);
        }

        messageContent.appendChild(messageInfo);
        messageDiv.appendChild(messageContent);

        return messageDiv;
    }

    // Update message status
    updateMessageStatus(messageId, status) {
        const messageElement = document.querySelector(`[data-message-id="${messageId}"]`);
        if (!messageElement) return;

        const statusElement = messageElement.querySelector('.status-indicator');
        if (!statusElement) return;

        switch (status) {
            case 'delivered':
                statusElement.textContent = '✓✓';
                statusElement.className = 'status-indicator status-delivered';
                break;
            case 'read':
                statusElement.textContent = '✓✓';
                statusElement.className = 'status-indicator status-read';
                break;
        }
    }

    // Show typing indicator
    showTypingIndicator(userId, conversationId) {
        if (this.currentConversationId !== conversationId) return;

        const typingIndicator = document.getElementById('typingIndicator');
        if (typingIndicator) {
            typingIndicator.style.display = 'block';
        }
    }

    // Hide typing indicator
    hideTypingIndicator(userId, conversationId) {
        if (this.currentConversationId !== conversationId) return;

        const typingIndicator = document.getElementById('typingIndicator');
        if (typingIndicator) {
            typingIndicator.style.display = 'none';
        }
    }

    // Update user status
    updateUserStatus(userId, isOnline) {
        const statusElement = document.getElementById(isOnline ? 'onlineIndicator' : 'offlineIndicator');
        const otherStatusElement = document.getElementById(isOnline ? 'offlineIndicator' : 'onlineIndicator');
        
        if (statusElement && otherStatusElement) {
            statusElement.style.display = 'inline-block';
            otherStatusElement.style.display = 'none';
        }
    }

    // Handle new conversation
    handleNewConversation(conversationId) {
        // Reload conversations list
        this.loadConversations();
    }

    // Process queued messages
    async processMessageQueue() {
        while (this.messageQueue.length > 0 && this.isConnected) {
            const message = this.messageQueue.shift();
            await this.sendMessage(message.conversationId, message.body, message.messageType, message.attachments);
        }
    }

    // Utility functions
    formatTime(dateString) {
        const date = new Date(dateString);
        return date.toLocaleTimeString('ar-SA', { 
            hour: '2-digit', 
            minute: '2-digit' 
        });
    }

    escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    getStatusClass(status) {
        switch(status) {
            case '✓': return 'status-sent';
            case '✓✓': return 'status-delivered';
            default: return 'status-sent';
        }
    }

    scrollToBottom() {
        const container = document.getElementById('messagesContainer');
        if (container) {
            container.scrollTop = container.scrollHeight;
        }
    }

    playNotificationSound() {
        // Play notification sound if enabled
        const audio = new Audio('/sounds/notification.mp3');
        audio.play().catch(() => {
            // Ignore errors if audio can't play
        });
    }

    showError(message) {
        // Show error message to user
        console.error(message);
        // You can implement a toast notification here
    }

    updateConversationList(message) {
        // Update conversation list with new message
        // This would typically update the sidebar
    }

    loadConversations() {
        // Load conversations for sidebar
        fetch('/Chat/Index')
            .then(response => response.text())
            .then(html => {
                // Update conversations list
            })
            .catch(error => {
                console.error('Error loading conversations:', error);
            });
    }
}

// Global chat system instance
window.chatSystem = new ChatSystem();

// Initialize when DOM is ready
document.addEventListener('DOMContentLoaded', function() {
    window.chatSystem.initializeSignalR();
});

// File upload handling
function handleFileUpload(input) {
    const files = input.files;
    if (files.length === 0) return;

    const formData = new FormData();
    Array.from(files).forEach(file => {
        formData.append('files', file);
    });

    // Upload files
    fetch('/Chat/UploadAttachments', {
        method: 'POST',
        body: formData
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            // Handle successful upload
            console.log('Files uploaded successfully');
        } else {
            alert('فشل في رفع الملفات: ' + data.message);
        }
    })
    .catch(error => {
        console.error('Upload error:', error);
        alert('حدث خطأ في رفع الملفات');
    });
}

// Emoji picker (basic implementation)
function toggleEmojiPicker() {
    // Implement emoji picker
    console.log('Toggle emoji picker');
}

// Auto-resize textarea
function autoResizeTextarea(textarea) {
    textarea.style.height = 'auto';
    textarea.style.height = textarea.scrollHeight + 'px';
}

// Message form handling
function setupMessageForm() {
    const messageForm = document.getElementById('messageForm');
    const messageInput = document.getElementById('messageInput');
    
    if (messageForm && messageInput) {
        messageForm.addEventListener('submit', function(e) {
            e.preventDefault();
            sendMessage();
        });

        messageInput.addEventListener('input', function() {
            autoResizeTextarea(this);
            
            // Typing indicators
            if (window.chatSystem.currentConversationId) {
                window.chatSystem.startTyping(window.chatSystem.currentConversationId);
                
                clearTimeout(window.chatSystem.typingTimer);
                window.chatSystem.typingTimer = setTimeout(() => {
                    window.chatSystem.stopTyping(window.chatSystem.currentConversationId);
                }, 1000);
            }
        });
    }
}

// Send message function
function sendMessage() {
    const messageInput = document.getElementById('messageInput');
    const messageText = messageInput.value.trim();
    
    if (!messageText || !window.chatSystem.currentConversationId) return;

    window.chatSystem.sendMessage(
        window.chatSystem.currentConversationId,
        messageText,
        'text'
    ).then(success => {
        if (success) {
            messageInput.value = '';
            autoResizeTextarea(messageInput);
        }
    });
}

// Initialize when DOM is ready
document.addEventListener('DOMContentLoaded', function() {
    setupMessageForm();
});
