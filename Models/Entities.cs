using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartTutor.Models
{
    public enum UserRole { Admin, Instructor, Student }
    public enum MaterialType 
    { 
        [Display(Name = "Tài liệu")] Document 
    }
    public enum AssignmentStatus { Pending, Accepted, Declined }
    public enum PaymentStatus { Pending, Partial, Completed, Rejected }
    public enum EnrollmentStatus { Active, Suspended, Completed }
    public enum AssignmentType 
    { 
        [Display(Name = "Trắc nghiệm")] Quiz, 
        [Display(Name = "Tự luận")] Essay 
    }
    public enum QuizOption { A, B, C, D }
    public enum NotificationType { System, Email }
    public enum ChatMode { Consultant, Learning }

    public class User
    {
        [Key] public int UserID { get; set; }
        [Required, MaxLength(255)] public string Email { get; set; } = null!;
        [Required, MaxLength(255)] public string PasswordHash { get; set; } = null!;
        [Required, MaxLength(100)] public string FullName { get; set; } = null!;
        [MaxLength(20)] public string? Phone { get; set; }
        [MaxLength(500)] public string? Avatar { get; set; }
        [MaxLength(500)] public string? Bio { get; set; }
        public int? Age { get; set; } // Độ tuổi — dùng cho AI gợi ý khóa học
        [MaxLength(100)] public string? Occupation { get; set; } // Nghề nghiệp — dùng cho AI gợi ý khóa học
        public UserRole Role { get; set; }
        public bool IsLocked { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Dùng cho chức năng Quên mật khẩu
        public string? PasswordResetToken { get; set; }
        public DateTime? PasswordResetTokenExpiry { get; set; }

        // Navigations
        public Instructor? InstructorProfile { get; set; }
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<StudentProgress> Progresses { get; set; } = new List<StudentProgress>();
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
        public ICollection<QuizAnswer> QuizAnswers { get; set; } = new List<QuizAnswer>();
        public ICollection<CourseReview> CourseReviews { get; set; } = new List<CourseReview>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }

    public class Instructor
    {
        [Key]
        public int InstructorID { get; set; }

        public int UserID { get; set; }

        public User User { get; set; } = null!;
        public ICollection<CourseAssignment> CourseAssignments { get; set; } = new List<CourseAssignment>();
    }

    public class Category
    {
        [Key] public int CategoryID { get; set; }
        [Required, MaxLength(100)] public string CategoryName { get; set; } = null!;
        [MaxLength(500)] public string? Description { get; set; }

        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }

    public class Course
    {
        [Key] public int CourseID { get; set; }
        public int? CategoryID { get; set; }
        
        [MaxLength(50)]
        public string? CourseCode { get; set; } // Mã khóa học (Ví dụ: ST-001)

        [Required, MaxLength(255)] public string CourseName { get; set; } = null!;
        [MaxLength(2000)] public string? Description { get; set; }
        [MaxLength(500)] public string? Thumbnail { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true;
        public int MaxStudents { get; set; } = 15;

        [MaxLength(100)] public string? Category { get; set; } // Extra columns from AI spec
        [MaxLength(500)] public string? Tags { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? AI_SearchMap { get; set; } // Dữ liệu tóm tắt phục vụ hệ gợi ý AI

        public Category? CategoryRef { get; set; }
        public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
        public ICollection<CourseDiscount> CourseDiscounts { get; set; } = new List<CourseDiscount>();
        public ICollection<CourseAssignment> CourseAssignments { get; set; } = new List<CourseAssignment>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<CourseReview> CourseReviews { get; set; } = new List<CourseReview>();
    }

    public class CourseDiscount
    {
        [Key] public int DiscountID { get; set; }
        public int CourseID { get; set; }
        public decimal DiscountPercent { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        [MaxLength(255)] public string? Description { get; set; }

        public Course Course { get; set; } = null!;
    }

    public class Lesson
    {
        [Key] public int LessonID { get; set; }
        public int CourseID { get; set; }
        [Required, MaxLength(255)] public string Title { get; set; } = null!;
        [MaxLength(1000)] public string? Description { get; set; }
        public int OrderNumber { get; set; }
        [MaxLength(500)] public string? MeetingLink { get; set; }
        [MaxLength(500)] public string? RecordLink { get; set; }
        public DateTime? LessonDate { get; set; }
        public bool IsPreview { get; set; } = false; // Đánh dấu bài học thử miễn phí

        public Course Course { get; set; } = null!;
        public ICollection<Material> Materials { get; set; } = new List<Material>();
        public ICollection<StudentAssignment> StudentAssignments { get; set; } = new List<StudentAssignment>();
        public ICollection<StudentProgress> StudentProgresses { get; set; } = new List<StudentProgress>();
    }

    public class Material
    {
        [Key] public int MaterialID { get; set; }
        public int LessonID { get; set; }
        [MaxLength(255)] public string? Title { get; set; }
        [Required, MaxLength(500)] public string FilePath { get; set; } = null!;
        public MaterialType Type { get; set; } = MaterialType.Document;

        public Lesson Lesson { get; set; } = null!;
    }

    public class CourseAssignment
    {
        [Key] public int AssignmentID { get; set; }
        public int CourseID { get; set; }
        public int InstructorID { get; set; }
        public decimal CommissionRate { get; set; }
        public AssignmentStatus Status { get; set; } = AssignmentStatus.Pending;
        [MaxLength(500)] public string? DeclineReason { get; set; }
        public DateTime AssignedAt { get; set; } = DateTime.Now;

        public Course Course { get; set; } = null!;
        public Instructor Instructor { get; set; } = null!;
    }

    public class Order
    {
        [Key] public int OrderID { get; set; }
        public int StudentID { get; set; }
        public int CourseID { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal PaidAmount { get; set; } = 0;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
        public DateTime OrderDate { get; set; } = DateTime.Now;
        [MaxLength(50)] public string? InvoiceNumber { get; set; } // Số hóa đơn (VD: ST-20240422-13)
        public DateTime? ExportedDate { get; set; } // Ngày xuất hóa đơn

        public User Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public class Payment
    {
        [Key] public int PaymentID { get; set; }
        public int OrderID { get; set; }
        public decimal Amount { get; set; }
        [MaxLength(50)] public string? PaymentMethod { get; set; }
        [MaxLength(500)] public string? Note { get; set; }
        public DateTime PaidAt { get; set; } = DateTime.Now;
        public int CreatedBy { get; set; } // Admin UserID

        public Order Order { get; set; } = null!;
        [ForeignKey("CreatedBy")]
        public User AdminCreator { get; set; } = null!;
    }

    public class Enrollment
    {
        [Key] public int EnrollmentID { get; set; }
        public int StudentID { get; set; }
        public int CourseID { get; set; }
        public int OrderID { get; set; }
        public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;
        public DateTime? SuspendedAt { get; set; }
        public DateTime? ResumedAt { get; set; }
        [MaxLength(500)] public string? SuspendReason { get; set; }
        public DateTime EnrolledAt { get; set; } = DateTime.Now;

        public User Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
        public Order Order { get; set; } = null!;
    }

    public class StudentProgress
    {
        [Key] public int ProgressID { get; set; }
        public int StudentID { get; set; }
        public int LessonID { get; set; }
        public bool IsCompleted { get; set; } = false;
        public DateTime? LastAccessed { get; set; }

        public User Student { get; set; } = null!;
        public Lesson Lesson { get; set; } = null!;
    }

    public class LessonCompletion
    {
        [Key] public int CompletionID { get; set; }
        public int StudentID { get; set; }
        public int LessonID { get; set; }
        public DateTime CompletedAt { get; set; } = DateTime.Now;

        public User Student { get; set; } = null!;
        public Lesson Lesson { get; set; } = null!;
    }

    public class StudentAssignment
    {
        [Key] public int AssignmentID { get; set; }
        public int LessonID { get; set; }
        [Required, MaxLength(255)] public string Title { get; set; } = null!;
        [MaxLength(1000)] public string? Description { get; set; }
        public AssignmentType Type { get; set; }
        public DateTime? Deadline { get; set; }

        public Lesson Lesson { get; set; } = null!;
        public ICollection<QuizQuestion> QuizQuestions { get; set; } = new List<QuizQuestion>();
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }

    public class QuizQuestion
    {
        [Key] public int QuestionID { get; set; }
        public int AssignmentID { get; set; }
        [Required, MaxLength(1000)] public string QuestionText { get; set; } = null!;
        [Required, MaxLength(500)] public string OptionA { get; set; } = null!;
        [Required, MaxLength(500)] public string OptionB { get; set; } = null!;
        [Required, MaxLength(500)] public string OptionC { get; set; } = null!;
        [Required, MaxLength(500)] public string OptionD { get; set; } = null!;
        public QuizOption CorrectOption { get; set; }
        public int OrderNumber { get; set; }

        public StudentAssignment Assignment { get; set; } = null!;
        public ICollection<QuizAnswer> Answers { get; set; } = new List<QuizAnswer>();
    }

    public class QuizAnswer
    {
        [Key] public int AnswerID { get; set; }
        public int QuestionID { get; set; }
        public int StudentID { get; set; }
        public QuizOption SelectedOption { get; set; }
        public bool? IsCorrect { get; set; }
        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        public QuizQuestion Question { get; set; } = null!;
        public User Student { get; set; } = null!;
    }

    public class Submission
    {
        [Key] public int SubmissionID { get; set; }
        public int AssignmentID { get; set; }
        public int StudentID { get; set; }
        [Required, MaxLength(500)] public string FilePath { get; set; } = null!;
        public DateTime SubmissionDate { get; set; } = DateTime.Now;
        [Column(TypeName = "decimal(4,1)")] public decimal? Grade { get; set; }
        [MaxLength(1000)] public string? Feedback { get; set; }

        public StudentAssignment Assignment { get; set; } = null!;
        public User Student { get; set; } = null!;
    }

    public class CourseReview
    {
        [Key] public int ReviewID { get; set; }
        public int StudentID { get; set; }
        public int CourseID { get; set; }
        public byte Rating { get; set; } // 1 to 5
        [MaxLength(1000)] public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsVisible { get; set; } = false;

        public User Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
    }

    public class Notification
    {
        [Key] public int NotificationID { get; set; }
        public int UserID { get; set; }
        [Required, MaxLength(255)] public string Title { get; set; } = null!;
        [Required, MaxLength(1000)] public string Message { get; set; } = null!;
        public NotificationType Type { get; set; } = NotificationType.System;
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public User User { get; set; } = null!;
    }

    public class ChatHistory
    {
        [Key] public int ChatID { get; set; }
        public int? UserID { get; set; }
        public int? CourseID { get; set; }
        [Required, MaxLength(2000)] public string Question { get; set; } = null!;
        [MaxLength(4000)] public string? Answer { get; set; }
        public ChatMode ChatMode { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public User? User { get; set; }
        public Course? Course { get; set; }
    }
 
    public class SystemSetting
    {
        [Key] public int SettingID { get; set; }
        [Required, MaxLength(100)] public string Key { get; set; } = null!;
        [Column(TypeName = "nvarchar(max)")] public string? Value { get; set; }
        [MaxLength(500)] public string? Description { get; set; }
    }
}
