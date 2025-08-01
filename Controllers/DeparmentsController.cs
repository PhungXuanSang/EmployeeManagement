
namespace MyWeb.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using MyWeb.Data;
    using MyWeb.Models;
    [Authorize(Roles = "Admin,HR")]
    public class DepartmentsController : Controller
    {
        private readonly AppDbContext _context;

        public DepartmentsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Departments

        public async Task<IActionResult> Index()
        {
            var departments = await _context.Departments
                .Include(d => d.Employees) // Assuming you want to include employees in the department
                .OrderBy(d => d.Name)
            .ToListAsync();
            return View(departments);
        }
        // POST: Create a new department
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department department)
        {
            if (ModelState.IsValid)
            {
                _context.Departments.Add(department);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Department created successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(department);
        }        
        // Other actions like Create, Edit, Delete can be added here
    }


}