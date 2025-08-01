using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyWeb.Models
{
    public class LeaveRequest
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Nhân viên là bắt buộc")]
        [ForeignKey("Employee")]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [Required(ErrorMessage = "Loại yêu cầu là bắt buộc")]
        [Display(Name = "Loại yêu cầu")]
        public LeaveRequestType RequestType { get; set; }

        [Required(ErrorMessage = "Ngày là bắt buộc")]
        [Display(Name = "Ngày")]
        [DataType(DataType.Date)]
        [CustomValidation(typeof(LeaveRequest), nameof(ValidateDate))]
        public DateTime Date { get; set; }

        [StringLength(500, ErrorMessage = "Lý do không được vượt quá 500 ký tự")]
        [Display(Name = "Lý do")]
        public string? Reason { get; set; }

        [Display(Name = "Trạng thái")]
        public LeaveRequestStatus Status { get; set; } = LeaveRequestStatus.Pending;

        [ForeignKey("Approver")]
        public int? ApproverId { get; set; }
        public Employee? Approver { get; set; }

        [Display(Name = "Ngày phê duyệt")]
        [DataType(DataType.Date)]
        public DateTime? ApprovedDate { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú phê duyệt không được vượt quá 500 ký tự")]
        [Display(Name = "Ghi chú phê duyệt")]
        public string? ApprovalNotes { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Validation method
        public static ValidationResult ValidateDate(DateTime date, ValidationContext context)
        {
            if (date < DateTime.Today)
            {
                return new ValidationResult("Ngày không được là ngày trong quá khứ");
            }
            return ValidationResult.Success;
        }

        // Mapping LeaveRequestType to AttendanceStatus for consistency
        public AttendanceStatus GetAttendanceStatus()
        {
            return RequestType switch
            {
                LeaveRequestType.Late => AttendanceStatus.Late,
                LeaveRequestType.Absence => AttendanceStatus.Absent,
                _ => AttendanceStatus.Present
            };
        }
    }

    public enum LeaveRequestType
    {
        [Display(Name = "Đi Muộn")]
        Late,

        [Display(Name = "Nghỉ Phép")]
        Absence
    }

    public enum LeaveRequestStatus
    {
        [Display(Name = "Chờ Phê Duyệt")]
        Pending,

        [Display(Name = "Đã Phê Duyệt")]
        Approved,

        [Display(Name = "Từ Chối")]
        Rejected
    }
}