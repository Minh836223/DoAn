using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.ViewModels;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SmartTutor.Controllers
{
    /// <summary>
    /// Cổng đăng nhập nội bộ dành riêng cho Admin và Giảng viên.
    /// Không cho phép đăng ký tự do. Chỉ account Admin/Instructor mới được lọt vào.
    /// </summary>
    public class PortalController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PortalController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Portal/Login
        [HttpGet]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin") || User.IsInRole("Instructor"))
                    return RedirectToPortalHome();
                
                // Nếu là Học viên thì đăng xuất để hiện form Admin
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Portal/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

            // Kiểm tra mật khẩu
            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            // Chặn: Chỉ Admin và Instructor mới được dùng cổng này
            if (user.Role != UserRole.Admin && user.Role != UserRole.Instructor)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản của bạn không có quyền truy cập vào cổng quản trị.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email),
                new Claim("FullName", user.FullName),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("UserId", user.UserID.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            // Dội thẳng vào Dashboard tương ứng
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            if (user.Role == UserRole.Admin)
                return RedirectToAction("Index", "Dashboard");
            if (user.Role == UserRole.Instructor)
                return RedirectToAction("Index", "Instructor");

            return RedirectToAction(nameof(Login));
        }

        // POST: /Portal/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        // Helper: Điều hướng về Dashboard đúng theo vai trò
        private IActionResult RedirectToPortalHome()
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Dashboard");
            if (User.IsInRole("Instructor"))
                return RedirectToAction("Index", "Instructor");
            return RedirectToAction(nameof(Login));
        }

        // GET: /Portal/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword() => View();

        // POST: /Portal/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email
                && (u.Role == UserRole.Admin || u.Role == UserRole.Instructor));
            if (user == null)
            {
                ViewBag.Message = "Nếu email tồn tại trong hệ thống, link đặt lại mật khẩu đã được tạo.";
                return View();
            }

            user.PasswordResetToken = Guid.NewGuid().ToString("N");
            user.PasswordResetTokenExpiry = DateTime.Now.AddMinutes(30);
            await _context.SaveChangesAsync();

            var resetLink = Url.Action("ResetPassword", "Portal", new { token = user.PasswordResetToken }, Request.Scheme);
            ViewBag.ResetLink = resetLink;
            ViewBag.Message = "Link đặt lại mật khẩu (demo):";
            return View();
        }

        // GET: /Portal/ResetPassword
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string token)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.PasswordResetToken == token && u.PasswordResetTokenExpiry > DateTime.Now);
            if (user == null)
            {
                ViewBag.Error = "Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return View();
            }
            ViewBag.Token = token;
            return View();
        }

        // POST: /Portal/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string token, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                ViewBag.Token = token;
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.PasswordResetToken == token && u.PasswordResetTokenExpiry > DateTime.Now);
            if (user == null)
            {
                ViewBag.Error = "Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return View();
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.PasswordResetToken = null;
            user.PasswordResetTokenExpiry = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }
    }
}
