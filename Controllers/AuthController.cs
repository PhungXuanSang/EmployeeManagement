using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace MyWeb.Controllers
{
    public class AuthController : Controller
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        // Hiển thị form đăng nhập
        [HttpGet]
        public IActionResult Login()
        {
            // Sửa thành kiểm tra nghiêm ngặt
            if (HttpContext.User.Identity?.IsAuthenticated ?? false)
            {
                  TempData["SuccessMessage"] = "Đăng nhập thành công!";
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // Xử lý đăng nhập
        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model, string returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Username == model.Username);
            try
            {
                if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
                {
                    ModelState.AddModelError("", "Sai tên đăng nhập hoặc mật khẩu.");
                    return View(model);
                }
            }
            catch (Exception e)
            {

                return View(model);
            }

            // // Kiểm tra tài khoản và mật khẩu
            // if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            // {
            //     ModelState.AddModelError("", "Sai tên đăng nhập hoặc mật khẩu.");
            //     return View(model);
            // }

            // Tạo claims với quyền Admin/User
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                // new Claim(ClaimTypes.Role, user.IsAdmin ? "Admin" : "User"),
                new Claim(ClaimTypes.Role, user.Role.ToString()), // Sử dụng Role enum
                new Claim("EmployeeId", user.EmployeeId.ToString()) // Thêm dòng này
            };

            await HttpContext.SignInAsync(
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                new AuthenticationProperties { IsPersistent = true }
            );

            // Thêm log kiểm tra
            Console.WriteLine($"User {user.Username} authenticated. Claims count: {claims.Count}");
            
            // Xử lý ReturnUrl
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl); // Quay lại trang yêu cầu ban đầu
            }
            
            return RedirectToAction("Index", "Home"); // Mặc định
        }

        // Đăng xuất
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        // Hiển thị form đổi mật khẩu
        [HttpGet]
        public IActionResult ChangePassword()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return RedirectToAction("Login");
            }

            return View(new ChangePasswordViewModel());
        }

        // Xử lý đổi mật khẩu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var username = User.Identity?.Name;
            var user = await _context.UserAccounts.FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            if (!BCrypt.Net.BCrypt.Verify(model.CurrentPassword, user.PasswordHash))
            {
                ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng");
                return View(model);
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["Message"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Index", "Home");
        }
    }
}
