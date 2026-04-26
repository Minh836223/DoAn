using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using SmartTutor.Services;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class CourseAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public CourseAssignmentsController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // GET: CourseAssignments?courseId=5
        public async Task<IActionResult> Index(int courseId)
        {
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            ViewBag.CourseId = courseId;
            ViewBag.CourseName = course.CourseName;

            var assignments = await _context.CourseAssignments
                .Include(c => c.Instructor)
                .ThenInclude(i => i.User)
                .Where(c => c.CourseID == courseId)
                .ToListAsync();

            return View(assignments);
        }

        // GET: CourseAssignments/Create?courseId=5
        public IActionResult Create(int courseId)
        {
            ViewBag.CourseId = courseId;
            
            // Get users who are Instructors
            var instructors = _context.Instructors
                .Include(i => i.User)
                .Select(i => new {
                    InstructorID = i.InstructorID,
                    FullName = i.User.FullName + " (" + i.User.Email + ")"
                }).ToList();

            ViewData["InstructorID"] = new SelectList(instructors, "InstructorID", "FullName");
            return View();
        }

        // POST: CourseAssignments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AssignmentID,CourseID,InstructorID,CommissionRate")] CourseAssignment assignment)
        {
            // Remove navigation properties from ModelState validation
            ModelState.Remove("Course");
            ModelState.Remove("Instructor");

            if (ModelState.IsValid)
            {
                // Check if already assigned
                if (await _context.CourseAssignments.AnyAsync(ca => ca.CourseID == assignment.CourseID && ca.InstructorID == assignment.InstructorID))
                {
                    ModelState.AddModelError("", "Giảng viên này đã được phân công vào khóa học.");
                }
                else
                {
                    assignment.AssignedAt = DateTime.Now;
                    assignment.Status = AssignmentStatus.Pending; // Trạng thái chờ xác nhận
                    _context.Add(assignment);
                    await _context.SaveChangesAsync();

                    // Gửi email thông báo cho giảng viên
                    var instructor = await _context.Instructors.Include(i => i.User).FirstOrDefaultAsync(i => i.InstructorID == assignment.InstructorID);
                    var course = await _context.Courses.FindAsync(assignment.CourseID);
                    if (instructor != null && course != null)
                    {
                        var subject = "Lời mời giảng dạy khóa học mới: " + course.CourseName;
                        var loginUrl = Url.Action("Login", "Portal", null, Request.Scheme);
                        var body = $@"
                            <h3>Xin chào {instructor.User.FullName},</h3>
                            <p>Bạn vừa nhận được lời mời giảng dạy khóa học: <strong>{course.CourseName}</strong></p>
                            <p>Vui lòng đăng nhập vào hệ thống để xác nhận hoặc từ chối:</p>
                            <a href='{loginUrl}' style='padding: 10px 20px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>Đi đến trang quản trị</a>
                            <br/><br/>
                            <p>Trân trọng,<br/>SmartTutor Team</p>";
                        
                        await _emailService.SendEmailAsync(instructor.User.Email, subject, body);
                    }
                    
                    TempData["Success"] = "Đã gán và gửi email thông báo cho giảng viên!";
                    return RedirectToAction("Index", "Courses");
                }
            }

            ViewBag.CourseId = assignment.CourseID;
            var instructors = _context.Instructors.Include(i => i.User).Select(i => new { InstructorID = i.InstructorID, FullName = i.User.FullName }).ToList();
            ViewData["InstructorID"] = new SelectList(instructors, "InstructorID", "FullName", assignment.InstructorID);
            
            return View(assignment);
        }

        // POST: CourseAssignments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var assignment = await _context.CourseAssignments.FindAsync(id);
            var courseId = assignment?.CourseID;
            if (assignment != null)
            {
                _context.CourseAssignments.Remove(assignment);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index), new { courseId = courseId });
        }

        // POST: CourseAssignments/ResendInvitation/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendInvitation(int id)
        {
            var assignment = await _context.CourseAssignments
                .Include(ca => ca.Instructor)
                .ThenInclude(i => i.User)
                .Include(ca => ca.Course)
                .FirstOrDefaultAsync(ca => ca.AssignmentID == id);

            if (assignment == null) return NotFound();

            // Logic gửi lại email (tương tự như lúc Create)
            var subject = "Gửi lại: Lời mời giảng dạy khóa học: " + assignment.Course.CourseName;
            var loginUrl = Url.Action("Login", "Portal", null, Request.Scheme);
            var body = $@"
                <h3>Xin chào {assignment.Instructor.User.FullName},</h3>
                <p>Chúng tôi gửi lại lời mời giảng dạy khóa học: <strong>{assignment.Course.CourseName}</strong></p>
                <p>Vui lòng đăng nhập vào hệ thống để xác nhận hoặc từ chối:</p>
                <a href='{loginUrl}' style='padding: 10px 20px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>Đi đến trang quản trị</a>
                <br/><br/>
                <p>Trân trọng,<br/>SmartTutor Team</p>";
            
            await _emailService.SendEmailAsync(assignment.Instructor.User.Email, subject, body);

            TempData["Success"] = "Đã gửi lại email thông báo tới: " + assignment.Instructor.User.Email;
            return RedirectToAction(nameof(Index), new { courseId = assignment.CourseID });
        }
    }
}
