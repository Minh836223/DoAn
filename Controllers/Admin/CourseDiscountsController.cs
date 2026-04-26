using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class CourseDiscountsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CourseDiscountsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: CourseDiscounts
        public async Task<IActionResult> Index(int? courseId)
        {
            var query = _context.CourseDiscounts.Include(d => d.Course).AsQueryable();
            
            if (courseId.HasValue)
            {
                query = query.Where(d => d.CourseID == courseId.Value);
                var course = await _context.Courses.FindAsync(courseId.Value);
                ViewBag.CourseName = course?.CourseName;
            }

            var discounts = await query.OrderByDescending(d => d.StartDate).ToListAsync();
            return View(discounts);
        }

        // GET: CourseDiscounts/Create
        public IActionResult Create(int? courseId)
        {
            ViewBag.Categories = new SelectList(_context.Categories, "CategoryID", "CategoryName");
            ViewBag.Courses = new SelectList(_context.Courses, "CourseID", "CourseName", courseId);
            ViewBag.SelectedCourseId = courseId;
            
            return View(new CourseDiscount { 
                StartDate = DateTime.Now, 
                EndDate = DateTime.Now.AddDays(7),
                CourseID = courseId ?? 0
            });
        }

        // POST: CourseDiscounts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string applyTo, int? categoryId, [Bind("DiscountID,CourseID,DiscountPercent,StartDate,EndDate,Description")] CourseDiscount discount)
        {
            // Remove navigation properties and conditional fields to ensure validation passes
            ModelState.Remove("Course");
            if (applyTo != "Single")
            {
                ModelState.Remove("CourseID");
            }

            if (discount.EndDate <= discount.StartDate)
            {
                ModelState.AddModelError("EndDate", "Ngày kết thúc phải lớn hơn ngày bắt đầu.");
            }

            if (ModelState.IsValid || (applyTo != "Single" && discount.DiscountPercent > 0))
            {
                List<int> courseIds = new List<int>();

                if (applyTo == "Single")
                {
                    if (discount.CourseID > 0) courseIds.Add(discount.CourseID);
                    else ModelState.AddModelError("CourseID", "Vui lòng chọn một khóa học.");
                }
                else if (applyTo == "Category")
                {
                    if (categoryId.HasValue)
                    {
                        courseIds = await _context.Courses
                            .Where(c => c.CategoryID == categoryId.Value)
                            .Select(c => c.CourseID)
                            .ToListAsync();
                        if (!courseIds.Any()) ModelState.AddModelError("", "Danh mục này không có khóa học nào.");
                    }
                    else ModelState.AddModelError("", "Vui lòng chọn một danh mục.");
                }
                else if (applyTo == "All")
                {
                    courseIds = await _context.Courses.Select(c => c.CourseID).ToListAsync();
                }

                if (ModelState.IsValid && courseIds.Any())
                {
                    try
                    {
                        foreach (var cid in courseIds)
                        {
                            var newDiscount = new CourseDiscount
                            {
                                CourseID = cid,
                                DiscountPercent = discount.DiscountPercent,
                                StartDate = discount.StartDate,
                                EndDate = discount.EndDate,
                                Description = discount.Description
                            };
                            _context.Add(newDiscount);
                        }
                        await _context.SaveChangesAsync();
                        TempData["Success"] = "Thêm khuyến mãi thành công!";
                        return RedirectToAction(nameof(Index));
                    }
                    catch (Exception ex)
                    {
                        TempData["Error"] = "Lỗi khi lưu: " + ex.Message;
                    }
                }
            }

            ViewBag.Categories = new SelectList(_context.Categories, "CategoryID", "CategoryName", categoryId);
            ViewBag.Courses = new SelectList(_context.Courses, "CourseID", "CourseName", discount.CourseID);
            ViewBag.ApplyTo = applyTo;
            TempData["Error"] = "Vui lòng kiểm tra lại thông tin nhập vào.";
            return View(discount);
        }

        // GET: CourseDiscounts/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var discount = await _context.CourseDiscounts.FindAsync(id);
            if (discount == null) return NotFound();

            ViewBag.Courses = new SelectList(_context.Courses, "CourseID", "CourseName", discount.CourseID);
            return View(discount);
        }

        // POST: CourseDiscounts/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("DiscountID,CourseID,DiscountPercent,StartDate,EndDate,Description")] CourseDiscount discount)
        {
            if (id != discount.DiscountID) return NotFound();

            ModelState.Remove("Course");

            if (discount.EndDate <= discount.StartDate)
            {
                ModelState.AddModelError("EndDate", "Ngày kết thúc phải lớn hơn ngày bắt đầu.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(discount);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật khuyến mãi thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.CourseDiscounts.Any(e => e.DiscountID == discount.DiscountID)) return NotFound();
                    else throw;
                }
            }
            ViewBag.Courses = new SelectList(_context.Courses, "CourseID", "CourseName", discount.CourseID);
            return View(discount);
        }

        // POST: CourseDiscounts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var discount = await _context.CourseDiscounts.FindAsync(id);
            if (discount != null)
            {
                _context.CourseDiscounts.Remove(discount);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa chương trình khuyến mãi thành công!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
