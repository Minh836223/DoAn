using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Instructor
{
    [Authorize(Roles = "Instructor")]
    public class InstructorDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InstructorDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<int?> GetCurrentInstructorId()
        {
            var userEmail = User.Identity?.Name;
            var user = await _context.Users
                .Include(u => u.InstructorProfile)
                .FirstOrDefaultAsync(u => u.Email == userEmail);
            
            return user?.InstructorProfile?.InstructorID;
        }

        // GET: InstructorDashboard/Assignments (I03, I04: View Assignments and Submissions)
        public async Task<IActionResult> Assignments()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null) return NotFound("Instructor profile not found.");

            // Get courses assigned to this instructor
            var assignedCourseIds = await _context.CourseAssignments
                .Where(ca => ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted)
                .Select(ca => ca.CourseID)
                .ToListAsync();

            // Get assignments for lessons in those courses
            var assignments = await _context.StudentAssignments
                .Include(sa => sa.Lesson)
                .ThenInclude(l => l.Course)
                .Where(sa => assignedCourseIds.Contains(sa.Lesson.CourseID))
                .OrderByDescending(sa => sa.Deadline)
                .ToListAsync();

            return View(assignments);
        }

        // GET: InstructorDashboard/Submissions/5 (I04: View Submissions for a specific assignment)
        public async Task<IActionResult> Submissions(int id)
        {
            var assignment = await _context.StudentAssignments
                .Include(a => a.QuizQuestions)
                .FirstOrDefaultAsync(a => a.AssignmentID == id);

            if (assignment == null) return NotFound();

            var submissions = await _context.Submissions
                .Include(s => s.Student)
                .Where(s => s.AssignmentID == id)
                .OrderByDescending(s => s.SubmissionDate)
                .ToListAsync();
            
            ViewBag.Assignment = assignment;
            return View(submissions);
        }

        // POST: InstructorDashboard/GradeSubmission (I05: Grade and Feedback)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GradeSubmission(int submissionId, decimal grade, string feedback)
        {
            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a.QuizQuestions)
                .FirstOrDefaultAsync(s => s.SubmissionID == submissionId);

            if (submission != null)
            {
                // Bảo vệ: Nếu là bài trắc nghiệm (Tự động chấm) thì không cho giảng viên sửa điểm tay
                if ((int)submission.Assignment.Type != 1 || submission.Assignment.QuizQuestions.Any()) 
                {
                    TempData["Error"] = "⛔ Lỗi: Bài tập trắc nghiệm được chấm tự động, không thể nhập điểm thủ công.";
                    return RedirectToAction(nameof(Submissions), new { id = submission.AssignmentID });
                }

                submission.Grade = grade;
                submission.Feedback = feedback;
                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Đã lưu điểm và nhận xét thành công!";
            }

            return RedirectToAction(nameof(Submissions), new { id = submission?.AssignmentID });
        }

        // GET: InstructorDashboard/IncomeReport (I08)
        public async Task<IActionResult> IncomeReport()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null) return NotFound("Instructor profile not found.");

            // Calculate income based on completed orders for courses assigned to this instructor
            var assignments = await _context.CourseAssignments
                .Include(ca => ca.Course)
                .ThenInclude(c => c.Orders)
                .Where(ca => ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted)
                .ToListAsync();

            // Lấy tên giảng viên
            var userEmail = User.Identity?.Name;
            var instructor = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == userEmail);

            decimal totalIncome = 0;
            int totalStudents = 0;

            var incomeDetails = new List<IncomeDetailViewModel>();
            foreach (var ca in assignments)
            {
                var completedOrders = ca.Course.Orders.Where(o => o.PaymentStatus == PaymentStatus.Completed).ToList();
                var courseRevenue = completedOrders.Sum(o => o.TotalPrice);
                var earning = courseRevenue * (ca.CommissionRate / 100m);
                totalIncome += earning;
                totalStudents += completedOrders.Count;
                incomeDetails.Add(new IncomeDetailViewModel
                {
                    CourseName = ca.Course.CourseName,
                    Thumbnail = ca.Course.Thumbnail,
                    TotalOrders = completedOrders.Count,
                    CourseRevenue = courseRevenue,
                    CommissionRate = ca.CommissionRate,
                    Earnings = earning
                });
            }
            incomeDetails = incomeDetails.OrderByDescending(x => x.Earnings).ToList();

            // Data cho biểu đồ (top 6 khóa doanh thu cao nhất)
            var chartLabels = incomeDetails.Take(6).Select(x =>
                x.CourseName.Length > 18 ? x.CourseName.Substring(0, 18) + "..." : x.CourseName).ToList();
            var chartData = incomeDetails.Take(6).Select(x => x.Earnings).ToList();
            var maxEarning = incomeDetails.Any() ? incomeDetails.Max(x => x.Earnings) : 1;

            ViewBag.TotalIncome = totalIncome;
            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalCourses = assignments.Count;
            ViewBag.InstructorName = instructor?.FullName ?? "Giảng viên";
            ViewBag.MaxEarning = maxEarning;
            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(chartLabels);
            ViewBag.ChartData = System.Text.Json.JsonSerializer.Serialize(chartData);

            return View(incomeDetails);
        }
    }
}
