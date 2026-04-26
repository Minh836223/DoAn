using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CoursesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Courses
        public async Task<IActionResult> Index()
        {
            var courses = _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.Enrollments.Where(e => e.Status == EnrollmentStatus.Active));
            return View(await courses.ToListAsync());
        }

        // POST: Courses/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                course.IsActive = !course.IsActive;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã {(course.IsActive ? "HIỆN" : "ẨN")} khóa học thành công!";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Courses/CourseProgress/5
        public async Task<IActionResult> CourseProgress(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();
            
            ViewBag.CourseName = course.CourseName;
            ViewBag.CourseId = id;

            // Get students enrolled
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.CourseID == id && e.Status == EnrollmentStatus.Active)
                .ToListAsync();

            // Get course assignments pulling in lessons
            var courseAssignments = await _context.StudentAssignments
                .Include(a => a.Lesson)
                .Where(a => a.Lesson.CourseID == id)
                .ToListAsync();
            
            var assignmentIds = courseAssignments.Select(a => a.AssignmentID).ToList();

            // Get all submissions
            var submissions = await _context.Submissions
                .Where(s => assignmentIds.Contains(s.AssignmentID))
                .ToListAsync();

            var lessonIds = await _context.Lessons.Where(l => l.CourseID == id).Select(l => l.LessonID).ToListAsync();
            var allCompletions = await _context.LessonCompletions.Where(c => lessonIds.Contains(c.LessonID)).ToListAsync();
            
            ViewBag.TotalLessons = lessonIds.Count;
            ViewBag.AllCompletions = allCompletions;
            ViewBag.Assignments = courseAssignments;
            ViewBag.Submissions = submissions;

            return View("~/Views/Instructor/StudentProgress.cshtml", enrollments);
        }

        // GET: Courses/Create
        public IActionResult Create()
        {
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName");
            return View();
        }

        // POST: Courses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CourseID,CategoryID,CourseCode,CourseName,Description,Price,IsActive,MaxStudents")] Course course, IFormFile thumbnailFile)
        {
            // Remove navigation and extra properties to ensure validation passes
            ModelState.Remove("CategoryRef");
            ModelState.Remove("Category");
            ModelState.Remove("Tags");
            ModelState.Remove("Thumbnail");
            ModelState.Remove("Lessons");
            ModelState.Remove("CourseDiscounts");
            ModelState.Remove("CourseAssignments");
            ModelState.Remove("Orders");
            ModelState.Remove("Enrollments");
            ModelState.Remove("CourseReviews");

            if (ModelState.IsValid)
            {
                try
                {
                    if (thumbnailFile != null && thumbnailFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "courses");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = Guid.NewGuid().ToString() + "_" + thumbnailFile.FileName;
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await thumbnailFile.CopyToAsync(stream);
                        }
                        course.Thumbnail = "/uploads/courses/" + uniqueFileName;
                    }

                    _context.Add(course);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Thêm khóa học mới thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Có lỗi xảy ra khi lưu khóa học: " + ex.Message;
                }
            }
            
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
            TempData["Error"] = "Vui lòng kiểm tra lại thông tin nhập vào.";
            return View(course);
        }

        // GET: Courses/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.Courses.FindAsync(id);
            if (course == null)
            {
                return NotFound();
            }
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
            return View(course);
        }

        // POST: Courses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CourseID,CategoryID,CourseCode,CourseName,Description,Thumbnail,Price,IsActive,MaxStudents")] Course course, IFormFile thumbnailFile)
        {
            if (id != course.CourseID)
            {
                return NotFound();
            }

            // Remove navigation and extra properties to ensure validation passes
            ModelState.Remove("CategoryRef");
            ModelState.Remove("Category");
            ModelState.Remove("Tags");
            ModelState.Remove("Lessons");
            ModelState.Remove("CourseDiscounts");
            ModelState.Remove("CourseAssignments");
            ModelState.Remove("Orders");
            ModelState.Remove("Enrollments");
            ModelState.Remove("CourseReviews");
            ModelState.Remove("thumbnailFile");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingCourse = await _context.Courses.FindAsync(id);
                    if (existingCourse == null)
                    {
                        return NotFound();
                    }

                    // Update properties
                    existingCourse.CourseName = course.CourseName;
                    existingCourse.CategoryID = course.CategoryID;
                    existingCourse.Description = course.Description;
                    existingCourse.Price = course.Price;
                    existingCourse.IsActive = course.IsActive;
                    existingCourse.MaxStudents = course.MaxStudents;
                    existingCourse.CourseCode = course.CourseCode;

                    if (thumbnailFile != null && thumbnailFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "courses");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = Guid.NewGuid().ToString() + "_" + thumbnailFile.FileName;
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await thumbnailFile.CopyToAsync(stream);
                        }
                        existingCourse.Thumbnail = "/uploads/courses/" + uniqueFileName;
                    }

                    _context.Update(existingCourse);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật khóa học thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CourseExists(course.CourseID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                }
            }
            
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
            TempData["Error"] = "Vui lòng kiểm tra lại thông tin nhập vào.";
            return View(course);
        }

        // POST: Courses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                _context.Courses.Remove(course);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa khóa học thành công!";
            return RedirectToAction(nameof(Index));
        }

        private bool CourseExists(int id)
        {
            return _context.Courses.Any(e => e.CourseID == id);
        }
    }
}
