using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace PesticideShop.Models
{
    public class MessageStatus
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MessageId { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "sent"; // sent, delivered, read

        [Required]
        public DateTime StatusAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("MessageId")]
        public virtual Message Message { get; set; } = null!;

        [ForeignKey("UserId")]
        public virtual IdentityUser User { get; set; } = null!;

        // Computed properties
        [NotMapped]
        public bool IsSent => Status == "sent";

        [NotMapped]
        public bool IsDelivered => Status == "delivered";

        [NotMapped]
        public bool IsRead => Status == "read";
    }
}
