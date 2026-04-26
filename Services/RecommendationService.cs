using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Services
{
    public class RecommendationService
    {
        private readonly ApplicationDbContext _context;
        private readonly GeminiService _geminiService;

        public RecommendationService(ApplicationDbContext context, GeminiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        // --- NEW: AI-POWERED RECOMMENDATION --- 
        public async Task<List<Course>> GetAIRecommendationsAsync(string userQuery, string userProfile = "", int limit = 3)
        {
            // 1. Lấy mô tả "AI_SearchMap" của tất cả các khóa học đang hoạt động
            var courses = await _context.Courses
                .Include(c => c.CategoryRef)
                .Where(c => c.IsActive)
                .Select(c => new { c.CourseID, c.CourseName, c.AI_SearchMap, CategoryName = c.CategoryRef.CategoryName })
                .ToListAsync();

            if (!courses.Any()) return new List<Course>();

            // 2. Xây dựng ngữ cảnh danh mục cho AI
            var courseCatalog = string.Join("\n", courses.Select(c => 
                $"- ID: {c.CourseID} | Tên: {c.CourseName} | Danh mục: {c.CategoryName} | Mô tả chuyên sâu: {c.AI_SearchMap}"));

            var profileContext = string.IsNullOrEmpty(userProfile) ? "" : $"\nHỒ SƠ NGƯỜI DÙNG: {userProfile}\n";

            var prompt = $"Dựa trên yêu cầu học tập: \"{userQuery}\" {profileContext}\n\n" +
                         "Hãy chọn ra các khóa học THỰC SỰ PHÙ HỢP nhất từ danh sách phía dưới. " +
                         "\nQUY TẮC NGHIÊM NGẶT:" +
                         "\n- Số lượng: Chọn tối thiểu 1 và TỐI ĐA 3 khóa học. Nếu chỉ có 1 hoặc 2 khóa phù hợp thì CHỈ lấy bấy nhiêu, không lấy thêm cho đủ số lượng." +
                         "\n- Độ chính xác: CHỈ chọn những khóa học mà tên hoặc nội dung thực sự liên quan đến yêu cầu. KHÔNG chọn các khóa học 'gần giống' nếu nó không giải quyết được nhu cầu người học." +
                         "\n- Định dạng: CHỈ TRẢ VỀ DANH SÁCH ID, CÁCH NHAU BẰNG DẤU PHẨY (Ví dụ: 1,5). Nếu không có khóa nào phù hợp 100%, hãy trả về chuỗi 'NULL'." +
                         "\n\nDANH SÁCH KHÓA HỌC:\n" +
                         courseCatalog;

            // 3. Gọi Gemini để lấy danh sách ID tối ưu nhất
            var response = await _geminiService.GenerateResponseAsync(prompt);
            
            if (string.IsNullOrWhiteSpace(response) || response.Trim().ToUpper() == "NULL")
                return new List<Course>();

            // 4. Phân tích kết quả ID bằng Regex (Lấy tất cả các con số)
            var matches = System.Text.RegularExpressions.Regex.Matches(response, @"\d+");
            var recommendedIds = matches
                .Select(m => int.TryParse(m.Value, out int id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (!recommendedIds.Any()) return new List<Course>();

            return await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Where(c => recommendedIds.Contains(c.CourseID))
                .ToListAsync();
        }

        // --- EXISTING METHODS (UNCHANGED) ---
        public async Task<List<Course>> GetRelatedCoursesAsync(int categoryId, int excludeCourseId, int limit = 3)
        {
            return await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Where(c => c.IsActive && c.CategoryID == categoryId && c.CourseID != excludeCourseId)
                .OrderByDescending(c => c.Orders.Count) // Rank by popularity
                .Take(limit)
                .ToListAsync();
        }

        // Get Top 3 Recommended Courses for a specific student based on their enrolled categories (For Dashboard)
        public async Task<List<Course>> GetRecommendationsForStudentAsync(int studentId, int limit = 3)
        {
            // Find categories the student is already learning
            var enrolledCategoryIds = await _context.Enrollments
                .Where(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active)
                .Select(e => e.Course.CategoryID)
                .Distinct()
                .ToListAsync();

            // Find courses in those categories that the student hasn't enrolled in yet
            var recommendations = await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Where(c => c.IsActive 
                            && enrolledCategoryIds.Contains(c.CategoryID) 
                            && !c.Enrollments.Any(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active))
                .OrderByDescending(c => c.Orders.Count) // Rank by popularity
                .Take(limit)
                .ToListAsync();

            // Fallback: If no recommendations found based on history, return most popular global courses
            if (!recommendations.Any())
            {
                recommendations = await _context.Courses
                    .Include(c => c.CategoryRef)
                    .Include(c => c.CourseDiscounts)
                    .Where(c => c.IsActive && !c.Enrollments.Any(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active))
                    .OrderByDescending(c => c.Orders.Count)
                    .Take(limit)
                    .ToListAsync();
            }

            return recommendations;
        }
    }
}
