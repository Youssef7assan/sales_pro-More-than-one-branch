using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using PesticideShop.Models;

namespace PesticideShop.Models
{
    public class UserPermissionViewModel
    {
        public string Id { get; set; } = string.Empty;
        
        [Display(Name = "اسم المستخدم")]
        public string Username { get; set; } = string.Empty;
        
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; } = string.Empty;
        
        [Display(Name = "نوع المستخدم")]
        public BranchUserType UserType { get; set; }
        
        [Display(Name = "الفرع")]
        public string? BranchName { get; set; }
        
        [Display(Name = "تاريخ الإنشاء")]
        public DateTime CreatedAt { get; set; }
        
        [Display(Name = "آخر دخول")]
        public DateTime? LastLogin { get; set; }
        
        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;
    }

}
