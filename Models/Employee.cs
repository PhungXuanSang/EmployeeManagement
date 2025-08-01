using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyWeb.Models
{
    [Display(Name = "Nhân viên")]
    public class Employee
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [MaxLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mã nhân viên")]
        [MaxLength(20, ErrorMessage = "Mã nhân viên không được vượt quá 20 ký tự")]
        [Display(Name = "Mã nhân viên")]
        public string Code { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [MaxLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [MaxLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự")]
        [Display(Name = "Số điện thoại")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "Chức vụ")]
        public Position Position { get; set; } = Position.Staff;

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Lương cơ bản")]
        public decimal BaseSalary { get; set; } = 10000000; // Lương cơ bản cố định 10 triệu

        // [Column(TypeName = "decimal(18,2)")]
        // [Display(Name = "Phụ cấp")]
        // public decimal Allowance { get; set; } = 1000000; // Phụ cấp cố định 1 triệu

        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // FK to Department
        [Display(Name = "Phòng ban")]
        [Required(ErrorMessage = "Vui lòng chọn phòng ban")]
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        // Navigation properties
        public ICollection<Attendance>? Attendances { get; set; }
        public ICollection<Salary>? Salaries { get; set; }
        public UserAccount? UserAccount { get; set; }
    }
}
