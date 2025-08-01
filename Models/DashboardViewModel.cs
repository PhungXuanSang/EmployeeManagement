using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MyWeb.Models
{
    public class DashboardViewModel
    {
        public int TotalEmployees { get; set; }
        
        // Thêm các thuộc tính mới cho thống kê điểm danh
        public int PresentEmployees { get; set; }
        public int LateEmployees { get; set; }
        public int AbsentEmployees { get; set; }
        
        public DateTime Time { get; set; }
        public string? Action { get; set; }

        // Các thuộc tính khác từ phiên bản cũ (nếu cần)
        public int TotalDepartments { get; set; }
        public decimal MonthlySalaries { get; set; }

        // Các danh sách thống kê (nếu cần)
        public List<AttendanceStats>? MonthlyAttendance { get; set; }
        public List<DepartmentStats>? DepartmentStats { get; set; }
        public List<RecentActivity>? RecentActivities { get; set; }
    }

    // Khôi phục AttendanceDashboardViewModel
    public class AttendanceDashboardViewModel
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public AttendanceStatus Status { get; set; }
        public bool HasPermission { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
    }

    // Các lớp phụ trợ (giữ nguyên từ phiên bản cũ)
    public class AttendanceStats
    {
        public bool IsPresent { get; set; }
        public int Count { get; set; }
    }

    public class DepartmentStats
    {
        public string Name { get; set; }
        public int EmployeeCount { get; set; }
        public decimal TotalSalary { get; set; }
    }

    public class RecentActivity
    {
        public string EmployeeName { get; set; }
        public string Action { get; set; }
        public DateTime Time { get; set; }
    }
} 