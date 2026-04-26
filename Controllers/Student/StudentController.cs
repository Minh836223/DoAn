using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Student
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RecommendationService _recommendationService;

        public StudentController(ApplicationDbContext context, RecommendationService recommendationService)
        {
            _context = context;
            _recommendationService = recommendationService;
        }

        private int GetCurrentUserId()
        {
            var userIdStr = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            return int.Parse(userIdStr ?? "0");
        }

        // GET: Student/Checkout/5 (S05)
        public async Task<IActionResult> Checkout(int courseId)
        {
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            var studentId = GetCurrentUserId();
            
            // Check if already ordered
            var existingOrder = await _context.Orders
                .FirstOrDefaultAsync(o => o.StudentID == studentId && o.CourseID == courseId);

            if (existingOrder != null)
            {
                if (existingOrder.PaymentStatus == PaymentStatus.Completed)
                {
                    TempData["Message"] = "Bạn đã sở hữu khóa học này.";
                    return RedirectToAction(nameof(MyLearning));
                }

                // Nếu đã có đơn hàng chưa thanh toán, vẫn cho phép xem tiếp trang xác nhận
                var existingSettings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
                ViewBag.BankName = existingSettings.ContainsKey("BankName") ? existingSettings["BankName"] : "Chưa cấu hình";
                ViewBag.BankAccountNumber = existingSettings.ContainsKey("BankAccountNumber") ? existingSettings["BankAccountNumber"] : "Chưa cấu hình";
                ViewBag.BankAccountHolder = existingSettings.ContainsKey("BankAccountHolder") ? existingSettings["BankAccountHolder"] : "Chưa cấu hình";

                return View("CheckoutConfirm", existingOrder);
            }

            // KIỂM TRA SĨ SỐ TRƯỚC KHI TẠO ĐƠN HÀNG MỚI
            var currentEnrollmentCount = await _context.Enrollments
                .CountAsync(e => e.CourseID == courseId && e.Status == EnrollmentStatus.Active);
            
            if (currentEnrollmentCount >= course.MaxStudents)
            {
                TempData["ErrorMsg"] = $"Rất tiếc! Khóa học này đã đạt giới hạn tối đa ({course.MaxStudents}) học viên. Vui lòng chọn khóa học khác.";
                return RedirectToAction("CourseDetails", "Home", new { id = courseId });
            }

            var order = new Order
            {
                StudentID = studentId,
                CourseID = courseId,
                TotalPrice = course.Price,
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Lấy thông tin ngân hàng từ cấu hình hệ thống
            var settings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.BankName = settings.ContainsKey("BankName") ? settings["BankName"] : "Chưa cấu hình";
            ViewBag.BankAccountNumber = settings.ContainsKey("BankAccountNumber") ? settings["BankAccountNumber"] : "Chưa cấu hình";
            ViewBag.BankAccountHolder = settings.ContainsKey("BankAccountHolder") ? settings["BankAccountHolder"] : "Chưa cấu hình";

            return View("CheckoutConfirm", order);
        }

        // POST: Student/ConfirmPayment — Học viên xác nhận đã chuyển khoản
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int orderId)
        {
            var studentId = GetCurrentUserId();
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderID == orderId && o.StudentID == studentId);

            if (order == null) return NotFound();

            if (order.PaymentStatus != PaymentStatus.Completed)
            {
                // Đánh dấu là Partial để chờ Admin duyệt
                order.PaymentStatus = PaymentStatus.Partial;
                await _context.SaveChangesAsync();
                TempData["SuccessMsg"] = "Cảm ơn! Chúng tôi đã ghi nhận yêu cầu xác nhận thanh toán của bạn. Admin sẽ kiểm tra trong thời gian sớm nhất.";
            }

            // Lấy thông tin ngân hàng từ cấu hình hệ thống
            var settings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.BankName = settings.ContainsKey("BankName") ? settings["BankName"] : "Chưa cấu hình";
            ViewBag.BankAccountNumber = settings.ContainsKey("BankAccountNumber") ? settings["BankAccountNumber"] : "Chưa cấu hình";
            ViewBag.BankAccountHolder = settings.ContainsKey("BankAccountHolder") ? settings["BankAccountHolder"] : "Chưa cấu hình";

            return View("CheckoutConfirm", order);
        }

        // GET: Student/MyLearning (S09)
        public async Task<IActionResult> MyLearning()
        {
            var studentId = GetCurrentUserId();

            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                .ThenInclude(c => c.Lessons)
                .ThenInclude(l => l.StudentAssignments)
                .Where(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active)
                .ToListAsync();

            var courseProgressDict = new System.Collections.Generic.Dictionary<int, double>();
            var allCompletions = await _context.LessonCompletions.Where(c => c.StudentID == studentId).ToListAsync();
            var allSubmissions = await _context.Submissions.Where(s => s.StudentID == studentId).ToListAsync();

            foreach(var enrollment in enrollments)
            {
                var lessons = enrollment.Course.Lessons;
                int totalLessonsAndAssignments = lessons.Count + lessons.Sum(l => l.StudentAssignments.Count);
                if (totalLessonsAndAssignments == 0) {
                    courseProgressDict[enrollment.CourseID] = 0;
                    continue;
                }
                
                var lessonIds = lessons.Select(l => l.LessonID).ToList();
                int completedLessons = allCompletions.Count(c => lessonIds.Contains(c.LessonID));
                
                var assignmentIds = lessons.SelectMany(l => l.StudentAssignments.Select(sa => sa.AssignmentID)).ToList();
                int submittedAssignments = allSubmissions.Count(s => assignmentIds.Contains(s.AssignmentID));
                
                courseProgressDict[enrollment.CourseID] = ((double)(completedLessons + submittedAssignments) / totalLessonsAndAssignments) * 100;
            }
            ViewBag.CourseProgress = courseProgressDict;

            // Fetch AI Recommendations based on student's history
            ViewBag.Recommendations = await _recommendationService.GetRecommendationsForStudentAsync(studentId);

            return View(enrollments);
        }

        // GET: Student/Study/5 (S10, S11: View Lesson & Materials)
        public async Task<IActionResult> Study(int id, int? lessonId)
        {
            var studentId = GetCurrentUserId();
            var enrollment = await _context.Enrollments
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.StudentID == studentId && e.CourseID == id && e.Status == EnrollmentStatus.Active);

            if (enrollment == null) return Forbid();

            var lessons = await _context.Lessons
                .Include(l => l.Materials)
                .Include(l => l.StudentAssignments)
                .Where(l => l.CourseID == id)
                .OrderBy(l => l.OrderNumber)
                .ToListAsync();
            
            enrollment.Course.Lessons = lessons;


            var currentLesson = lessonId.HasValue 
                ? lessons.FirstOrDefault(l => l.LessonID == lessonId.Value) 
                : lessons.FirstOrDefault();

            ViewBag.CurrentLesson = currentLesson;

            // Kiểm tra trạng thái nợ để giới hạn quyền học thử (Khóa từ bài 3 trở đi)
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.StudentID == studentId && o.CourseID == id);
            ViewBag.IsLocked = false;
            if (order != null && order.PaidAmount < order.TotalPrice)
            {
                ViewBag.DebtAmount = order.TotalPrice - order.PaidAmount;
                int lessonIndex = currentLesson != null ? lessons.IndexOf(currentLesson) : 0;
                if (lessonIndex >= 2) 
                {
                    ViewBag.IsLocked = true;
                }
            }
            
            if (currentLesson != null)
            {
                // Fetch student's submissions for assignments in this lesson
                var assignmentIds = currentLesson.StudentAssignments.Select(sa => sa.AssignmentID).ToList();
                var submissions = await _context.Submissions
                    .Where(s => s.StudentID == studentId && assignmentIds.Contains(s.AssignmentID))
                    .ToListAsync();
                ViewBag.Submissions = submissions;
            }

            var completions = await _context.LessonCompletions.Where(c => c.StudentID == studentId && lessons.Select(l => l.LessonID).Contains(c.LessonID)).ToListAsync();
            ViewBag.Completions = completions.Select(c => c.LessonID).ToList();

            // Tính toán tiến độ % để hiển thị khung Review (>= 50%)
            int totalItems = lessons.Count;
            int completedItems = completions.Count;
            double progress = totalItems > 0 ? (double)completedItems / totalItems * 100 : 0;
            ViewBag.Progress = progress;

            // Kiểm tra xem đã đánh giá chưa
            var existingReview = await _context.CourseReviews.FirstOrDefaultAsync(r => r.StudentID == studentId && r.CourseID == id);
            ViewBag.ExistingReview = existingReview;

            return View(enrollment.Course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLessonCompletion(int lessonId, int courseId)
        {
            var studentId = GetCurrentUserId();
            var existing = await _context.LessonCompletions.FirstOrDefaultAsync(c => c.StudentID == studentId && c.LessonID == lessonId);
            
            if (existing != null)
            {
                _context.LessonCompletions.Remove(existing);
            }
            else
            {
                _context.LessonCompletions.Add(new LessonCompletion { StudentID = studentId, LessonID = lessonId, CompletedAt = DateTime.Now });
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
        }

        // POST: Student/SubmitAssignment (S12)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAssignment(int assignmentId, int courseId, int lessonId, IFormFile file, string submittedLink)
        {
            var studentId = GetCurrentUserId();
            var filePathToSave = string.Empty;

            if (file != null && file.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "submissions");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                var absolutePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(absolutePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                filePathToSave = "/uploads/submissions/" + uniqueFileName;
            }
            else if (!string.IsNullOrWhiteSpace(submittedLink))
            {
                filePathToSave = submittedLink.Trim();
            }

            if (!string.IsNullOrEmpty(filePathToSave))
            {
                // Check if updating existing submission
                var existingSubmission = await _context.Submissions
                    .FirstOrDefaultAsync(s => s.StudentID == studentId && s.AssignmentID == assignmentId);

                if (existingSubmission != null)
                {
                    existingSubmission.FilePath = filePathToSave;
                    existingSubmission.SubmissionDate = DateTime.Now;
                    existingSubmission.Grade = null; // Reset grade on resubmit
                    existingSubmission.Feedback = null;
                }
                else
                {
                    var submission = new Submission
                    {
                        AssignmentID = assignmentId,
                        StudentID = studentId,
                        FilePath = filePathToSave,
                        SubmissionDate = DateTime.Now
                    };
                    _context.Submissions.Add(submission);
                }
                
                await _context.SaveChangesAsync();
                TempData["SuccessMsg"] = "Nộp bài thành công!";
            }
            else
            {
                TempData["ErrorMsg"] = "Vui lòng đính kèm file hoặc nhập đường dẫn nộp bài!";
            }

            return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
        }
        
        // GET: Student/TakeQuiz
        public async Task<IActionResult> TakeQuiz(int assignmentId, int courseId, int lessonId)
        {
            var studentId = GetCurrentUserId();
            var assignment = await _context.StudentAssignments
                .Include(a => a.QuizQuestions)
                .FirstOrDefaultAsync(a => a.AssignmentID == assignmentId);

            if (assignment == null || assignment.Type != AssignmentType.Quiz) return NotFound();

            var existingSubmission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.StudentID == studentId && s.AssignmentID == assignmentId);

            var previousAnswers = await _context.QuizAnswers
                .Where(qa => qa.StudentID == studentId && qa.Question.AssignmentID == assignmentId)
                .ToDictionaryAsync(qa => qa.QuestionID, qa => qa.SelectedOption);

            ViewBag.CourseId = courseId;
            ViewBag.LessonId = lessonId;
            ViewBag.ExistingSubmission = existingSubmission;
            ViewBag.PreviousAnswers = previousAnswers;

            return View(assignment);
        }

        // POST: Student/SubmitQuiz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitQuiz(int assignmentId, int courseId, int lessonId, IFormCollection form)
        {
            var studentId = GetCurrentUserId();
            var assignment = await _context.StudentAssignments
                .Include(a => a.QuizQuestions)
                .FirstOrDefaultAsync(a => a.AssignmentID == assignmentId);

            if (assignment == null) return NotFound();

            int correctCount = 0;
            var newAnswers = new System.Collections.Generic.List<QuizAnswer>();

            foreach (var question in assignment.QuizQuestions)
            {
                var inputName = $"question_{question.QuestionID}";
                if (form.TryGetValue(inputName, out var selectedValue))
                {
                    if (Enum.TryParse<QuizOption>(selectedValue.ToString(), out var selectedOption))
                    {
                        bool isCorrect = selectedOption == question.CorrectOption;
                        if (isCorrect) correctCount++;

                        newAnswers.Add(new QuizAnswer
                        {
                            QuestionID = question.QuestionID,
                            StudentID = studentId,
                            SelectedOption = selectedOption,
                            IsCorrect = isCorrect
                        });
                    }
                }
            }

            decimal grade = 0;
            if (assignment.QuizQuestions.Any())
            {
                grade = (decimal)correctCount / assignment.QuizQuestions.Count * 10;
            }

            var oldAnswers = await _context.QuizAnswers
                .Where(qa => qa.StudentID == studentId && qa.Question.AssignmentID == assignmentId)
                .ToListAsync();
            _context.QuizAnswers.RemoveRange(oldAnswers);

            _context.QuizAnswers.AddRange(newAnswers);

            var submission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.StudentID == studentId && s.AssignmentID == assignmentId);

            if (submission != null)
            {
                submission.SubmissionDate = DateTime.Now;
                submission.Grade = grade;
                submission.FilePath = "Hệ thống tự động chấm trắc nghiệm";
            }
            else
            {
                submission = new Submission
                {
                    AssignmentID = assignmentId,
                    StudentID = studentId,
                    SubmissionDate = DateTime.Now,
                    Grade = grade,
                    FilePath = "Hệ thống tự động chấm trắc nghiệm"
                };
                _context.Submissions.Add(submission);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMsg"] = $"Nộp bài trắc nghiệm thành công! Điểm số: {Math.Round(grade, 2)}/10.";
            return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
        }
        
        // GET: Student/Profile (S06)
        public async Task<IActionResult> Profile()
        {
            var studentId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(studentId);
            return View(user);
        }

        // POST: Student/UpdateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind("UserID,FullName,Phone,Bio,Age,Occupation")] User model)
        {
            var studentId = GetCurrentUserId();
            if (model.UserID != studentId) return Forbid();

            var user = await _context.Users.FindAsync(studentId);
            if (user != null)
            {
                user.FullName = model.FullName;
                user.Phone = model.Phone;
                user.Bio = model.Bio;
                user.Age = model.Age;
                user.Occupation = model.Occupation;
                await _context.SaveChangesAsync();
                TempData["SuccessMsg"] = "Cập nhật hồ sơ thành công!";
            }
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int courseId, byte rating, string comment, string? fromPage = null)
        {
            var studentId = GetCurrentUserId();
            
            var review = await _context.CourseReviews
                .FirstOrDefaultAsync(r => r.StudentID == studentId && r.CourseID == courseId);
            
            if (review == null)
            {
                review = new CourseReview
                {
                    StudentID = studentId,
                    CourseID = courseId,
                    Rating = rating,
                    Comment = comment,
                    CreatedAt = DateTime.Now
                };
                _context.CourseReviews.Add(review);
            }
            else
            {
                review.Rating = rating;
                review.Comment = comment;
                review.CreatedAt = DateTime.Now;
                review.IsVisible = false; // Luôn ẩn khi có thay đổi để chờ duyệt lại
                _context.CourseReviews.Update(review);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMsg"] = "Cảm ơn bạn đã gửi đánh giá cho khóa học!";

            if (fromPage == "MyReviews")
            {
                return RedirectToAction(nameof(MyReviews));
            }
            
            return RedirectToAction(nameof(Study), new { id = courseId });
        }

        // POST: Student/DeleteReview/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var studentId = GetCurrentUserId();
            var review = await _context.CourseReviews
                .FirstOrDefaultAsync(r => r.ReviewID == id && r.StudentID == studentId);

            if (review == null) return NotFound();

            _context.CourseReviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["SuccessMsg"] = "Đã xóa đánh giá của bạn thành công.";
            return RedirectToAction(nameof(MyReviews));
        }
        // GET: Student/MyReviews (Chức năng quản lý đánh giá độc lập)
        public async Task<IActionResult> MyReviews()
        {
            var studentId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            if (studentId == 0) return RedirectToAction("Login", "Account");

            // Lấy danh sách đăng ký kèm thông tin khóa học và các đánh giá (nếu có)
            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                    .ThenInclude(c => c.CourseReviews)
                .Include(e => e.Course)
                    .ThenInclude(c => c.Lessons)
                .Where(e => e.StudentID == studentId)
                .ToListAsync();

            // Tính toán tiến độ cho từng khóa học
            var lessonCompletions = await _context.LessonCompletions
                .Where(lc => lc.StudentID == studentId)
                .ToListAsync();

            var enrollmentData = enrollments.Select(e => new {
                Enrollment = e,
                TotalLessons = e.Course.Lessons.Count,
                CompletedLessons = lessonCompletions.Count(lc => e.Course.Lessons.Any(l => l.LessonID == lc.LessonID)),
                ExistingReview = e.Course.CourseReviews.FirstOrDefault(r => r.StudentID == studentId)
            }).ToList();

            ViewBag.EnrollmentData = enrollmentData;
            return View();
        }
    }
}
