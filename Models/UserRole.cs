using System.ComponentModel.DataAnnotations;

namespace MyWeb.Models
{
    public enum UserRole
    {
        [Display(Name = "Quản trị viên")]
        Admin,
        [Display(Name = "Nhân sự")]
        HR,
        [Display(Name = "Nhân viên")]
        Employee
    }
} 