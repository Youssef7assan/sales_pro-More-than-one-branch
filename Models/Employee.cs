using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PesticideShop.Models
{
    public class Employee
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "الاسم مطلوب")]
        [Display(Name = "الاسم")]
        [StringLength(100, ErrorMessage = "الاسم يجب أن يكون أقل من 100 حرف")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم التليفون مطلوب")]
        [Display(Name = "رقم التليفون")]
        [StringLength(20, ErrorMessage = "رقم التليفون يجب أن يكون أقل من 20 رقم")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "رقم تليفون إضافي")]
        [StringLength(20, ErrorMessage = "رقم التليفون الإضافي يجب أن يكون أقل من 20 رقم")]
        public string? AdditionalPhone { get; set; }

        [Required(ErrorMessage = "السن مطلوب")]
        [Display(Name = "السن")]
        [Range(18, 70, ErrorMessage = "السن يجب أن يكون بين 18 و 70 سنة")]
        public int Age { get; set; }

        [Required(ErrorMessage = "الوظيفة مطلوبة")]
        [Display(Name = "الوظيفة")]
        [StringLength(50, ErrorMessage = "الوظيفة يجب أن تكون أقل من 50 حرف")]
        public string JobTitle { get; set; } = string.Empty;

        [Required(ErrorMessage = "الشيفت مطلوب")]
        [Display(Name = "الشيفت")]
        [StringLength(20, ErrorMessage = "الشيفت يجب أن يكون أقل من 20 حرف")]
        public string Shift { get; set; } = string.Empty;

        [Display(Name = "الراتب")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Salary { get; set; }

        [Display(Name = "تاريخ التعيين")]
        [DataType(DataType.Date)]
        public DateTime? HireDate { get; set; }

        [Display(Name = "ملاحظات")]
        [StringLength(500, ErrorMessage = "الملاحظات يجب أن تكون أقل من 500 حرف")]
        public string? Notes { get; set; }

        [Display(Name = "حالة النشاط")]
        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "الفرع مطلوب")]
        [Display(Name = "الفرع")]
        public int BranchId { get; set; }

        [ForeignKey("BranchId")]
        public Branch? Branch { get; set; }

        [Display(Name = "تاريخ الإنشاء")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "تاريخ التحديث")]
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public virtual ICollection<ActivityLog>? ActivityLogs { get; set; }
    }
}
