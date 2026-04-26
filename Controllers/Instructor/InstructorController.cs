using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Instructor
{
    [Authorize(Roles = "Instructor")]
    public class InstructorController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InstructorController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Helper method to get the current logged-in InstructorID
        private async Task<int?> GetCurrentInstructorId()
        {
            var userEmail = User.Identity?.Name;
            var user = await _context.Users
                .Include(u => u.InstructorProfile)
                .FirstOrDefaultAsync(u => u.Email == userEmail);
            
            return user?.InstructorProfile?.InstructorID;
        }

        // GET: Instructor/Index (I01: View assigned courses)
        public async Task<IActionResult> Index()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null)
            {
                return NotFound("Instructor profile not found.");
            }

            var assignments = await _context.CourseAssignments
                .Include(ca => ca.Course)
                .ThenInclude(c => c.CategoryRef)
                .Where(ca => ca.InstructorID == instructorId)
                .ToListAsync();

            return View(assignments);
        }

        // POST: Instructor/UpdateAssignmentStatus (I01b: Accept/Decline)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAssignmentStatus(int assignmentId, AssignmentStatus status, string? declineReason)
        {
            var instructorId = await GetCurrentInstructorId();
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.AssignmentID == assignmentId && ca.InstructorID == instructorId);

            if (assignment != null)
            {
                assignment.Status = status;
                if (status == AssignmentStatus.Declined)
                {
                    assignment.DeclineReason = declineReason;
                }
                else
                {
                    assignment.DeclineReason = null;
                }
                
                await _context.SaveChangesAsync();
                TempData["Success"] = status == AssignmentStatus.Accepted ? "Đã chấp nhận giảng dạy khóa học!" : "Đã từ chối giảng dạy.";
            }
            else
            {
                TempData["Error"] = "Không tìm thấy thông tin phân công giảng dạy.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Instructor/CourseDetails/5 (View Lessons & upload materials)
        public async Task<IActionResult> CourseDetails(int id)
        {
            var instructorId = await GetCurrentInstructorId();
            
            // Ensure this instructor actually owns/accepted this course
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.CourseID == id && ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted);

            if (assignment == null)
            {
                return Forbid();
            }

            var course = await _context.Courses
                .Include(c => c.CategoryRef)
                .FirstOrDefaultAsync(c => c.CourseID == id);

            if (course == null) return NotFound();

            // Load Lessons separately to avoid EF Core Include bug
            course.Lessons = await _context.Lessons
                .Where(l => l.CourseID == id)
                .OrderBy(l => l.OrderNumber)
                .ToListAsync();

            var lessonIds = course.Lessons.Select(l => l.LessonID).ToList();

            // Load Materials separately
            var materials = await _context.Materials
                .Where(m => lessonIds.Contains(m.LessonID))
                .ToListAsync();

            // Load Student Assignments separately to prepare for Quiz/Essay features
            var assignmentsList = await _context.StudentAssignments
                .Where(a => lessonIds.Contains(a.LessonID))
                .ToListAsync();

            // Attach materials and assignments back to lessons
            foreach (var lesson in course.Lessons)
            {
                lesson.Materials = materials.Where(m => m.LessonID == lesson.LessonID).ToList();
                lesson.StudentAssignments = assignmentsList.Where(a => a.LessonID == lesson.LessonID).ToList();
            }

            return View(course);
        }

        // POST: Instructor/UploadMaterial (I02)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadMaterial(int lessonId, int courseId, string title, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                // Ensure upload directory exists
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Generate unique filename
                var uniqueFileName = System.Guid.NewGuid().ToString() + "_" + file.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var material = new Material
                {
                    LessonID = lessonId,
                    Title = string.IsNullOrEmpty(title) ? file.FileName : title,
                    FilePath = "/uploads/materials/" + uniqueFileName,
                    Type = MaterialType.Document
                };

                _context.Materials.Add(material);
                await _context.SaveChangesAsync();
            }

            TempData["ActiveLessonId"] = lessonId;
            TempData["ActiveTab"] = "materials";
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }

        // GET: Instructor/StudentProgress/5
        public async Task<IActionResult> StudentProgress(int id)
        {
            var instructorId = await GetCurrentInstructorId();
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.CourseID == id && ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted);

            if (assignment == null) return Forbid();

            var course = await _context.Courses.FindAsync(id);
            ViewBag.CourseName = course?.CourseName;
            ViewBag.CourseId = id;

            // Get students enrolled
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.CourseID == id && e.Status == EnrollmentStatus.Active)
                .ToListAsync();

            // Get course assignments
            var courseAssignments = await _context.StudentAssignments
                .Include(a => a.Lesson)
                .Where(a => a.Lesson.CourseID == id)
                .ToListAsync();
            
            var assignmentIds = courseAssignments.Select(a => a.AssignmentID).ToList();

            // Get all submissions for these assignments
            var submissions = await _context.Submissions
                .Where(s => assignmentIds.Contains(s.AssignmentID))
                .ToListAsync();

            var lessonIds = await _context.Lessons.Where(l => l.CourseID == id).Select(l => l.LessonID).ToListAsync();
            var allCompletions = await _context.LessonCompletions.Where(c => lessonIds.Contains(c.LessonID)).ToListAsync();
            
            ViewBag.TotalLessons = lessonIds.Count;
            ViewBag.AllCompletions = allCompletions;
            ViewBag.Assignments = courseAssignments;
            ViewBag.Submissions = submissions;

            return View(enrollments);
        }
        // POST: Instructor/CreateAssignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAssignment(int lessonId, int courseId, string title, AssignmentType type, DateTime? deadline, string description)
        {
            var instructorId = await GetCurrentInstructorId();
            // Optional: verify instructor owns the course
            var assignment = new StudentAssignment
            {
                LessonID = lessonId,
                Title = title,
                Type = type,
                Deadline = deadline,
                Description = description
            };

            _context.StudentAssignments.Add(assignment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã thêm bài tập/kiểm tra thành công!";
            TempData["ActiveLessonId"] = lessonId;
            TempData["ActiveTab"] = "assignments";
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }

        // GET: Instructor/AssignmentDetails/5
        public async Task<IActionResult> AssignmentDetails(int id)
        {
            var assignment = await _context.StudentAssignments
                .Include(a => a.Lesson)
                .ThenInclude(l => l.Course)
                .Include(a => a.QuizQuestions)
                .Include(a => a.Submissions)
                .ThenInclude(s => s.Student)
                .FirstOrDefaultAsync(a => a.AssignmentID == id);

            if (assignment == null) return NotFound();

            return View(assignment);
        }

        // POST: Instructor/AddQuizQuestion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddQuizQuestion(int assignmentId, string questionText, string optionA, string optionB, string optionC, string optionD, QuizOption correctOption)
        {
            var question = new QuizQuestion
            {
                AssignmentID = assignmentId,
                QuestionText = questionText,
                OptionA = optionA,
                OptionB = optionB,
                OptionC = optionC,
                OptionD = optionD,
                CorrectOption = correctOption
            };

            _context.QuizQuestions.Add(question);
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Đã thêm câu hỏi trắc nghiệm!";
            return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
        }

        // POST: Instructor/DeleteQuizQuestion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteQuizQuestion(int id, int assignmentId)
        {
            var q = await _context.QuizQuestions.FindAsync(id);
            if (q != null)
            {
                _context.QuizQuestions.Remove(q);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa câu hỏi!";
            }
            return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
        }
        // POST: Instructor/DeleteAssignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAssignment(int id, int courseId)
        {
            var assignment = await _context.StudentAssignments.FindAsync(id);
            if (assignment != null)
            {
                TempData["ActiveLessonId"] = assignment.LessonID;
                TempData["ActiveTab"] = "assignments";
                _context.StudentAssignments.Remove(assignment);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa Bài tập/Kiểm tra!";
            }
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }

        // POST: Instructor/GradeSubmission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GradeSubmission(int submissionId, decimal grade, string feedback, int assignmentId)
        {
            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefaultAsync(s => s.SubmissionID == submissionId);

            if (submission != null)
            {
                // Ép kiểu về int để kiểm tra: 0 = Quiz (Trắc nghiệm), 1 = Essay (Tự luận)
                // Hoặc nếu bài tập có chứa bất kỳ câu hỏi trắc nghiệm nào thì cũng không được chấm tay
                if ((int)submission.Assignment.Type != 1 || submission.Assignment.QuizQuestions.Any()) 
                {
                    TempData["Error"] = "⛔ Lỗi: Hệ thống nhận diện đây là bài tập trắc nghiệm (có câu hỏi trắc nghiệm). Vui lòng để hệ thống tự động chấm điểm.";
                    return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
                }

                submission.Grade = grade;
                submission.Feedback = feedback;
                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Đã lưu điểm và nhận xét bài Tự luận thành công!";
            }
            return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
        }

        // POST: Instructor/DeleteMaterial/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMaterial(int id, int courseId)
        {
            var instructorId = await GetCurrentInstructorId();
            
            // Verify ownership/assignment
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.CourseID == courseId && ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted);

            if (assignment == null) return Forbid();

            var material = await _context.Materials.FindAsync(id);
            if (material != null)
            {
                // Delete physical file
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", material.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                TempData["ActiveLessonId"] = material.LessonID;
                TempData["ActiveTab"] = "materials";
                _context.Materials.Remove(material);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa tài liệu thành công!";
            }
            
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }
    }
}
