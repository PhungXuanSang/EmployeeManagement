using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyWeb.Models
{
    [Display(Name = "Điểm danh")]
    public class Attendance
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Ngày điểm danh là bắt buộc")]
        [Display(Name = "Ngày")]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Display(Name = "Giờ vào")]
        [DataType(DataType.DateTime)]
        public DateTime? CheckInTime { get; set; }

        [Display(Name = "Giờ ra")]
        [DataType(DataType.DateTime)]
        public DateTime? CheckOutTime { get; set; }

        [Required(ErrorMessage = "Trạng thái điểm danh là bắt buộc")]
        [Display(Name = "Trạng thái")]
        public AttendanceStatus Status { get; set; }

        [Display(Name = "Có phép")]
        public bool HasPermission { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú không được vượt quá 500 ký tự")]
        [Display(Name = "Ghi chú")]
        public string? Notes { get; set; }

        [Required(ErrorMessage = "Nhân viên là bắt buộc")]
        [ForeignKey("Employee")]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [NotMapped]
        public bool IsHalfDay => Status == AttendanceStatus.Late;
    }

    public enum AttendanceStatus
    {
        [Display(Name = "Có mặt")]
        Present,

        [Display(Name = "Đi trễ")]
        Late,

        [Display(Name = "Vắng")]
        Absent
    }
}
