using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Models;
using System.Security.Claims;
using System.Diagnostics; // Thêm để sử dụng Debug

namespace MyWeb.Controllers
{
    [Authorize]
    public class LeaveRequestsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<LeaveRequestsController> _logger; // Thêm logger

        public LeaveRequestsController(AppDbContext context, ILogger<LeaveRequestsController> logger) // Thêm logger vào constructor
        {
            _context = context;
            _logger = logger;
        }

        // Danh sách yêu cầu của nhân viên
            public async Task<IActionResult> Index(DateTime? filterDate)
        {
            var employeeIdStr = User.FindFirstValue("EmployeeId");
            if (!int.TryParse(employeeIdStr, out int employeeId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var requests = _context.LeaveRequests
                .Include(lr => lr.Employee)
                .Include(lr => lr.Approver)
                .Where(lr => lr.EmployeeId == employeeId)
                .AsQueryable();

            if (filterDate.HasValue)
            {
                requests = requests.Where(r => r.Date.Date == filterDate.Value.Date);
            }
            
            var leaveRequests = await requests
                .OrderByDescending(lr => lr.CreatedAt)
                .ToListAsync();

            _logger.LogInformation($"Fetched {leaveRequests.Count} leave requests for employee {employeeId} with filterDate: {filterDate}");

            ViewData["filterDate"] = filterDate?.ToString("yyyy-MM-dd"); // Giữ lại ngày lọc trong View

            return View(leaveRequests);
        }

        // Trang tạo yêu cầu mới
        public IActionResult Create()
        {
            // Log toàn bộ claims
            _logger.LogInformation("All User Claims:");
            foreach (var claim in User.Claims)
            {
                _logger.LogInformation($"Claim Type: {claim.Type}, Claim Value: {claim.Value}");
            }

            // Kiểm tra EmployeeId
            var employeeIdStr = User.FindFirstValue("EmployeeId");
            var username = User.FindFirstValue(ClaimTypes.Name);
            
            _logger.LogInformation($"Current User - EmployeeId: {employeeIdStr}, Username: {username}");

            // Kiểm tra xem có thể lấy được Employee không
            try 
            {
                var employee = _context.Employees
                    .FirstOrDefault(e => e.Id == (employeeIdStr != null ? int.Parse(employeeIdStr) : 0));
                
                _logger.LogInformation(employee != null 
                    ? $"Employee found: {employee.FullName}, Department: {employee.Department?.Name}" 
                    : "No employee found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking employee");
            }

            return View();
        }
        //
      

//
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LeaveRequest leaveRequest)
        {
            // Log toàn bộ claims
            _logger.LogInformation("All User Claims during Create:");
            foreach (var claim in User.Claims)
            {
                _logger.LogInformation($"Claim Type: {claim.Type}, Claim Value: {claim.Value}");
            }

            var employeeIdStr = User.FindFirstValue("EmployeeId");
            _logger.LogInformation($"Creating Leave Request - EmployeeId from Claims: {employeeIdStr}");

            if (string.IsNullOrEmpty(employeeIdStr))
            {
                _logger.LogError("No EmployeeId found in claims");
                ModelState.AddModelError("", "Không xác định được thông tin nhân viên");
                return View(leaveRequest);
            }

            if (!int.TryParse(employeeIdStr, out int employeeId))
            {
                _logger.LogError($"Cannot parse EmployeeId: {employeeIdStr}");
                ModelState.AddModelError("", "Không thể xác định mã nhân viên");
                return View(leaveRequest);
            }

            // Kiểm tra xem nhân viên có tồn tại không
            var currentEmployee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            if (currentEmployee == null)
            {
                _logger.LogError($"No employee found with ID {employeeId}");
                ModelState.AddModelError("", "Không tìm thấy thông tin nhân viên");
                return View(leaveRequest);
            }

            // Log trạng thái ModelState
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("ModelState is invalid");
                foreach (var modelState in ModelState.Values)
                {
                    foreach (var error in modelState.Errors)
                    {
                        _logger.LogWarning($"Validation Error: {error.ErrorMessage}");
                    }
                }
                return View(leaveRequest);
            }

            try 
            {
                // Kiểm tra xem đã có yêu cầu cho ngày này chưa
                var existingRequest = await _context.LeaveRequests
                    .FirstOrDefaultAsync(lr => 
                        lr.EmployeeId == employeeId && 
                        lr.Date.Date == leaveRequest.Date.Date);

                if (existingRequest != null)
                {
                    _logger.LogWarning($"Existing leave request found for employee {employeeId} on {leaveRequest.Date.Date}");
                    ModelState.AddModelError("Date", "Bạn đã gửi yêu cầu cho ngày này rồi.");
                    return View(leaveRequest);
                }

                // Lấy thông tin người quản lý (trưởng phòng)
                var employee = await _context.Employees
                    .Include(e => e.Department)
                    .FirstOrDefaultAsync(e => e.Id == employeeId);

                if (employee == null || employee.Department == null)
                {
                    _logger.LogError($"Employee {employeeId} or department not found");
                    ModelState.AddModelError("", "Không tìm thấy thông tin nhân viên hoặc phòng ban.");
                    return View(leaveRequest);
                }

                _logger.LogInformation($"Creating leave request for employee {employee.FullName} in department {employee.Department.Name}");

                // Tìm trưởng phòng để phê duyệt
                var departmentManager = await _context.Employees
                    .FirstOrDefaultAsync(e => 
                        e.DepartmentId == employee.DepartmentId && 
                        (e.Position == Position.Manager || e.Position == Position.DeputyManager));

                // Nếu không tìm thấy trưởng phòng, tìm admin để phê duyệt
                if (departmentManager == null)
                {
                    departmentManager = await _context.Employees
                        .FirstOrDefaultAsync(e => e.Position == Position.Admin);
                    
                    _logger.LogWarning("No department manager found. Using admin as approver.");
                }

                // Log thông tin người phê duyệt
                _logger.LogInformation($"Approver found: {departmentManager?.FullName ?? "No approver"}");

                leaveRequest.EmployeeId = employeeId;
                leaveRequest.ApproverId = departmentManager?.Id;
                leaveRequest.Status = LeaveRequestStatus.Pending;

                _context.LeaveRequests.Add(leaveRequest);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Leave request created successfully. ID: {leaveRequest.Id}, Approver ID: {leaveRequest.ApproverId}");

                TempData["Message"] = "Yêu cầu của bạn đã được gửi. Vui lòng chờ phê duyệt.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating leave request for employee {employeeId}");
                ModelState.AddModelError("", "Có lỗi xảy ra khi tạo yêu cầu. Vui lòng thử lại.");
                return View(leaveRequest);
            }
        }

        
        // Danh sách yêu cầu chờ phê duyệt (dành cho trưởng phòng)
 [Authorize(Roles = "HR,Admin")]
public async Task<IActionResult> Approval(DateTime? filterDate)
{
    var employeeIdStr = User.FindFirstValue("EmployeeId");
    if (!int.TryParse(employeeIdStr, out int managerId))
    {
        return RedirectToAction("Login", "Auth");
    }

    var currentEmployee = await _context.Employees
        .FirstOrDefaultAsync(e => e.Id == managerId);

    if (currentEmployee == null)
    {
        return RedirectToAction("Login", "Auth");
    }

    // 🔧 Đổi kiểu ở đây thành IQueryable để tránh lỗi
    IQueryable<LeaveRequest> leaveRequestsQuery = _context.LeaveRequests
        .Include(lr => lr.Employee)
            .ThenInclude(e => e.Department)
        .Include(lr => lr.Approver);

    // ❗️Chỉ lọc nếu không phải Admin
  if (!User.IsInRole("Admin"))
    {
        leaveRequestsQuery = leaveRequestsQuery
            .Where(lr => lr.ApproverId == managerId);
    }

    if (filterDate.HasValue)
    {
        leaveRequestsQuery = leaveRequestsQuery
            .Where(lr => lr.Date.Date == filterDate.Value.Date);
    }
    leaveRequestsQuery = leaveRequestsQuery
        .Where(lr => lr.Date.Date >= DateTime.Today);
    var leaveRequests = await leaveRequestsQuery
        .OrderByDescending(lr => lr.CreatedAt)
        .ToListAsync();

    ViewData["filterDate"] = filterDate?.ToString("yyyy-MM-dd");
    // Nếu báo sai, có thể do trường Status là enum chứ không phải string.
    // Hãy sửa lại so sánh với giá trị enum LeaveRequestStatus.Pending:
    // Đảm bảo chỉ lấy các yêu cầu đang chờ phê duyệt (Pending)
    // Đưa các đơn chưa phê duyệt (Pending) lên trên, các đơn đã phê duyệt xuống dưới
    leaveRequests = leaveRequests
        .OrderBy(lr => lr.Status == LeaveRequestStatus.Pending ? 0 : 1)
        .ThenByDescending(lr => lr.CreatedAt)
        .ToList();
    var pendingCount = _context.LeaveRequests
        .Where(r => r.Status == LeaveRequestStatus.Pending)
        .Count();
    ViewBag.PendingRequestCount = pendingCount;

    return View(leaveRequests);
}




        // Phê duyệt yêu cầu
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "HR,Admin")]
        public async Task<IActionResult> ApproveRequest(int id, bool isApproved, string? notes)
        {
            var employeeIdStr = User.FindFirstValue("EmployeeId");
            if (!int.TryParse(employeeIdStr, out int managerId))
            {
                _logger.LogWarning("No manager ID found in claims");
                return RedirectToAction("Login", "Auth");
            }

            var leaveRequest = await _context.LeaveRequests
                .Include(lr => lr.Employee)
                .FirstOrDefaultAsync(lr => lr.Id == id);

            if (leaveRequest == null)
            {
                _logger.LogError($"Leave request with ID {id} not found");
                return NotFound();
            }

            // Kiểm tra quyền phê duyệt
            var currentEmployee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Id == managerId);

            _logger.LogInformation($"Approving leave request. Request ID: {id}, Approver: {currentEmployee?.FullName}, Approved: {isApproved}");

            // Nếu không phải admin, kiểm tra xem có phải người phê duyệt không
            if (currentEmployee.Position != Position.Admin && 
                leaveRequest.ApproverId != managerId)
            {
                _logger.LogWarning($"Unauthorized approval attempt. Current employee {managerId} is not the assigned approver {leaveRequest.ApproverId}");
                return Forbid();
            }

            leaveRequest.Status = isApproved ? LeaveRequestStatus.Approved : LeaveRequestStatus.Rejected;
            leaveRequest.ApprovedDate = DateTime.UtcNow;
            leaveRequest.ApprovalNotes = notes;
            leaveRequest.ApproverId = managerId; // Cập nhật người phê duyệt

            // Nếu được phê duyệt, cập nhật điểm danh
            if (isApproved)
            {
                var attendance = await _context.Attendances
                    .FirstOrDefaultAsync(a => 
                        a.EmployeeId == leaveRequest.EmployeeId && 
                        a.Date.Date == leaveRequest.Date.Date);

                if (attendance == null)
                {
                    attendance = new Attendance
                    {
                        EmployeeId = leaveRequest.EmployeeId,
                        Date = leaveRequest.Date,
                        HasPermission = true,
                        Status = leaveRequest.GetAttendanceStatus()
                    };
                    _context.Attendances.Add(attendance);
                    _logger.LogInformation($"Created new attendance record for employee {leaveRequest.EmployeeId} on {leaveRequest.Date}");
                }
                else
                {
                    attendance.HasPermission = true;
                    attendance.Status = leaveRequest.GetAttendanceStatus();
                    _logger.LogInformation($"Updated existing attendance record for employee {leaveRequest.EmployeeId} on {leaveRequest.Date}");
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Leave request {id} processed. Status: {leaveRequest.Status}");

            TempData["Message"] = isApproved 
                ? "Yêu cầu đã được phê duyệt." 
                : "Yêu cầu đã bị từ chối.";

            return RedirectToAction(nameof(Approval));
        }
    }
}