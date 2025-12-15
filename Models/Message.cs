using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace PesticideShop.Models
{
    public class Message
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ConversationId { get; set; }

        [Required]
        [StringLength(450)]
        public string SenderId { get; set; } = string.Empty;

        public string? Body { get; set; }

        [Required]
        [StringLength(20)]
        public string MessageType { get; set; } = "text"; // text, image, voice, file

        [Required]
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public DateTime? EditedAt { get; set; }

        public DateTime? DeletedAt { get; set; }

        // Navigation properties
        [ForeignKey("ConversationId")]
        public virtual Conversation Conversation { get; set; } = null!;

        [ForeignKey("SenderId")]
        public virtual IdentityUser Sender { get; set; } = null!;

        public virtual ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
        public virtual ICollection<MessageStatus> Statuses { get; set; } = new List<MessageStatus>();

        // Computed properties
        [NotMapped]
        public bool IsDeleted => DeletedAt.HasValue;

        [NotMapped]
        public bool IsEdited => EditedAt.HasValue;
    }
}
