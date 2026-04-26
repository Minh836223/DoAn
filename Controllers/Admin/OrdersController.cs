using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Orders/Index — Danh sách đơn hàng
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.Student)
                .Include(o => o.Course)
                .Where(o => o.PaymentStatus != PaymentStatus.Pending)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            ViewBag.WaitingCount = orders.Count(o => o.PaymentStatus == PaymentStatus.Partial);
            return View(orders);
        }

        // POST: /Orders/Approve — Admin duyệt đơn hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            order.PaymentStatus = PaymentStatus.Completed;
            order.PaidAmount = order.TotalPrice;

            // Kiểm tra nếu chưa có Enrollment thì tạo mới
            var existingEnrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.StudentID == order.StudentID && e.CourseID == order.CourseID);

            if (existingEnrollment == null)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    StudentID = order.StudentID,
                    CourseID = order.CourseID,
                    OrderID = order.OrderID,
                    EnrolledAt = DateTime.Now,
                    Status = EnrollmentStatus.Active
                });
            }
            else
            {
                existingEnrollment.Status = EnrollmentStatus.Active;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"✅ Đã duyệt đơn hàng #{orderId}. Học viên đã được kích hoạt quyền học!";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Orders/Reject — Admin từ chối đơn hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            // Cập nhật trạng thái thành 'Rejected' thay vì 'Pending' để giữ lại lịch sử
            order.PaymentStatus = PaymentStatus.Rejected;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"❌ Đã từ chối đơn hàng #{orderId}. Trạng thái đã được đặt lại.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Orders/RecordPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int orderId, decimal amountPaid)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null && amountPaid > 0)
            {
                order.PaidAmount += amountPaid;

                if (order.PaidAmount >= order.TotalPrice)
                {
                    order.PaymentStatus = PaymentStatus.Completed;
                    order.PaidAmount = order.TotalPrice;
                }
                else
                {
                    order.PaymentStatus = PaymentStatus.Partial;
                }

                // Create Enrollment ONLY if payment is fully completed
                if (order.PaymentStatus == PaymentStatus.Completed)
                {
                    var existingEnrollment = await _context.Enrollments
                        .AnyAsync(e => e.OrderID == order.OrderID);
                    if (!existingEnrollment)
                    {
                        _context.Enrollments.Add(new Enrollment
                        {
                            StudentID = order.StudentID,
                            CourseID = order.CourseID,
                            OrderID = order.OrderID,
                            Status = EnrollmentStatus.Active,
                            EnrolledAt = DateTime.Now
                        });
                    }
                }

                // Record payment history
                var adminUserIdStr = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                int adminId = int.Parse(adminUserIdStr ?? "0");

                _context.Payments.Add(new Payment
                {
                    OrderID = order.OrderID,
                    Amount = amountPaid,
                    PaymentMethod = "Manual Transfer",
                    Note = "Recorded by Admin in Order Mgmt",
                    PaidAt = DateTime.Now,
                    CreatedBy = adminId > 0 ? adminId : order.StudentID
                });

                await _context.SaveChangesAsync();
                TempData["Success"] = $"💰 Đã ghi nhận thanh toán {amountPaid:N0} VNĐ cho đơn hàng #{orderId}.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /Orders/Invoice/5 — Hiển thị mẫu hóa đơn để in
        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Student)
                .Include(o => o.Course)
                    .ThenInclude(c => c.CategoryRef)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null) return NotFound();

            // Nếu chưa có số hóa đơn, tự động sinh mã
            if (string.IsNullOrEmpty(order.InvoiceNumber))
            {
                order.InvoiceNumber = $"ST-{order.OrderDate:yyyyMMdd}-{order.OrderID:D4}";
                order.ExportedDate = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            // Lấy thông tin công ty từ cấu hình hệ thống
            var settings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.CompanyName = settings.GetValueOrDefault("CompanyName", "SmartTutor Education Center");
            ViewBag.CompanyAddress = settings.GetValueOrDefault("CompanyAddress", "123 Đường ABC, Hà Nội");
            ViewBag.CompanyPhone = settings.GetValueOrDefault("CompanyPhone", "0912.345.678");

            return View(order);
        }
    }
}
