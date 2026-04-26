using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
    public class LessonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LessonsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Lessons?courseId=5
        public async Task<IActionResult> Index(int courseId)
        {
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            ViewBag.CourseId = courseId;
            ViewBag.CourseName = course.CourseName;

            var lessons = await _context.Lessons
                .Where(l => l.CourseID == courseId)
                .OrderBy(l => l.OrderNumber)
                .ToListAsync();

            return View(lessons);
        }

        // GET: Lessons/Create?courseId=5
        public IActionResult Create(int courseId)
        {
            ViewBag.CourseId = courseId;
            return View();
        }

        // POST: Lessons/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("LessonID,CourseID,Title,Description,OrderNumber,MeetingLink,RecordLink,LessonDate,IsPreview")] Lesson lesson, IEnumerable<IFormFile> materialFiles)
        {
            // Remove navigation properties to ensure validation passes
            ModelState.Remove("Course");
            ModelState.Remove("Materials");
            ModelState.Remove("StudentAssignments");
            ModelState.Remove("StudentProgresses");

            if (ModelState.IsValid)
            {
                _context.Add(lesson);
                await _context.SaveChangesAsync();

                // Handle Multiple Material Uploads
                if (materialFiles != null && materialFiles.Any())
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    foreach (var file in materialFiles)
                    {
                        if (file.Length > 0)
                        {
                            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            var material = new Material
                            {
                                LessonID = lesson.LessonID,
                                Title = file.FileName,
                                FilePath = "/uploads/materials/" + uniqueFileName,
                                Type = MaterialType.Document
                            };
                            _context.Materials.Add(material);
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "Thêm bài học và tài liệu thành công!";
                return RedirectToAction(nameof(Index), new { courseId = lesson.CourseID });
            }
            ViewBag.CourseId = lesson.CourseID;
            TempData["Error"] = "Vui lòng kiểm tra lại thông tin bài học.";
            return View(lesson);
        }

        // GET: Lessons/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var lesson = await _context.Lessons.Include(l => l.Materials).FirstOrDefaultAsync(l => l.LessonID == id);
            if (lesson == null) return NotFound();

            ViewBag.CourseId = lesson.CourseID;
            return View(lesson);
        }

        // POST: Lessons/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LessonID,CourseID,Title,Description,OrderNumber,MeetingLink,RecordLink,LessonDate,IsPreview")] Lesson lesson, IEnumerable<IFormFile> materialFiles)
        {
            if (id != lesson.LessonID) return NotFound();

            // Remove navigation properties
            ModelState.Remove("Course");
            ModelState.Remove("Materials");
            ModelState.Remove("StudentAssignments");
            ModelState.Remove("StudentProgresses");
            ModelState.Remove("materialFiles");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingLesson = await _context.Lessons.FindAsync(id);
                    if (existingLesson == null) return NotFound();

                    // Update properties
                    existingLesson.Title = lesson.Title;
                    existingLesson.Description = lesson.Description;
                    existingLesson.OrderNumber = lesson.OrderNumber;
                    existingLesson.MeetingLink = lesson.MeetingLink;
                    existingLesson.RecordLink = lesson.RecordLink;
                    existingLesson.LessonDate = lesson.LessonDate;
                    existingLesson.CourseID = lesson.CourseID;
                    existingLesson.IsPreview = lesson.IsPreview;
                    
                    // Handle Multiple Material Uploads
                    if (materialFiles != null && materialFiles.Any())
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        foreach (var file in materialFiles)
                        {
                            if (file.Length > 0)
                            {
                                var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                                using (var stream = new FileStream(filePath, FileMode.Create))
                                {
                                    await file.CopyToAsync(stream);
                                }

                                var material = new Material
                                {
                                    LessonID = existingLesson.LessonID,
                                    Title = file.FileName,
                                    FilePath = "/uploads/materials/" + uniqueFileName,
                                    Type = MaterialType.Document
                                };
                                _context.Materials.Add(material);
                            }
                        }
                    }

                    _context.Update(existingLesson);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật bài học thành công!";
                    return RedirectToAction(nameof(Index), new { courseId = existingLesson.CourseID });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LessonExists(lesson.LessonID)) return NotFound();
                    else throw;
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                }
            }
            ViewBag.CourseId = lesson.CourseID;
            TempData["Error"] = "Vui lòng kiểm tra lại thông tin bài học.";
            return View(lesson);
        }

        // POST: Lessons/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lesson = await _context.Lessons.FindAsync(id);
            var courseId = lesson?.CourseID;
            if (lesson != null)
            {
                _context.Lessons.Remove(lesson);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Xóa bài học thành công!";
            }
            return RedirectToAction(nameof(Index), new { courseId = courseId });
        }

        // POST: Lessons/DeleteMaterial/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMaterial(int id)
        {
            var material = await _context.Materials.FindAsync(id);
            if (material != null)
            {
                var lessonId = material.LessonID;

                // Delete physical file
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", material.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                _context.Materials.Remove(material);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Xóa tài liệu thành công!";
                return RedirectToAction(nameof(Edit), new { id = lessonId });
            }
            return NotFound();
        }

        // POST: Lessons/TogglePreview/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePreview(int id, int courseId)
        {
            var lesson = await _context.Lessons.FindAsync(id);
            if (lesson == null) return NotFound();

            if (!lesson.IsPreview)
            {
                // Kiểm tra giới hạn: tối đa 2 bài thử mỗi khóa học
                var previewCount = await _context.Lessons
                    .CountAsync(l => l.CourseID == lesson.CourseID && l.IsPreview);

                if (previewCount >= 2)
                {
                    TempData["Error"] = "Mỗi khóa học chỉ được phép tối đa 2 bài học thử. Vui lòng bỏ đánh dấu bài hiện tại trước.";
                    return RedirectToAction(nameof(Index), new { courseId });
                }
            }

            lesson.IsPreview = !lesson.IsPreview;
            _context.Update(lesson);
            await _context.SaveChangesAsync();

            TempData["Success"] = lesson.IsPreview
                ? $"Bài '{lesson.Title}' đã được đặt làm học thử."
                : $"Bài '{lesson.Title}' đã bỏ chế độ học thử.";

            return RedirectToAction(nameof(Index), new { courseId });
        }

        private bool LessonExists(int id)
        {
            return _context.Lessons.Any(e => e.LessonID == id);
        }
    }
}
