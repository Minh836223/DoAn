using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace SmartTutor.Controllers
{
    public class ChatRequest
    {
        public string Message { get; set; } = "";
        public int? CourseId { get; set; }
    }

    public class AIChatController : Controller
    {
        private readonly GeminiService _geminiService;
        private readonly RecommendationService _recommendationService;
        private readonly ApplicationDbContext _context;

        public AIChatController(GeminiService geminiService, RecommendationService recommendationService, ApplicationDbContext context)
        {
            _geminiService = geminiService;
            _recommendationService = recommendationService;
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequest request)
        {
            string message = request.Message;
            int? courseId = request.CourseId;

            if (string.IsNullOrWhiteSpace(message)) return Json(new { success = false });

            // 1. Lấy thông tin User
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
            User? currentUser = null;
            if (userIdStr != null && int.TryParse(userIdStr, out int userId))
            {
                currentUser = await _context.Users.FindAsync(userId);
            }

            // 2. Lấy lịch sử chat (10 câu gần nhất)
            var history = currentUser != null 
                ? await _context.ChatHistories
                    .Where(h => h.UserID == currentUser.UserID)
                    .OrderByDescending(h => h.CreatedAt)
                    .Take(10)
                    .ToListAsync()
                : new List<ChatHistory>();

            // 3. Xây dựng ngữ cảnh (Context)
            string context = "";
            if (currentUser != null)
            {
                var profileParts = new List<string>();
                var missingParts = new List<string>();

                if (currentUser.Age.HasValue) profileParts.Add($"{currentUser.Age} tuổi");
                else missingParts.Add("Độ tuổi");

                if (!string.IsNullOrEmpty(currentUser.Occupation)) profileParts.Add(currentUser.Occupation);
                else missingParts.Add("Nghề nghiệp");

                if (profileParts.Any())
                    context += $"THÔNG TIN HỌC VIÊN HIỆN TẠI: {string.Join(", ", profileParts)}.\n";
                
                if (missingParts.Any())
                    context += $"THÔNG TIN HỒ SƠ CÒN THIẾU: {string.Join(", ", missingParts)} (Hãy hỏi người dùng nếu cần tư vấn).\n";

                // --- MỚI: Lấy danh sách khóa học đã đăng ký ---
                var enrolledCourseNames = await _context.Enrollments
                    .Where(e => e.StudentID == currentUser.UserID && e.Status == EnrollmentStatus.Active)
                    .Include(e => e.Course)
                    .Select(e => e.Course.CourseName)
                    .ToListAsync();
                
                if (enrolledCourseNames.Any())
                    context += $"CÁC KHÓA HỌC ĐÃ ĐĂNG KÝ: {string.Join(", ", enrolledCourseNames)}.\n";
            }

            // --- MỚI: Xử lý cho GIẢNG VIÊN ---
            UserRole currentRole = currentUser?.Role ?? UserRole.Student;
            if (currentRole == UserRole.Instructor)
            {
                var instructorProfile = await _context.Instructors
                    .Include(i => i.CourseAssignments)
                        .ThenInclude(ca => ca.Course)
                            .ThenInclude(c => c.Orders)
                    .FirstOrDefaultAsync(i => i.UserID == currentUser.UserID);

                if (instructorProfile != null)
                {
                    var assignedCourseIds = instructorProfile.CourseAssignments
                        .Where(ca => ca.Status == AssignmentStatus.Accepted)
                        .Select(ca => ca.CourseID)
                        .ToList();

                    // 1. Tính toán thu nhập & Số học viên
                    decimal totalIncome = 0;
                    int totalStudents = 0;
                    foreach (var ca in instructorProfile.CourseAssignments.Where(ca => ca.Status == AssignmentStatus.Accepted))
                    {
                        var completedOrders = ca.Course.Orders.Where(o => o.PaymentStatus == PaymentStatus.Completed).ToList();
                        totalIncome += completedOrders.Sum(o => o.TotalPrice) * (ca.CommissionRate / 100m);
                        totalStudents += completedOrders.Count;
                    }

                    // 2. Tính toán bài tập & điểm số
                    var assignments = await _context.StudentAssignments
                        .Where(sa => assignedCourseIds.Contains(sa.Lesson.CourseID))
                        .ToListAsync();
                    
                    var allSubmissions = await _context.Submissions
                        .Where(s => assignments.Select(a => a.AssignmentID).Contains(s.AssignmentID))
                        .ToListAsync();

                    int pendingSubmissions = allSubmissions.Count(s => s.Grade == null);
                    decimal avgGrade = allSubmissions.Where(s => s.Grade.HasValue).Any() 
                        ? (decimal)allSubmissions.Where(s => s.Grade.HasValue).Average(s => (double)s.Grade!.Value) 
                        : 0;

                    context += "\n--- NGỮ CẢNH HỆ THỐNG (Dành cho Giảng viên) ---\n" +
                               $"- Tổng số học viên đang quản lý: {totalStudents}\n" +
                               $"- Thu nhập cộng dồn (tháng này): {totalIncome:N0} VNĐ\n" +
                               $"- Số bài tập học viên chưa chấm: {pendingSubmissions}\n" +
                               $"- Điểm trung bình của các lớp: {avgGrade:N1}/10\n" +
                               $"- Tổng số khóa học đang dạy: {assignedCourseIds.Count}\n";

                    if (instructorProfile.CourseAssignments.Any(ca => ca.Status == AssignmentStatus.Accepted))
                    {
                        var courseInfo = instructorProfile.CourseAssignments
                            .Where(ca => ca.Status == AssignmentStatus.Accepted)
                            .Select(ca => $"- {ca.Course.CourseName} (Mã: {ca.Course.CourseCode})")
                            .ToList();
                        context += $"CHI TIẾT CÁC LỚP CỦA BẠN:\n{string.Join("\n", courseInfo)}\n";
                    }
                }
            }

            if (courseId.HasValue)
            {
                var course = await _context.Courses.FindAsync(courseId.Value);
                if (course != null)
                    context += $"Học viên đang xem khóa học: {course.CourseName} (Mã: {course.CourseCode}). Mô tả: {course.Description}.\n";
            }

            // --- MỚI: Cung cấp danh sách TẤT CẢ khóa học hiện có để AI không ảo tưởng ---
            var allAvailableCourses = await _context.Courses
                .Where(c => c.IsActive)
                .Select(c => c.CourseName)
                .ToListAsync();
            
            if (allAvailableCourses.Any())
                context += $"\nDANH SÁCH KHÓA HỌC THỰC TẾ TRÊN HỆ THỐNG (Chỉ được tư vấn trong danh sách này):\n- {string.Join("\n- ", allAvailableCourses)}\n";

            // 4. Gọi AI để lấy câu trả lời (Truyền thêm Role)
            var aiResponse = await _geminiService.GenerateResponseAsync(message, context, history, currentRole);

            // 5. Xử lý các Tag thông minh từ AI
            object? recommendedCourses = null;
            string finalReply = aiResponse;

            // --- A. Cập nhật hồ sơ ---
            var profileMatch = System.Text.RegularExpressions.Regex.Match(aiResponse, @"\[UPDATE_PROFILE: Age=(\d+)?,?\s*Occupation=([^\]]+)?\]");
            if (profileMatch.Success && currentUser != null)
            {
                if (int.TryParse(profileMatch.Groups[1].Value, out int age)) currentUser.Age = age;
                var occ = profileMatch.Groups[2].Value.Trim();
                if (!string.IsNullOrEmpty(occ) && occ != "null") currentUser.Occupation = occ;
                
                _context.Users.Update(currentUser);
                await _context.SaveChangesAsync();
            }

            // --- B. Gợi ý khóa học thông minh ---
            var recommendMatch = System.Text.RegularExpressions.Regex.Match(aiResponse, @"\[RECOMMEND:\s*([^\]]+)\]");
            if (recommendMatch.Success)
            {
                var topic = recommendMatch.Groups[1].Value.Trim();
                var courses = await _recommendationService.GetAIRecommendationsAsync(topic, context);
                recommendedCourses = courses.Select(c => new { 
                    c.CourseID, 
                    c.CourseName, 
                    c.Price, 
                    c.Thumbnail 
                }).ToList();
            }
            else
            {
                // MỞ RỘNG: Kiểm tra cả từ khóa trong tin nhắn và sự xuất hiện của tên khóa học trong câu trả lời
                var lowercaseMsg = message.ToLower();
                bool isAskingForAdvice = lowercaseMsg.Contains("gợi ý") || lowercaseMsg.Contains("tư vấn") || 
                                       lowercaseMsg.Contains("khóa học") || lowercaseMsg.Contains("nên học") ||
                                       lowercaseMsg.Contains("tiếp theo") || lowercaseMsg.Contains("giới thiệu");
                
                if (isAskingForAdvice || allAvailableCourses.Any(cName => finalReply.Contains(cName, StringComparison.OrdinalIgnoreCase)))
                {
                    // Fallback: Tìm gợi ý dựa trên chủ đề của tin nhắn hoặc câu trả lời
                    var searchTopic = isAskingForAdvice ? message : finalReply;
                    var courses = await _recommendationService.GetAIRecommendationsAsync(searchTopic, context);
                    recommendedCourses = courses.Select(c => new { 
                        c.CourseID, 
                        c.CourseName, 
                        c.Price, 
                        c.Thumbnail 
                    }).ToList();
                }
            }

            // --- C. DẬP TẮT DẤU SAO (**) VÀ DỌN DẸP ---
            // Manual fallback: Xóa tất cả dấu ** nếu AI cố tình dùng
            finalReply = finalReply.Replace("**", "");
            
            finalReply = System.Text.RegularExpressions.Regex.Replace(finalReply, @"\[UPDATE_PROFILE:.*?\]", "").Trim();
            finalReply = System.Text.RegularExpressions.Regex.Replace(finalReply, @"\[RECOMMEND:.*?\]", "").Trim();

            // 6. Lưu lịch sử chat
            if (currentUser != null)
            {
                var historyRecord = new ChatHistory
                {
                    UserID = currentUser.UserID,
                    CourseID = courseId,
                    Question = message,
                    Answer = finalReply,
                    CreatedAt = DateTime.Now
                };
                _context.ChatHistories.Add(historyRecord);
                await _context.SaveChangesAsync();
            }

            return Json(new { 
                success = true, 
                reply = finalReply, 
                recommendations = recommendedCourses 
            });
        }
    }
}
