using System.ComponentModel.DataAnnotations;

namespace MyWeb.Models
{
    public enum Position
    {
        [Display(Name = "Thực tập sinh")]
        Intern = 0,

        [Display(Name = "Nhân viên")]
        Staff = 1,

        [Display(Name = "Phó phòng")]
        DeputyManager = 2,

        [Display(Name = "Trưởng phòng")]
        Manager = 3,

        [Display(Name = "Quản trị viên")]
        Admin = 4
    }
} 