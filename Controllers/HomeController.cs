using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Models;
using System.Security.Claims;
using System.Diagnostics;

namespace MyWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AttendanceDashboard(DateTime? date)
        {
            // Nếu không có ngày được chọn, mặc định là ngày hiện tại
            date ??= DateTime.Today;

            // Lấy tất cả điểm danh cho ngày này
            var attendancesForDate = await _context.Attendances
                .Where(a => a.Date.Date == date.Value.Date)
                .ToDictionaryAsync(a => a.EmployeeId, a => a);

            // Lấy danh sách nhân viên và thông tin điểm danh, loại trừ admin
            var attendanceDashboard = await _context.Employees
                .Include(e => e.Department)
                .Where(e => e.Position != Position.Admin) // Thêm điều kiện lọc admin
                .Select(e => new AttendanceDashboardViewModel
                {
                    EmployeeId = e.Id,
                    EmployeeName = e.FullName,
                    EmployeeCode = e.Code,
                    Department = e.Department.Name,
                    // Lấy thông tin điểm danh từ dictionary
                    Status = attendancesForDate.ContainsKey(e.Id) 
                        ? attendancesForDate[e.Id].Status 
                        : AttendanceStatus.Absent,
                    HasPermission = attendancesForDate.ContainsKey(e.Id) 
                        ? attendancesForDate[e.Id].HasPermission 
                        : false,
                    CheckInTime = attendancesForDate.ContainsKey(e.Id) 
                        ? attendancesForDate[e.Id].CheckInTime 
                        : null,
                    CheckOutTime = attendancesForDate.ContainsKey(e.Id) 
                        ? attendancesForDate[e.Id].CheckOutTime 
                        : null
                })
                .ToListAsync();

            ViewBag.SelectedDate = date.Value;
            return View(attendanceDashboard);
        }
        // 
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var thisMonth = today.Month;
            var thisYear = today.Year;

            // Tối ưu hóa truy vấn bằng cách sử dụng Join và GroupBy
            var departmentStats = await _context.Departments
                .Select(d => new 
                {
                    Department = d,
                    Employees = _context.Employees
                        .Where(e => e.DepartmentId == d.Id && e.Position != Position.Admin) // Loại trừ admin
                        .ToList()
                })
                .Select(x => new DepartmentStats
                {
                    Name = x.Department.Name,
                    EmployeeCount = x.Employees.Count,
                    TotalSalary = x.Employees.Any() 
                        ? x.Employees.Average(e => (decimal?)e.BaseSalary) ?? 0 
                        : 0
                })
                .ToListAsync();

            // Truy vấn điểm danh và hoạt động gần đây
            var recentActivities = await _context.Attendances
                .Include(a => a.Employee)
                .ThenInclude(e => e.Department) // Thêm Include để có thể lọc theo Department
                .Where(a => 
                    a.Employee != null && 
                    a.Employee.Position != Position.Admin) // Loại trừ admin
                .OrderByDescending(a => a.Date)
                .Take(10)
                .Select(a => new RecentActivity
                {
                    EmployeeName = a.Employee.FullName,
                    Action = a.Status == AttendanceStatus.Present ? "Check-in" : "Check-out",
                    Time = a.CheckInTime ?? a.CheckOutTime ?? DateTime.Now
                })
                .ToListAsync();

            var dashboardViewModel = new DashboardViewModel
            {
                // Tổng số nhân viên (loại trừ admin)
                TotalEmployees = await _context.Employees
                    .CountAsync(e => e.Position != Position.Admin),

                // Tổng số phòng ban
                TotalDepartments = await _context.Departments.CountAsync(),

                // Thống kê điểm danh tháng này
                MonthlyAttendance = await _context.Attendances
                    .Include(a => a.Employee)
                    .Where(a => a.Date.Month == thisMonth && 
                                a.Date.Year == thisYear && 
                                a.Employee.Position != Position.Admin) // Loại trừ admin
                    .GroupBy(a => a.Status)
                    .Select(g => new AttendanceStats 
                    { 
                        IsPresent = g.Key == AttendanceStatus.Present, 
                        Count = g.Count() 
                    })
                    .ToListAsync(),

                // Tổng lương tháng (loại trừ admin)
                MonthlySalaries = await _context.Salaries
                    .Include(s => s.Employee)
                    .Where(s => s.Month == thisMonth && 
                                s.Year == thisYear && 
                                s.Employee.Position != Position.Admin) // Loại trừ admin
                    .SumAsync(s => s.BaseSalary),

                // Thống kê theo phòng ban
                DepartmentStats = departmentStats,

                // Hoạt động gần đây
                RecentActivities = recentActivities,

                // Thời gian và hành động
                Time = DateTime.Now,
                Action = "Tổng quan hệ thống"
            };

            return View(dashboardViewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
