using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyWeb.Models
{
    [Display(Name = "Lương")]
    public class Salary
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số tiền lương")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Lương cơ bản")]
        public decimal BaseSalary { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Phụ cấp")]
        public decimal Allowance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Thưởng")]
        public decimal Bonuses { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Khấu trừ")]
        public decimal Deductions { get; set; } = 0;

        [Display(Name = "Số ngày làm việc")]
        public int TotalWorkingDays { get; set; }

        [Display(Name = "Số ngày đi muộn")]
        public int TotalLateDays { get; set; }

        [Display(Name = "Tháng")]
        [Range(1, 12, ErrorMessage = "Tháng phải từ 1 đến 12")]
        public int Month { get; set; }

        [Display(Name = "Năm")]
        [Range(2000, 2100, ErrorMessage = "Năm không hợp lệ")]
        public int Year { get; set; }

        [Required]
        [Display(Name = "Ngày thanh toán")]
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Ngày cập nhật")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("Employee")]
        [Display(Name = "Nhân viên")]
        public int EmployeeId { get; set; }

        public Employee? Employee { get; set; }

        [NotMapped]
        [Display(Name = "Số ngày công thực tế")]
        public decimal ActualWorkingDays => TotalWorkingDays - (TotalLateDays * 0.5m); // Đi muộn trừ 1/2 ngày công

        [NotMapped]
        [Display(Name = "Thưởng chuyên cần")]
        public decimal AttendanceBonus => TotalLateDays <= 2 ? (BaseSalary / 26) * 5 : 0; // Thưởng 5 ngày công nếu đi muộn không quá 2 ngày

        [NotMapped]
        [Display(Name = "Lương thực nhận")]
        public decimal NetSalary => (BaseSalary / 26) * ActualWorkingDays + Allowance + Bonuses + AttendanceBonus - Deductions;
    }
}
