using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace PesticideShop.Models
{
    public class Branch
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الفرع مطلوب")]
        [StringLength(100, ErrorMessage = "اسم الفرع يجب أن يكون أقل من 100 حرف")]
        [Display(Name = "اسم الفرع")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "كود الفرع مطلوب")]
        [StringLength(10, ErrorMessage = "كود الفرع يجب أن يكون أقل من 10 أحرف")]
        [Display(Name = "كود الفرع")]
        public string Code { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "العنوان يجب أن يكون أقل من 200 حرف")]
        [Display(Name = "العنوان")]
        public string? Address { get; set; }

        [StringLength(50, ErrorMessage = "المدينة يجب أن تكون أقل من 50 حرف")]
        [Display(Name = "المدينة")]
        public string? City { get; set; }

        [StringLength(20, ErrorMessage = "رقم الهاتف يجب أن يكون أقل من 20 رقم")]
        [Display(Name = "رقم الهاتف")]
        public string? Phone { get; set; }

        [Display(Name = "مدير الفرع")]
        public string? ManagerUserId { get; set; }

        [ForeignKey("ManagerUserId")]
        public IdentityUser? Manager { get; set; }

        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "تاريخ الإنشاء")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "تاريخ التحديث")]
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public ICollection<Product>? Products { get; set; }
        public ICollection<Invoice>? Invoices { get; set; }
        public ICollection<Customer>? Customers { get; set; }
        public ICollection<DailyInventory>? DailyInventories { get; set; }
        public ICollection<ActivityLog>? ActivityLogs { get; set; }
        public ICollection<BranchUser>? BranchUsers { get; set; }

        // Computed properties
        [Display(Name = "عدد المنتجات")]
        public int ProductsCount => Products?.Count ?? 0;

        [Display(Name = "عدد العملاء")]
        public int CustomersCount => Customers?.Count ?? 0;

        [Display(Name = "عدد الفواتير")]
        public int InvoicesCount => Invoices?.Count ?? 0;

        [Display(Name = "عدد المستخدمين")]
        public int UsersCount => BranchUsers?.Count ?? 0;

        [Display(Name = "معلومات الفرع الكاملة")]
        public string FullBranchInfo => $"{Name} ({Code}) - {City ?? "غير محدد"}";

        [Display(Name = "حالة الفرع")]
        public string Status => IsActive ? "نشط" : "غير نشط";
    }

    public class BranchUser
    {
        public int Id { get; set; }

        [Required]
        public int BranchId { get; set; }

        [ForeignKey("BranchId")]
        public Branch? Branch { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public IdentityUser? User { get; set; }

        [Display(Name = "نوع المستخدم")]
        public BranchUserType UserType { get; set; }

        [Display(Name = "صلاحيات إضافية")]
        public string? AdditionalPermissions { get; set; }

        [Display(Name = "فروع إضافية (للمدير العام)")]
        public string? AdditionalBranchIds { get; set; } // JSON array of branch IDs

        [Display(Name = "صلاحية الوصول لجميع الفروع")]
        public bool CanAccessAllBranches { get; set; } = false;

        [Display(Name = "تاريخ الإضافة")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;

        // Computed properties
        [Display(Name = "الفروع المسموح بالوصول إليها")]
        public List<int> AllowedBranchIds
        {
            get
            {
                var branchIds = new List<int> { BranchId };
                
                if (CanAccessAllBranches)
                {
                    return new List<int>(); // Empty means all branches
                }
                
                if (!string.IsNullOrEmpty(AdditionalBranchIds))
                {
                    try
                    {
                        var additionalIds = System.Text.Json.JsonSerializer.Deserialize<List<int>>(AdditionalBranchIds);
                        if (additionalIds != null)
                        {
                            branchIds.AddRange(additionalIds);
                        }
                    }
                    catch
                    {
                        // If JSON parsing fails, just return the main branch
                    }
                }
                
                return branchIds.Distinct().ToList();
            }
        }
    }

    public enum BranchUserType
    {
        [Display(Name = "مدير عام")]
        SuperAdmin = 0,

        [Display(Name = "مدير الفرع")]
        BranchManager = 1,

        [Display(Name = "كاشير")]
        Cashier = 2,

        [Display(Name = "محاسب")]
        Accountant = 3,

        [Display(Name = "مشرف")]
        Supervisor = 4,

        [Display(Name = "مستخدم عادي")]
        RegularUser = 5
    }

    public class BranchTransfer
    {
        public int Id { get; set; }

        [Required]
        public int FromBranchId { get; set; }

        [ForeignKey("FromBranchId")]
        public Branch? FromBranch { get; set; }

        [Required]
        public int ToBranchId { get; set; }

        [ForeignKey("ToBranchId")]
        public Branch? ToBranch { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Product? Product { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "الكمية يجب أن تكون أكبر من صفر")]
        [Display(Name = "الكمية المنقولة")]
        public int Quantity { get; set; }

        [Display(Name = "تاريخ النقل")]
        public DateTime TransferDate { get; set; } = DateTime.Now;

        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        [Display(Name = "المستخدم المنفذ")]
        public string? ExecutedBy { get; set; }

        [Display(Name = "تاريخ الموافقة")]
        [DataType(DataType.DateTime)]
        public DateTime? ApprovalDate { get; set; }

        [Display(Name = "تاريخ الإكمال")]
        [DataType(DataType.DateTime)]
        public DateTime? CompletionDate { get; set; }

        [Display(Name = "المستخدم المنشئ")]
        public string? CreatedByUserId { get; set; }

        [ForeignKey("CreatedByUserId")]
        public IdentityUser? CreatedByUser { get; set; }

        [Display(Name = "المستخدم الموافق")]
        public string? ApprovedByUserId { get; set; }

        [ForeignKey("ApprovedByUserId")]
        public IdentityUser? ApprovedByUser { get; set; }

        [Display(Name = "تاريخ الإنشاء")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "تاريخ التحديث")]
        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        [Display(Name = "حالة النقل")]
        public TransferStatus Status { get; set; } = TransferStatus.Pending;
    }

    public enum TransferStatus
    {
        [Display(Name = "في الانتظار")]
        Pending = 0,

        [Display(Name = "موافق عليه")]
        Approved = 1,

        [Display(Name = "مرفوض")]
        Rejected = 2,

        [Display(Name = "مؤكد")]
        Confirmed = 3,

        [Display(Name = "مكتمل")]
        Completed = 4,

        [Display(Name = "ملغي")]
        Cancelled = 5
    }
}
