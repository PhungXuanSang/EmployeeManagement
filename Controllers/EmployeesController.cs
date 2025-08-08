using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Models;
using System.Security.Claims;
using MyWeb.Services;

namespace MyWeb.Controllers
{
    [Authorize]
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IExcelService _excelService;

        public EmployeesController(AppDbContext context, IExcelService excelService)
        {
            _context = context;
            _excelService = excelService;
        }

        // [Authorize(Roles = "Admin")]
        // public async Task<IActionResult> SeedSampleData()
        // {
        //     // Kiểm tra xem đã có department chưa
        //     if (!await _context.Departments.AnyAsync())
        //     {
        //         var departmentsToAdd = new List<Department>
        //         {
        //             new Department { Name = "Phòng Nhân sự", Description = "Quản lý nhân sự và tuyển dụng" },
        //             new Department { Name = "Phòng Kế toán", Description = "Quản lý tài chính và kế toán" },
        //             new Department { Name = "Phòng IT", Description = "Phát triển và bảo trì hệ thống" },
        //             new Department { Name = "Phòng Marketing", Description = "Quản lý marketing và truyền thông" },
        //             new Department { Name = "Phòng Kinh doanh", Description = "Quản lý bán hàng và khách hàng" }
        //         };

        //         await _context.Departments.AddRangeAsync(departmentsToAdd);
        //         await _context.SaveChangesAsync();
        //     }

        //     // Tạo danh sách nhân viên mẫu
        //     var departments = await _context.Departments.ToListAsync();
        //     var positions = new[] { Position.Manager, Position.DeputyManager, Position.Staff, Position.Intern };
        //     var random = new Random();

        //     var employees = new List<Employee>();
        //     foreach (var dept in departments)
        //     {
        //         // Mỗi phòng ban thêm 8-12 nhân viên
        //         var numEmployees = random.Next(8, 13);
        //         for (int i = 0; i < numEmployees; i++)
        //         {
        //             var position = positions[random.Next(positions.Length)];
        //             var baseSalary = position switch
        //             {
        //                 Position.Manager => random.Next(20000000, 30000000),
        //                 Position.DeputyManager => random.Next(15000000, 20000000),
        //                 Position.Staff => random.Next(10000000, 15000000),
        //                 _ => random.Next(5000000, 8000000)
        //             };

        //             var employee = new Employee
        //             {
        //                 FullName = $"Nhân viên {dept.Name} {i + 1}",
        //                 Code = $"{dept.Name.Substring(0, 2).ToUpper()}{(i + 1):D3}",
        //                 Email = $"nv{i + 1}@{dept.Name.ToLower().Replace(" ", "")}.com",
        //                 PhoneNumber = $"098{random.Next(1000000, 9999999)}",
        //                 Position = position,
        //                 BaseSalary = baseSalary,
        //                 DepartmentId = dept.Id
        //             };

        //             employees.Add(employee);
        //         }
        //     }

        //     await _context.Employees.AddRangeAsync(employees);
        //     await _context.SaveChangesAsync();

        //     TempData["Message"] = "Đã thêm dữ liệu mẫu thành công!";
        //     return RedirectToAction(nameof(Index));
        // }

        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> Index(string searchString, int? departmentId, int page = 1)
        {
            // Kiểm tra quyền và lấy thông tin người dùng
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            var employeeIdStr = User.FindFirstValue("EmployeeId");

            // if(!_context.Employees.Any())
            // {
            //     return RedirectToAction(nameof(SeedSampleData));
            // }

            if (!int.TryParse(employeeIdStr, out int currentEmployeeId))
            {
                // Log lỗi hoặc thông báo
                TempData["Error"] = "Không tìm thấy thông tin nhân viên của bạn.";
                return RedirectToAction(nameof(Index));
            }

            var query = _context.Employees
                .Include(e => e.Department)
                .Where(e => !_context.UserAccounts
                    .Where(u => u.IsAdmin) // Chỉ kiểm tra tài khoản Admin
                    .Any(u => u.EmployeeId == e.Id) // Loại trừ nhân viên liên kết với Admin
                );

            // Nếu là HR, chỉ hiển thị nhân viên cùng phòng ban
            if (userRole == "HR")
            {
                var currentEmployee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.Id == currentEmployeeId);
                
                if (currentEmployee == null)
                {
                    TempData["Error"] = "Không tìm thấy thông tin phòng ban của bạn.";
                    return RedirectToAction(nameof(Index));
                }
                query = query.Where(e => e.DepartmentId == currentEmployee.DepartmentId);
            }

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(e => 
                    e.FullName.Contains(searchString) || 
                    e.Email.Contains(searchString) ||
                    e.Code.Contains(searchString));
            }

            if (departmentId.HasValue)
            {
                // Nếu là HR, chỉ cho phép xem phòng ban của mình
                if (userRole == "HR")
                {
                    var currentEmployee = await _context.Employees
                        .FirstOrDefaultAsync(e => e.Id == currentEmployeeId);
                    
                    if (currentEmployee != null && departmentId != currentEmployee.DepartmentId)
                    {
                        return RedirectToAction(nameof(Index));
                    }
                }
                query = query.Where(e => e.DepartmentId == departmentId);
            }

            int pageSize = 10;
            var employees = await query
                .OrderByDescending(e => e.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalItems = await query.CountAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.SearchString = searchString;
            ViewBag.DepartmentId = departmentId;

            // Nếu là HR, chỉ hiển thị phòng ban của mình trong dropdown
            if (userRole == "HR")
            {
                var currentEmployee = await _context.Employees
                    .Include(e => e.Department)
                    .FirstOrDefaultAsync(e => e.Id == currentEmployeeId);
                
                if (currentEmployee?.Department != null)
                {
                    ViewBag.Departments = new SelectList(
                        new[] { currentEmployee.Department },
                        "Id",
                        "Name",
                        departmentId
                    );
                }
            }
            else
            {
                ViewBag.Departments = new SelectList(
                    await _context.Departments.ToListAsync(),
                    "Id",
                    "Name",
                    departmentId
                );
            }

            return View(employees);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Departments = new SelectList(await _context.Departments.ToListAsync(), "Id", "Name");
            return View(new Employee());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Employee employee)
        {
            if (ModelState.IsValid)
            {
                employee.CreatedAt = DateTime.UtcNow;
                employee.UpdatedAt = DateTime.UtcNow;
                _context.Add(employee);
                await _context.SaveChangesAsync();

                // Tạo tài khoản tự động cho nhân viên mới
                var defaultPassword = $"{employee.Code}@123"; // Mật khẩu mặc định: MãNV@123
                var userAccount = new UserAccount
                {
                    Username = employee.Code.ToLower(), // Tên đăng nhập là mã nhân viên viết thường
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword),
                    Email = employee.Email,
                    PhoneNumber = employee.PhoneNumber,
                    Role = GetRoleFromPosition(employee.Position),
                    EmployeeId = employee.Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.UserAccounts.Add(userAccount);
                await _context.SaveChangesAsync();

                TempData["Message"] = $"Đã tạo nhân viên và tài khoản thành công! Tên đăng nhập: {userAccount.Username}, Mật khẩu: {defaultPassword}";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Departments = new SelectList(await _context.Departments.ToListAsync(), "Id", "Name", employee.DepartmentId);
            return View(employee);
        }

        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            // Nếu là HR, chỉ cho phép sửa nhân viên cùng phòng ban
            if (User.IsInRole("HR"))
            {
                var employeeIdStr = User.FindFirstValue("EmployeeId");
                if (!int.TryParse(employeeIdStr, out int currentEmployeeId))
                {
                    return RedirectToAction("Login", "Auth");
                }

                var currentEmployee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.Id == currentEmployeeId);
                
                if (currentEmployee == null || employee.DepartmentId != currentEmployee.DepartmentId)
                {
                    TempData["Error"] = "Bạn chỉ được sửa nhân viên trong phòng ban của mình.";
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewBag.Departments = new SelectList(await _context.Departments.ToListAsync(), "Id", "Name", employee.DepartmentId);
            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Code,Email,PhoneNumber,Position,BaseSalary,DepartmentId")] Employee employee)
        {
            if (id != employee.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(employee);
                    // Cập nhật Role trong UserAccount nếu Position là Manager hoặc DeputyManager
                    var userAccount = await _context.UserAccounts.FirstOrDefaultAsync(u => u.EmployeeId == employee.Id);
                    if (userAccount != null)
                    {
                        if (employee.Position == Position.Manager || employee.Position == Position.DeputyManager)
                        {
                            userAccount.Role = UserRole.HR; // hoặc UserRole.Manager nếu bạn muốn phân biệt
                        }
                        else if (employee.Position == Position.Admin)
                        {
                            userAccount.Role = UserRole.Admin;
                        }
                        else
                        {
                            userAccount.Role = UserRole.Employee;
                        }
                        _context.Update(userAccount);
                    }
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.Id))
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
            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee != null)
            {
                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> ExportToExcel()
        {
            var query = _context.Employees
                .Include(e => e.Department)
                .Where(e => !_context.UserAccounts.Any(u => u.EmployeeId == e.Id && u.IsAdmin)); // Loại trừ Admin

            if (User.IsInRole("HR"))
            {
                var employeeIdStr = User.FindFirstValue("EmployeeId");
                if (int.TryParse(employeeIdStr, out int currentEmployeeId))
                {
                    var currentEmployee = await _context.Employees.FindAsync(currentEmployeeId);
                    if (currentEmployee != null)
                    {
                        query = query.Where(e => e.DepartmentId == currentEmployee.DepartmentId);
                    }
                }
            }

            var employees = await query.OrderBy(e => e.Department.Name).ThenBy(e => e.FullName).ToListAsync();
            var fileContents = _excelService.ExportEmployeesToExcel(employees);
            var fileName = $"Employees_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ImportFromExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn file Excel để import";
                return RedirectToAction(nameof(Index));
            }

            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Vui lòng chọn file Excel (.xlsx)";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using (var stream = file.OpenReadStream())
                {
                    var employees = _excelService.ImportEmployeesFromExcel(stream);

                    // Validate and process employees
                    foreach (var employee in employees)
                    {
                        // Check if employee code already exists
                        if (await _context.Employees.AnyAsync(e => e.Code == employee.Code))
                        {
                            continue; // Skip existing employees
                        }

                        // Try to find department by name from the Excel
                        var departmentName = employee.Department?.Name;
                        if (!string.IsNullOrEmpty(departmentName))
                        {
                            var department = await _context.Departments
                                .FirstOrDefaultAsync(d => d.Name.Contains(departmentName));
                            if (department != null)
                            {
                                employee.DepartmentId = department.Id;
                            }
                            else
                            {
                                // Nếu không tìm thấy phòng ban, gán vào phòng ban mặc định (ID = 1)
                                employee.DepartmentId = 1;
                            }
                        }
                        else
                        {
                            // Nếu không có tên phòng ban, gán vào phòng ban mặc định (ID = 1)
                            employee.DepartmentId = 1;
                        }

                        _context.Employees.Add(employee);
                    }

                    await _context.SaveChangesAsync();
                    TempData["Message"] = "Import dữ liệu thành công!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi import: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdatePositions()
        {
            var employees = await _context.Employees.ToListAsync();
            foreach (var employee in employees)
            {
                employee.Position = employee.Position.ToString().ToLower() switch
                {
                   
                    "trưởng phòng" => Position.Manager,
                    "phó phòng" => Position.DeputyManager,
                    "nhân viên" => Position.Staff,
                    "thực tập sinh" => Position.Intern,
                    _ => Position.Staff
                };
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private static UserRole GetRoleFromPosition(Position position)
        {
            return position switch
            {
                Position.Admin => UserRole.Employee, // Default to Employee role
                Position.Manager => UserRole.HR,
                // Position.DeputyManager => UserRole.HR,
                _ => UserRole.Employee
            };
        }

        private bool EmployeeExists(int id)
        {
            return _context.Employees.Any(e => e.Id == id);
        }
    }
} 