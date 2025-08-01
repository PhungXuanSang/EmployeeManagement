using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Models;
using System.Security.Claims;

namespace MyWeb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SalaryController : Controller
    {
        private readonly AppDbContext _context;

        public SalaryController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Salary
        public async Task<IActionResult> Index(int? month, int? year, int? departmentId, int page = 1)
        {
            var query = _context.Salaries
                .Include(s => s.Employee!.Department)
                .AsQueryable();

            // Lọc theo tháng
            if (month.HasValue)
            {
                query = query.Where(s => s.Month == month.Value);
            }

            // Lọc theo năm
            if (year.HasValue)
            {
                query = query.Where(s => s.Year == year.Value);
            }

            // Lọc theo phòng ban
            if (departmentId.HasValue)
            {
                query = query.Where(s => s.Employee != null && s.Employee.DepartmentId == departmentId.Value);
            }

            // Phân trang
            int pageSize = 10;
            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var salaries = await query
                .OrderByDescending(s => s.Year)
                .ThenByDescending(s => s.Month)
                .ThenBy(s => s.Employee != null ? s.Employee.Department!.Name : "")
                .ThenBy(s => s.Employee != null ? s.Employee.FullName : "")
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Lấy danh sách phòng ban cho dropdown
            ViewBag.Departments = new SelectList(await _context.Departments.ToListAsync(), "Id", "Name", departmentId);
            ViewBag.CurrentMonth = month ?? DateTime.Now.Month;
            ViewBag.CurrentYear = year ?? DateTime.Now.Year;
            ViewBag.CurrentDepartment = departmentId;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(salaries);
        }

        // GET: /Salary/Generate
        public async Task<IActionResult> Generate()
        {
            ViewBag.Departments = new SelectList(await _context.Departments.ToListAsync(), "Id", "Name");
            ViewBag.Month = DateTime.Now.Month;
            ViewBag.Year = DateTime.Now.Year;
            return View();
        }

        // POST: /Salary/Generate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(int month, int year, int? departmentId)
        {
            if (month < 1 || month > 12 || year < 2000 || year > 2100)
            {
                TempData["Error"] = "Tháng hoặc năm không hợp lệ";
                return RedirectToAction(nameof(Generate));
            }

            var query = _context.Employees.AsQueryable();
            if (departmentId.HasValue)
            {
                query = query.Where(e => e.DepartmentId == departmentId.Value);
            }

            var employees = await query.ToListAsync();

            // Kiểm tra xem đã phát lương cho tháng này chưa
            var existingSalaries = await _context.Salaries
                .Where(s => s.Month == month && s.Year == year)
                .Select(s => s.EmployeeId)
                .ToListAsync();

            var newSalaries = new List<Salary>();
            foreach (var employee in employees)
            {
                if (!existingSalaries.Contains(employee.Id))
                {
                    // Tính số ngày làm việc và số ngày đi muộn từ bảng Attendance
                    var attendances = await _context.Attendances
                        .Where(a => a.EmployeeId == employee.Id &&
                                  a.Date.Month == month &&
                                  a.Date.Year == year)
                        .ToListAsync();

                    var totalWorkingDays = attendances.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late);
                    var totalLateDays = attendances.Count(a => a.Status == AttendanceStatus.Late);

                    var salary = new Salary
                    {
                        EmployeeId = employee.Id,
                        Month = month,
                        Year = year,
                        BaseSalary = employee.BaseSalary,
                        TotalWorkingDays = totalWorkingDays,
                        TotalLateDays = totalLateDays,
                        PaymentDate = DateTime.Now,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };

                    newSalaries.Add(salary);
                }
            }

            if (newSalaries.Any())
            {
                await _context.Salaries.AddRangeAsync(newSalaries);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã tạo lương cho {newSalaries.Count} nhân viên";
            }
            else
            {
                TempData["Info"] = "Không có nhân viên nào cần tạo lương mới";
            }

            return RedirectToAction(nameof(Index), new { month, year, departmentId });
        }

        // GET: /Salary/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salary = await _context.Salaries
                .Include(s => s.Employee)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (salary == null)
            {
                return NotFound();
            }

            return View(salary);
        }

        // POST: /Salary/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Salary salary)
        {
            if (id != salary.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    salary.UpdatedAt = DateTime.Now;
                    _context.Update(salary);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật lương thành công";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Salaries.AnyAsync(s => s.Id == id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(salary);
        }
    }
} 