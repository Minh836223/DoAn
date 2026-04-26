using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly GeminiService _geminiService;

        public SettingsController(ApplicationDbContext context, GeminiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        // GET: Admin/Settings
        public async Task<IActionResult> Index()
        {
            var settings = await _context.SystemSettings.ToListAsync();
            
            // Map settings to ViewBag for easy access in view
            ViewBag.SenderEmail = settings.FirstOrDefault(s => s.Key == "EmailSettings:SenderEmail")?.Value;
            ViewBag.Password = settings.FirstOrDefault(s => s.Key == "EmailSettings:Password")?.Value;
            
            // AI Settings
            ViewBag.GeminiApiKey = settings.FirstOrDefault(s => s.Key == "Gemini_ApiKey")?.Value;
            ViewBag.GeminiSystemPrompt = settings.FirstOrDefault(s => s.Key == "Gemini_SystemPrompt")?.Value;
            
            // Bank Settings
            ViewBag.BankName = settings.FirstOrDefault(s => s.Key == "BankName")?.Value;
            ViewBag.BankAccountNumber = settings.FirstOrDefault(s => s.Key == "BankAccountNumber")?.Value;
            ViewBag.BankAccountHolder = settings.FirstOrDefault(s => s.Key == "BankAccountHolder")?.Value;

            // Company Settings
            ViewBag.CompanyName = settings.FirstOrDefault(s => s.Key == "CompanyName")?.Value;
            ViewBag.CompanyAddress = settings.FirstOrDefault(s => s.Key == "CompanyAddress")?.Value;
            ViewBag.CompanyPhone = settings.FirstOrDefault(s => s.Key == "CompanyPhone")?.Value;

            return View();
        }

        // POST: Admin/Settings/UpdateEmailSettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEmailSettings(string senderEmail, string password)
        {
            await UpsertSetting("EmailSettings:SenderEmail", senderEmail, "Email gửi thông báo chính");
            await UpsertSetting("EmailSettings:Password", password, "Mật khẩu ứng dụng của Gmail");

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật cấu hình Email thành công!";
            
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Settings/UpdateAISettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAISettings(string apiKey, string systemPrompt)
        {
            await UpsertSetting("Gemini_ApiKey", apiKey, "Google Gemini API Key");
            await UpsertSetting("Gemini_SystemPrompt", systemPrompt, "Câu lệnh chỉ thị cho AI");

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật cấu hình AI thành công!";
            
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Settings/UpdateBankSettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBankSettings(string bankName, string accountNumber, string accountHolder)
        {
            await UpsertSetting("BankName", bankName, "Tên ngân hàng (vd: Vietcombank)");
            await UpsertSetting("BankAccountNumber", accountNumber, "Số tài khoản ngân bank");
            await UpsertSetting("BankAccountHolder", accountHolder, "Tên chủ tài khoản");

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật thông tin ngân hàng thành công!";
            
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Settings/UpdateCompanySettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCompanySettings(string companyName, string companyAddress, string companyPhone)
        {
            await UpsertSetting("CompanyName", companyName, "Tên trung tâm/công ty");
            await UpsertSetting("CompanyAddress", companyAddress, "Địa chỉ trụ sở chính");
            await UpsertSetting("CompanyPhone", companyPhone, "Số điện thoại hotline");

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật thông tin trung tâm thành công!";
            
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Settings/SyncAICourses
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncAICourses()
        {
            var courses = await _context.Courses
                .Include(c => c.CategoryRef)
                .ToListAsync();

            foreach (var course in courses)
            {
                // Tạo một bản tóm tắt dữ liệu cho AI dựa trên thông tin hiện có
                course.AI_SearchMap = $"Khóa học: {course.CourseName}. " +
                                     $"Danh mục: {course.CategoryRef?.CategoryName}. " +
                                     $"Mô tả: {course.Description}. " +
                                     $"Thẻ: {course.Tags}.";
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Đã đồng bộ dữ liệu AI cho {courses.Count} khóa học thành công!";
            
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Settings/CheckAIStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckAIStatus()
        {
            var result = await _geminiService.ListModelsAsync();
            return Json(new { success = true, data = result });
        }

        private async Task UpsertSetting(string key, string value, string description)
        {
            var setting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == key);
            if (setting == null)
            {
                _context.SystemSettings.Add(new SystemSetting 
                { 
                    Key = key, 
                    Value = value, 
                    Description = description 
                });
            }
            else
            {
                setting.Value = value;
                setting.Description = description;
            }
        }
    }
}
