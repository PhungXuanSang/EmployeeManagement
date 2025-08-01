using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Models;
using System.Security.Claims;

namespace MyWeb.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly AppDbContext _context;
        private static readonly DateTime LateThreshold = DateTime.Today.AddHours(8).AddMinutes(30);

        public AttendanceController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var employeeIdStr = User.FindFirstValue("EmployeeId");
            if (string.IsNullOrEmpty(employeeIdStr) || !int.TryParse(employeeIdStr, out int employeeId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var today = DateTime.Now.Date;
            var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);

            var attendances = await _context.Attendances
                .Where(a => a.EmployeeId == employeeId && a.Date >= firstDayOfMonth && a.Date <= lastDayOfMonth)
                .OrderByDescending(a => a.Date)
                .ToListAsync();

            var todayAttendance = attendances.FirstOrDefault(a => a.Date.Date == today);
            ViewBag.TodayAttendance = todayAttendance;

            return View(attendances);
        }

        [HttpPost]
        public async Task<IActionResult> CheckIn()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.UserAccounts.FindAsync(userId);

            if (user?.IsAdmin == true)
            {
                return Json(new { success = false, message = "Admin không cần điểm danh" });
            }

            var employeeIdStr = User.FindFirstValue("EmployeeId");
            if (string.IsNullOrEmpty(employeeIdStr) || !int.TryParse(employeeIdStr, out int employeeId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var now = DateTime.Now;
            var today = now.Date;

            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date.Date == today);

            if (attendance == null)
            {
                attendance = new Attendance
                {
                    EmployeeId = employeeId,
                    Date = today,
                    CheckInTime = now,
                    Status = now > LateThreshold ? AttendanceStatus.Late : AttendanceStatus.Present
                };
                _context.Attendances.Add(attendance);
            }
            else if (attendance.CheckInTime == null)
            {
                attendance.CheckInTime = now;
                attendance.Status = now > LateThreshold ? AttendanceStatus.Late : AttendanceStatus.Present;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> CheckOut()
        {
            var employeeIdStr = User.FindFirstValue("EmployeeId");
            if (string.IsNullOrEmpty(employeeIdStr) || !int.TryParse(employeeIdStr, out int employeeId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var now = DateTime.Now;
            var today = now.Date;

            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date.Date == today);

            if (attendance != null)
            {
                attendance.CheckOutTime = now;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
} 