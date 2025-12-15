using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PesticideShop.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        [Required]
        public string Action { get; set; } = string.Empty;

        [Required]
        public string EntityType { get; set; } = string.Empty;

        public string? EntityName { get; set; }

        public string? Details { get; set; }

        [Required]
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public string? UserId { get; set; }

        [Display(Name = "الفرع")]
        public int? BranchId { get; set; }

        [ForeignKey("BranchId")]
        public Branch? Branch { get; set; }
    }
} 