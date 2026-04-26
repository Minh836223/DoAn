using Microsoft.EntityFrameworkCore;
using SmartTutor.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartTutor.Data
{
    public static class DbInitializer
    {
        private const string MeetLink = "https://meet.google.com/abc-defg-hij";
        private const string YoutubeLink = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        public static void Initialize(ApplicationDbContext context)
        {
            context.Database.Migrate();

            // ── Admin ────────────────────────────────────────────────
            if (!context.Users.Any(u => u.Role == UserRole.Admin))
            {
                context.Users.Add(new User
                {
                    FullName = "System Administrator",
                    Email = "admin@smarttutor.local",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Role = UserRole.Admin,
                    CreatedAt = DateTime.Now
                });
                context.SaveChanges();
            }

            // ── Categories ────────────────────────────────────────────
            var nameMap = new Dictionary<string, (string Name, string Desc)>
            {
                ["Programming"]  = ("Lập trình",             "Các khóa học phát triển phần mềm và lập trình."),
                ["Data Science"] = ("Khoa học Dữ liệu",      "Phân tích dữ liệu, học máy và trí tuệ nhân tạo."),
                ["Design"]       = ("Thiết kế",              "UI/UX, thiết kế đồ họa và chỉnh sửa video."),
                ["Business"]     = ("Kinh doanh & Phân tích","Quản lý, marketing, tài chính và phân tích nghiệp vụ (BA).")
            };

            if (!context.Categories.Any())
            {
                foreach (var kv in nameMap.Values)
                    context.Categories.Add(new Category { CategoryName = kv.Name, Description = kv.Desc });
                context.SaveChanges();
            }
            else
            {
                bool changed = false;
                foreach (var cat in context.Categories.ToList())
                {
                    if (nameMap.TryGetValue(cat.CategoryName, out var vn))
                    {
                        cat.CategoryName = vn.Name;
                        cat.Description  = vn.Desc;
                        changed = true;
                    }
                }
                if (changed) context.SaveChanges();
            }

            // ── Courses & Lessons (chỉ thêm khóa chưa tồn tại) ─────────
            var existingCourseNames = context.Courses.Select(c => c.CourseName).ToHashSet();

            var catLT   = context.Categories.First(c => c.CategoryName == "Lập trình");
            var catDS   = context.Categories.First(c => c.CategoryName == "Khoa học Dữ liệu");
            var catTK   = context.Categories.First(c => c.CategoryName == "Thiết kế");
            var catBA   = context.Categories.First(c => c.CategoryName == "Kinh doanh & Phân tích");

            // ════════════════════════════════════════════════════════════
            //  KHÓA 1 — Lập trình C# từ Cơ bản đến Nâng cao
            // ════════════════════════════════════════════════════════════
            var csharp = new Course
            {
                CourseName  = "Lập trình C# từ Cơ bản đến Nâng cao",
                Description = "Khóa học toàn diện về ngôn ngữ C# trên nền tảng .NET, từ cú pháp cơ bản, OOP, LINQ, xử lý bất đồng bộ đến Entity Framework Core và xây dựng ứng dụng thực tế.",
                Thumbnail   = "/images/courses/programming.png",
                Price       = 1500000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Lập trình",
                Tags        = "C#,OOP,.NET,LINQ,EF Core,Backend",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1,  Title = "Giới thiệu C# và nền tảng .NET",           Description = "- .NET là gì? Lịch sử và các phiên bản\n- Cài đặt Visual Studio / VS Code\n- Cấu trúc một chương trình C# đơn giản\n- Viết chương trình \"Hello World\" đầu tiên",                                                                                            MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,1,8,0,0) },
                    new Lesson { OrderNumber = 2,  Title = "Biến, Kiểu dữ liệu và Toán tử",           Description = "- Các kiểu dữ liệu cơ bản: int, float, double, string, bool, char\n- Khai báo và gán biến (var, const)\n- Toán tử số học, so sánh, logic\n- Type casting: implicit và explicit",                                                                                MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,8,0,0) },
                    new Lesson { OrderNumber = 3,  Title = "Cấu trúc điều kiện",                        Description = "- Lệnh if / else if / else\n- Toán tử ba ngôi (ternary)\n- Switch / switch expression (C# 8+)\n- Bài tập: Phân loại điểm học sinh",                                                                                                                           MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,8,0,0) },
                    new Lesson { OrderNumber = 4,  Title = "Vòng lặp",                                  Description = "- Vòng lặp for, while, do-while\n- Lệnh break và continue\n- Vòng lặp lồng nhau (nested loop)\n- Bài tập: In bảng cửu chương, tam giác số",                                                                                                                   MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,7,8,0,0) },
                    new Lesson { OrderNumber = 5,  Title = "Mảng (Array) và Chuỗi (String)",            Description = "- Khai báo và khởi tạo mảng 1 chiều, đa chiều\n- Các thao tác chuỗi: Split, Trim, Contains, Replace\n- Lớp StringBuilder\n- Bài tập: Sắp xếp mảng, xử lý chuỗi",                                                                                             MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,8,0,0) },
                    new Lesson { OrderNumber = 6,  Title = "Class và Object",                            Description = "- Class là gì? Object là gì?\n- Thuộc tính (Property), Phương thức (Method)\n- Constructor và Destructor\n- Từ khóa this",                                                                                                                                   MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,8,0,0) },
                    new Lesson { OrderNumber = 7,  Title = "Tính đóng gói (Encapsulation)",             Description = "- Access modifiers: public, private, protected, internal\n- Property với get/set\n- Auto-implemented properties\n- Bài tập: Xây dựng class BankAccount",                                                                                                       MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,13,8,0,0) },
                    new Lesson { OrderNumber = 8,  Title = "Tính kế thừa (Inheritance)",               Description = "- Kế thừa đơn trong C#\n- Từ khóa base, override, virtual\n- Sealed class\n- Bài tập: Phân cấp nhân viên (Employee, Manager)",                                                                                                                              MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,15,8,0,0) },
                    new Lesson { OrderNumber = 9,  Title = "Tính đa hình (Polymorphism)",               Description = "- Method overloading và overriding\n- Abstract class và abstract method\n- Ứng dụng đa hình trong thiết kế hệ thống\n- Bài tập: Hệ thống tính lương đa hình",                                                                                               MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,17,8,0,0) },
                    new Lesson { OrderNumber = 10, Title = "Interface",                                  Description = "- Định nghĩa và implement Interface\n- Multiple interface implementation\n- Interface vs Abstract Class\n- Bài tập: Interface IShape, tính diện tích các hình",                                                                                                MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,19,8,0,0) },
                    new Lesson { OrderNumber = 11, Title = "Namespace, Enum và Struct",                  Description = "- Tổ chức code với Namespace\n- Kiểu liệt kê Enum\n- Struct vs Class\n- Bài tập: Enum trạng thái đơn hàng",                                                                                                                                               MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,21,8,0,0) },
                    new Lesson { OrderNumber = 12, Title = "Static, Partial Class và Extension Method",  Description = "- Static member và static class\n- Partial class\n- Extension method\n- Bài tập: Mở rộng class String",                                                                                                                                                    MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,23,8,0,0) },
                    new Lesson { OrderNumber = 13, Title = "Xử lý ngoại lệ (Exception Handling)",       Description = "- try / catch / finally\n- Các loại Exception phổ biến\n- Tạo Custom Exception\n- Bài tập: Xử lý lỗi nhập liệu",                                                                                                                                           MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,25,8,0,0) },
                    new Lesson { OrderNumber = 14, Title = "Collections – List và Dictionary",           Description = "- List<T>: Add, Remove, Find, Sort\n- Dictionary<K,V>: CRUD\n- Khi nào dùng List vs Dictionary\n- Bài tập: Quản lý danh sách sinh viên",                                                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,27,8,0,0) },
                    new Lesson { OrderNumber = 15, Title = "Collections – Queue, Stack, HashSet",        Description = "- Queue: FIFO – ứng dụng hàng chờ\n- Stack: LIFO – ứng dụng lịch sử thao tác\n- HashSet: Tập hợp không trùng lặp\n- Bài tập: Kiểm tra chuỗi palindrome với Stack",                                                                                     MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,29,8,0,0) },
                    new Lesson { OrderNumber = 16, Title = "Generics",                                   Description = "- Generic class và generic method\n- Constraints (where T : class, new())\n- Lợi ích của Generic trong thiết kế thư viện\n- Bài tập: Xây dựng lớp Repository<T>",                                                                                         MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,1,8,0,0) },
                    new Lesson { OrderNumber = 17, Title = "Delegates, Events và Lambda",                Description = "- Delegate là gì? Func, Action, Predicate\n- Event và event handler\n- Lambda expression\n- Bài tập: Bộ lọc danh sách với Predicate",                                                                                                                     MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,3,8,0,0) },
                    new Lesson { OrderNumber = 18, Title = "LINQ – Truy vấn tập hợp dữ liệu",          Description = "- LINQ là gì? Query syntax vs Method syntax\n- Where, Select, OrderBy, GroupBy, Join\n- Deferred execution\n- Bài tập: Lọc và thống kê danh sách điểm",                                                                                                   MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,8,0,0) },
                    new Lesson { OrderNumber = 19, Title = "LINQ Nâng cao",                              Description = "- SelectMany, Aggregate, Zip\n- Anonymous types và object initializers\n- LINQ to XML cơ bản\n- Bài tập: Tổng hợp báo cáo bán hàng",                                                                                                                       MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,7,8,0,0) },
                    new Lesson { OrderNumber = 20, Title = "Làm việc với File và Thư mục",              Description = "- Đọc/ghi file text với StreamReader/StreamWriter\n- File và Directory class\n- Xử lý file JSON với System.Text.Json\n- Bài tập: Lưu và đọc danh sách sản phẩm từ JSON",                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,9,8,0,0) },
                    new Lesson { OrderNumber = 21, Title = "Serialization và JSON",                      Description = "- JSON Serialization / Deserialization\n- Thuộc tính [JsonPropertyName], [JsonIgnore]\n- Làm việc với file cấu hình appsettings.json\n- Bài tập: Đọc cấu hình và parse dữ liệu API mẫu",                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,11,8,0,0) },
                    new Lesson { OrderNumber = 22, Title = "Async / Await cơ bản",                       Description = "- Tại sao cần lập trình bất đồng bộ?\n- Task và Task<T>\n- async / await pattern\n- Bài tập: Gọi API giả lập với HttpClient",                                                                                                                              MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,13,8,0,0) },
                    new Lesson { OrderNumber = 23, Title = "Xử lý song song với Task",                   Description = "- Task.Run, Task.WhenAll, Task.WhenAny\n- CancellationToken\n- Deadlock và cách tránh\n- Bài tập: Tải song song nhiều URL",                                                                                                                                MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,15,8,0,0) },
                    new Lesson { OrderNumber = 24, Title = "HttpClient và gọi REST API",                 Description = "- HttpClient cơ bản\n- GET / POST / PUT / DELETE\n- Deserialize JSON response\n- Bài tập: Gọi API thật (JSONPlaceholder/OpenWeatherMap)",                                                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,17,8,0,0) },
                    new Lesson { OrderNumber = 25, Title = "Giới thiệu Entity Framework Core",           Description = "- ORM là gì? EF Core vs ADO.NET\n- Code-First vs Database-First\n- Cài đặt NuGet và cấu hình DbContext\n- Tạo Migration đầu tiên",                                                                                                                        MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,19,8,0,0) },
                    new Lesson { OrderNumber = 26, Title = "CRUD với Entity Framework Core",             Description = "- Add, SaveChanges, Find, Remove\n- Truy vấn với LINQ to EF\n- Tracking vs No-Tracking query\n- Bài tập: Quản lý sản phẩm với DB",                                                                                                                        MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,21,8,0,0) },
                    new Lesson { OrderNumber = 27, Title = "Quan hệ trong EF Core",                      Description = "- One-to-Many, Many-to-Many\n- Fluent API vs Data Annotations\n- Include (Eager Loading)\n- Bài tập: Hệ thống đơn hàng – sản phẩm",                                                                                                                       MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,23,8,0,0) },
                    new Lesson { OrderNumber = 28, Title = "Repository Pattern và Unit of Work",         Description = "- Tại sao cần Repository Pattern?\n- Xây dựng IRepository<T> và implementation\n- Unit of Work pattern\n- Bài tập: Refactor hệ thống quản lý đơn hàng",                                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,25,8,0,0) },
                    new Lesson { OrderNumber = 29, Title = "Dự án: Ứng dụng quản lý Thư viện",          Description = "- Thiết kế class diagram: Sách, Thành viên, Mượn trả\n- Áp dụng OOP + LINQ + EF Core\n- Xử lý ngoại lệ và validation đầy đủ\n- Demo và code review",                                                                                                     MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,27,8,0,0) },
                    new Lesson { OrderNumber = 30, Title = "Best Practices và Hướng phát triển tiếp",   Description = "- Clean Code trong C#: naming convention, DRY, SOLID\n- NuGet packages phổ biến nên biết\n- Lộ trình tiếp theo: ASP.NET Core MVC / Web API\n- Tổng kết khóa học và Q&A",                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,29,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 2 — Lập trình Python cơ bản
            // ════════════════════════════════════════════════════════════
            var python = new Course
            {
                CourseName  = "Lập trình Python cơ bản",
                Description = "Khóa học Python dành cho người mới bắt đầu, từ cú pháp cơ bản đến xử lý dữ liệu và tự động hóa với Python.",
                Thumbnail   = "/images/courses/programming.png",
                Price       = 1200000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Lập trình",
                Tags        = "Python,OOP,Automation,Script",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giới thiệu Python và môi trường lập trình",  Description = "- Python là gì? Ứng dụng thực tế\n- Cài đặt Python và VSCode\n- Chạy script Python đầu tiên\n- Jupyter Notebook cơ bản", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Biến, kiểu dữ liệu và toán tử",              Description = "- int, float, str, bool\n- f-string và format chuỗi\n- Toán tử số học, so sánh, logic\n- input() và print()", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,4,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Cấu trúc điều kiện và vòng lặp",             Description = "- if / elif / else\n- for, while, break, continue\n- List comprehension\n- Bài tập: FizzBuzz, số nguyên tố", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,6,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Hàm (Function)",                              Description = "- Định nghĩa hàm, tham số, return\n- *args và **kwargs\n- Lambda function\n- Scope: local và global", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "List, Tuple, Set và Dictionary",              Description = "- Thao tác với List, Tuple, Set\n- Dictionary: CRUD\n- Nested collections\n- Bài tập: Quản lý danh bạ điện thoại", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,10,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 3 — Khoa học Dữ liệu với Python
            // ════════════════════════════════════════════════════════════
            var datascience = new Course
            {
                CourseName  = "Khoa học Dữ liệu với Python",
                Description = "Khóa học Data Science toàn diện: phân tích dữ liệu với Pandas, trực quan hóa với Matplotlib/Seaborn và xây dựng mô hình Machine Learning với Scikit-learn.",
                Thumbnail   = "/images/courses/datascience.png",
                Price       = 2000000,
                IsActive    = true,
                CategoryID  = catDS.CategoryID,
                Category    = "Khoa học Dữ liệu",
                Tags        = "Python,Pandas,Scikit-learn,Machine Learning,Data Analysis",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giới thiệu Data Science và hệ sinh thái Python", Description = "- Data Science là gì? Lộ trình học\n- Cài đặt Anaconda, Jupyter\n- Numpy cơ bản: mảng, phép tính ma trận\n- Bài tập: Phân tích mảng số học", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Pandas – Phân tích dữ liệu bảng",                Description = "- DataFrame và Series\n- Đọc CSV/Excel, lọc, sắp xếp dữ liệu\n- Xử lý giá trị thiếu (NaN)\n- Bài tập: Phân tích bộ dữ liệu Titanic", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Trực quan hóa dữ liệu",                          Description = "- Matplotlib: line, bar, scatter, pie chart\n- Seaborn: heatmap, boxplot, pairplot\n- Plotly: biểu đồ tương tác\n- Bài tập: Dashboard phân tích doanh thu", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Machine Learning cơ bản với Scikit-learn",       Description = "- Supervised vs Unsupervised Learning\n- Linear Regression\n- Train/Test Split, Cross Validation\n- Bài tập: Dự đoán giá nhà", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Phân loại và đánh giá mô hình",                  Description = "- Logistic Regression, Decision Tree, Random Forest\n- Confusion Matrix, Precision, Recall, F1\n- Hyperparameter tuning với GridSearchCV\n- Bài tập: Phân loại email spam", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,14,9,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 4 — Trí tuệ nhân tạo và Deep Learning
            // ════════════════════════════════════════════════════════════
            var deeplearning = new Course
            {
                CourseName  = "Trí tuệ Nhân tạo và Deep Learning",
                Description = "Khóa học AI/Deep Learning: từ mạng nơ-ron nhân tạo, CNN, RNN đến xây dựng ứng dụng AI thực tế với TensorFlow và Keras.",
                Thumbnail   = "/images/courses/datascience.png",
                Price       = 2500000,
                IsActive    = true,
                CategoryID  = catDS.CategoryID,
                Category    = "Khoa học Dữ liệu",
                Tags        = "AI,Deep Learning,TensorFlow,Keras,CNN,RNN",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giới thiệu AI và Neural Network",        Description = "- AI, ML, DL – phân biệt và quan hệ\n- Mạng nơ-ron nhân tạo (ANN)\n- Hàm kích hoạt: ReLU, Sigmoid, Softmax\n- Bài tập: Hiểu forward propagation", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "TensorFlow và Keras cơ bản",             Description = "- Cài đặt TensorFlow\n- Xây dựng mô hình Sequential\n- Compile, fit, evaluate\n- Bài tập: Phân loại ảnh MNIST (chữ số viết tay)", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,6,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Mạng tích chập (CNN)",                   Description = "- Convolutional Layer, Pooling Layer\n- Kiến trúc CNN phổ biến (VGG, ResNet)\n- Transfer Learning\n- Bài tập: Phân loại ảnh mèo/chó", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Mạng hồi tiếp (RNN/LSTM)",               Description = "- RNN và vấn đề Vanishing Gradient\n- LSTM và GRU\n- Ứng dụng xử lý chuỗi thời gian\n- Bài tập: Dự đoán giá cổ phiếu", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,12,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Dự án tổng kết – Chatbot AI đơn giản",   Description = "- Xây dựng chatbot với NLP + LSTM\n- Tiền xử lý văn bản (tokenize, padding)\n- Training và deployment\n- Demo sản phẩm cuối khóa", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,15,9,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 5 — UI/UX Design cơ bản với Figma
            // ════════════════════════════════════════════════════════════
            var uiux = new Course
            {
                CourseName  = "UI/UX Design cơ bản với Figma",
                Description = "Khóa học thiết kế giao diện và trải nghiệm người dùng với Figma – từ nguyên lý thiết kế, wireframe, prototype đến design system.",
                Thumbnail   = "/images/courses/design.png",
                Price       = 1000000,
                IsActive    = true,
                CategoryID  = catTK.CategoryID,
                Category    = "Thiết kế",
                Tags        = "Figma,UI,UX,Wireframe,Prototype,Design System",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giới thiệu UI/UX và Figma",                 Description = "- UI vs UX – khác nhau như thế nào?\n- Cài đặt Figma, giao diện và shortcut\n- Frame, Layer, Component cơ bản\n- Bài tập: Thiết kế màn hình đăng nhập", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,10,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Nguyên lý thiết kế giao diện",              Description = "- Color theory và Typography\n- Contrast, Alignment, Proximity\n- Grid system và Spacing\n- Bài tập: Phân tích giao diện các app phổ biến", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,10,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Wireframe và User Flow",                     Description = "- Low-fi vs High-fi wireframe\n- Vẽ user flow cho ứng dụng\n- Công cụ: FigJam\n- Bài tập: Wireframe app đặt đồ ăn", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,10,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Component và Design System",                 Description = "- Tạo và tái sử dụng Component\n- Auto Layout\n- Xây dựng Design System nhỏ (Button, Input, Card)\n- Bài tập: Thư viện component cho app mobile", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,10,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Prototype và Kiểm thử người dùng",          Description = "- Tạo prototype tương tác trong Figma\n- Usability Testing cơ bản\n- Handoff cho developer\n- Bài tập: Prototype hoàn chỉnh app 5 màn hình", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,14,10,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 6 — Thiết kế đồ họa với Adobe Illustrator
            // ════════════════════════════════════════════════════════════
            var graphic = new Course
            {
                CourseName  = "Thiết kế đồ họa với Adobe Illustrator",
                Description = "Làm chủ Adobe Illustrator để tạo logo, banner, icon và ấn phẩm truyền thông chuyên nghiệp.",
                Thumbnail   = "/images/courses/design.png",
                Price       = 900000,
                IsActive    = true,
                CategoryID  = catTK.CategoryID,
                Category    = "Thiết kế",
                Tags        = "Illustrator,Graphic Design,Logo,Vector,Adobe",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Làm quen Adobe Illustrator",       Description = "- Giao diện, workspace và công cụ cơ bản\n- Artboard và document setup\n- Pen Tool cơ bản\n- Bài tập: Vẽ icon đơn giản", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,10,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Màu sắc và Typography",             Description = "- Color Picker, Swatches, Gradient\n- Chọn và phối font chữ\n- Paragraph Styles\n- Bài tập: Thiết kế tờ rơi A5", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,6,10,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Thiết kế Logo",                     Description = "- Quy trình thiết kế logo chuyên nghiệp\n- Pen Tool nâng cao\n- Pathfinder và Shape Builder\n- Bài tập: Logo cá nhân / thương hiệu nhỏ", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,10,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Banner và ấn phẩm truyền thông",    Description = "- Thiết kế banner mạng xã hội\n- Clipping Mask và Opacity\n- Export đúng định dạng (PNG, SVG, PDF)\n- Bài tập: Bộ ảnh bìa Facebook/Instagram", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,12,10,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Dự án cuối – Bộ nhận diện thương hiệu", Description = "- Logo + màu sắc + font thương hiệu\n- Business card, letterhead\n- Trình bày portfolio\n- Demo và phản hồi", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,15,10,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 7 — IT Business Analyst (đã có trong DB, thêm để seed trên DB mới)
            // ════════════════════════════════════════════════════════════
            var itba = new Course
            {
                CourseName  = "IT Business Analyst",
                Description = "Khóa học đào tạo IT Business Analyst chuyên nghiệp: từ tư duy phân tích nghiệp vụ, khai thác yêu cầu, mô hình hóa quy trình đến kỹ năng làm việc với stakeholder trong dự án CNTT.",
                Thumbnail   = "/images/courses/business.png",
                Price       = 1800000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & Phân tích",
                Tags        = "BA,Business Analysis,BABOK,Requirements,Agile,Scrum,SDLC",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1,  Title = "Giới thiệu về IT BA",                      Description = "- Các khái niệm cơ bản về Business Analysis, Business Analyst\n- Tầm quan trọng của BA trong doanh nghiệp\n- Năng lực và kỹ năng cốt lõi của BA (Competency of Business Analysis)\n- Con đường sự nghiệp của BA (BA Career Roadmap)", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,26,17,58,0) },
                    new Lesson { OrderNumber = 2,  Title = "Các khái niệm cốt lõi của BA và Tư duy phân tích", Description = "- Mô hình khái niệm cốt lõi của BA\n- Các vùng kiến thức và kỹ năng cần thiết của BA\n- Các loại hình dự án", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,26,20,21,0) },
                    new Lesson { OrderNumber = 3,  Title = "Vòng đời phát triển phần mềm (SDLC)",         Description = "- Các giai đoạn trong quy trình SDLC (Planning/Defining/Designing/Coding/Testing/Deployment/Maintain)\n- Hoạt động Business Analysis trong dự án CNTT\n- Nhiệm vụ của BA trong mô hình Waterfall\n- Nhiệm vụ của BA trong mô hình Agile/Scrum\n- Vẽ sơ đồ vai trò BA trong Agile và Waterfall", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,26,20,31,0) },
                    new Lesson { OrderNumber = 4,  Title = "Thu thập và khai thác yêu cầu",              Description = "- Khai thác yêu cầu là gì? Tầm quan trọng\n- Xác định nguồn yêu cầu (Stakeholder/Document)\n- Phân tích Stakeholder\n- Các bước khai thác yêu cầu hiệu quả theo BABOK\n- Định nghĩa Scope và cách tránh Scope creep\n- Tạo Stakeholder Map cho hệ thống đăng ký học online", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,27,5,22,0) },
                    new Lesson { OrderNumber = 5,  Title = "Kỹ thuật phân tích yêu cầu",                 Description = "- Interview, Focus Group\n- Workshop requirement\n- Document Analysis, Interface Analysis, Survey and Questionnaire\n- Brainstorming, Prototype, Observation\n- Process Analysis, Process Modelling\n- Phân tích yêu cầu chức năng/non-chức năng của ứng dụng gọi xe", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,27,5,45,0) },
                    new Lesson { OrderNumber = 6,  Title = "Mô hình hóa quy trình nghiệp vụ (BPMN)",    Description = "- BPMN là gì? Các phần tử cơ bản\n- Vẽ quy trình mua hàng, thanh toán\n- Swimlane Diagram\n- Bài tập: Mô hình hóa quy trình xử lý đơn hàng online", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,1,8,0,0) },
                    new Lesson { OrderNumber = 7,  Title = "Use Case và User Story",                      Description = "- Use Case Diagram: Actor, Use Case, Relationship\n- Viết Use Case Specification\n- User Story: As a... I want... So that...\n- Acceptance Criteria\n- Bài tập: Viết User Stories cho app đặt lịch khám bệnh", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,8,0,0) },
                    new Lesson { OrderNumber = 8,  Title = "Đặc tả yêu cầu phần mềm (SRS/BRD)",         Description = "- SRS vs BRD vs FRD\n- Cấu trúc tài liệu SRS chuẩn IEEE\n- Business Rules\n- Bài tập: Viết SRS cho module quản lý học viên", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,8,0,0) },
                    new Lesson { OrderNumber = 9,  Title = "Data Modeling cho BA",                       Description = "- ER Diagram và Data Dictionary\n- Xác định entities, attributes, relationships\n- Data Flow Diagram (DFD)\n- Bài tập: Thiết kế ERD cho hệ thống quản lý thư viện", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,7,8,0,0) },
                    new Lesson { OrderNumber = 10, Title = "BA trong môi trường Agile/Scrum",             Description = "- Vai trò BA vs Product Owner\n- Backlog Refinement\n- Sprint Planning và Definition of Done\n- Làm việc với Jira/Confluence\n- Bài tập: Xây dựng Product Backlog cho app ví điện tử", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 8 — Quản trị Dự án CNTT (PMP/PMI cơ bản)
            // ════════════════════════════════════════════════════════════
            var pm = new Course
            {
                CourseName  = "Quản trị Dự án CNTT (PMP cơ bản)",
                Description = "Khóa học quản lý dự án CNTT theo chuẩn PMI: lập kế hoạch, quản lý phạm vi, chi phí, rủi ro và tích hợp phương pháp Agile vào quản lý dự án.",
                Thumbnail   = "/images/courses/business.png",
                Price       = 1600000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & Phân tích",
                Tags        = "PMP,Project Management,Agile,Risk,PMBOK",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Tổng quan Quản trị Dự án",          Description = "- Dự án là gì? PM là ai?\n- PMBOK Guide và 5 nhóm quy trình\n- 10 lĩnh vực kiến thức\n- So sánh Waterfall và Agile", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Khởi động dự án (Initiating)",       Description = "- Project Charter\n- Xác định Stakeholders\n- Phân tích SWOT\n- Bài tập: Viết Project Charter cho dự án web thương mại điện tử", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Lập kế hoạch dự án",                 Description = "- WBS (Work Breakdown Structure)\n- Lên lịch với Gantt Chart\n- Ước tính chi phí (Cost Estimation)\n- Bài tập: Lập kế hoạch dự án xây dựng app mobile", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Quản lý Rủi ro",                      Description = "- Risk Register\n- Phân tích định tính và định lượng rủi ro\n- Chiến lược ứng phó rủi ro\n- Bài tập: Xây dựng Risk Register cho dự án ERP", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Giám sát và kết thúc dự án",         Description = "- KPI và Earned Value Management\n- Change Management\n- Lessons Learned\n- Bài tập: Đánh giá tiến độ dự án theo EVM", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,14,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 9 — Vibe Coding: Lập trình theo phong cách AI-Assisted
            // ════════════════════════════════════════════════════════════
            var vibeCoding = new Course
            {
                CourseName  = "Vibe Coding: Lập trình cùng AI",
                Description = "Khóa học theo xu hướng Vibe Coding – lập trình nhanh, sáng tạo với sự hỗ trợ của AI (GitHub Copilot, ChatGPT, Cursor). Học cách prompting hiệu quả, review code AI sinh ra và xây dựng sản phẩm thực tế trong thời gian ngắn.",
                Price       = 1990000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Lập trình",
                Tags        = "AI,Copilot,ChatGPT,Cursor,Vibe Coding,Productivity",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Vibe Coding là gì? Tại sao là tương lai?",        Description = "- Định nghĩa Vibe Coding và xu hướng AI-Assisted Development\n- So sánh lập trình truyền thống vs lập trình cùng AI\n- Các công cụ: GitHub Copilot, Cursor, ChatGPT, Claude\n- Demo: Xây dựng một trang web đơn giản trong 10 phút", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,1,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Làm chủ GitHub Copilot",                           Description = "- Cài đặt và cấu hình GitHub Copilot\n- Copilot Chat vs inline suggestions\n- Viết comments hiệu quả để Copilot hiểu ý định\n- Bài tập: Xây dựng CRUD API với Copilot", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,3,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Prompting cho lập trình viên",                     Description = "- Kỹ thuật viết prompt hiệu quả cho code\n- Prompt patterns: Role, Context, Example, Format\n- Debug và refactor code bằng AI\n- Bài tập: Sửa 5 bug phức tạp chỉ bằng prompt", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Cursor IDE – Lập trình siêu tốc",                  Description = "- Giới thiệu Cursor và tính năng nổi bật\n- Composer: Viết toàn bộ feature chỉ một prompt\n- Chat với codebase: hiểu code người khác viết\n- Bài tập: Clone một landing page bằng Cursor trong 30 phút", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,7,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Dự án cuối: Xây dựng SaaS mini bằng Vibe Coding",  Description = "- Lên ý tưởng và thiết kế nhanh với AI\n- Build backend API + frontend trong 1 buổi\n- Deploy lên Vercel/Netlify\n- Demo và thuyết trình sản phẩm", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,9,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 10 — Bootcamp Lập trình Web Full-Stack
            // ════════════════════════════════════════════════════════════
            var bootcamp = new Course
            {
                CourseName  = "Bootcamp Lập trình Web Full-Stack",
                Description = "Chương trình đào tạo tăng tốc (Bootcamp) lập trình web Full-Stack: HTML/CSS, JavaScript, React, Node.js, cơ sở dữ liệu và deploy ứng dụng thực tế. Phù hợp người muốn chuyển ngành nhanh.",
                Price       = 5900000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Lập trình",
                Tags        = "HTML,CSS,JavaScript,React,NodeJS,Full-Stack,Bootcamp",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "HTML & CSS – Nền tảng Web",                 Description = "- Cấu trúc HTML5 semantic\n- CSS Flexbox và Grid\n- Responsive Design với Media Query\n- Bài tập: Clone trang landing page Spotify", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,1,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "JavaScript từ cơ bản đến ES6+",             Description = "- DOM Manipulation\n- Event handling\n- Promises, async/await\n- Fetch API và làm việc với JSON", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,3,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "React.js – Xây dựng UI hiện đại",          Description = "- Component, Props, State\n- React Hooks: useState, useEffect, useContext\n- React Router\n- Bài tập: Xây dựng app Todo-list với React", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,5,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Node.js & Express – Backend API",           Description = "- REST API với Express.js\n- Middleware, Router\n- Kết nối MongoDB với Mongoose\n- Authentication với JWT", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,7,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Deploy & CI/CD cho người mới",              Description = "- Deploy frontend lên Vercel\n- Deploy backend lên Railway/Render\n- GitHub Actions cơ bản\n- Bài tập: Deploy toàn bộ ứng dụng e-commerce mini", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,9,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 11 — Data Engineer từ Cơ bản đến Thực chiến
            // ════════════════════════════════════════════════════════════
            var dataEngineer = new Course
            {
                CourseName  = "Data Engineer từ Cơ bản đến Thực chiến",
                Description = "Khóa học Data Engineering: xây dựng data pipeline, ETL/ELT, data warehouse với SQL, Spark, Airflow và các công nghệ cloud phổ biến (AWS/GCP).",
                Price       = 2800000,
                IsActive    = true,
                CategoryID  = catDS.CategoryID,
                Category    = "Khoa học Dữ liệu",
                Tags        = "Data Engineering,ETL,Spark,Airflow,SQL,Pipeline,AWS",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Data Engineer là ai? Lộ trình học",         Description = "- DE vs DA vs DS – khác biệt và phối hợp\n- Hệ sinh thái công nghệ Data Engineer\n- Data Pipeline là gì?\n- Bài tập: Phân tích kiến trúc dữ liệu thực tế tại Netflix", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,2,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "SQL nâng cao cho Data Engineer",             Description = "- Window Functions: ROW_NUMBER, RANK, LAG, LEAD\n- CTE và Recursive queries\n- Query optimization và explain plan\n- Bài tập: Phân tích dữ liệu bán hàng 1 triệu dòng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Xây dựng ETL Pipeline với Python",          Description = "- ETL vs ELT\n- Pandas và PySpark cho xử lý dữ liệu lớn\n- Xử lý dữ liệu dirty: missing, duplicate, outlier\n- Bài tập: Pipeline ETL từ CSV → PostgreSQL", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,8,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Apache Airflow – Orchestration",             Description = "- DAG (Directed Acyclic Graph) là gì?\n- Viết Airflow DAG cơ bản\n- Schedule và Monitor pipeline\n- Bài tập: Tự động hóa pipeline chạy hàng ngày", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,11,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Data Warehouse & Cloud Storage",             Description = "- Data Warehouse vs Data Lake vs Data Lakehouse\n- BigQuery / Redshift cơ bản\n- Partitioning và Clustering\n- Bài tập: Xây dựng mini data warehouse trên Google BigQuery", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,14,9,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 12 — Software Engineering Chuyên nghiệp
            // ════════════════════════════════════════════════════════════
            var softwareEng = new Course
            {
                CourseName  = "Software Engineering Chuyên nghiệp",
                Description = "Khóa học Kỹ thuật Phần mềm: quy trình phát triển phần mềm, design patterns, clean code, kiến trúc hệ thống, DevOps cơ bản và kỹ năng làm việc nhóm trong dự án thực tế.",
                Price       = 3900000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Lập trình",
                Tags        = "Software Engineering,Design Patterns,Clean Code,Architecture,DevOps,Git",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Quy trình phát triển phần mềm",             Description = "- SDLC: Waterfall, Agile, Scrum, Kanban\n- Vai trò trong team: Dev, QA, BA, PM\n- Git workflow: branching strategy\n- Bài tập: Tạo repo và thực hành Git Flow", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,2,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Clean Code và Code Review",                  Description = "- Nguyên tắc SOLID\n- DRY, KISS, YAGNI\n- Viết code dễ đọc, dễ maintain\n- Thực hành Code Review trong nhóm", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Design Patterns phổ biến",                   Description = "- Creational: Singleton, Factory, Builder\n- Structural: Adapter, Decorator, Facade\n- Behavioral: Observer, Strategy, Command\n- Bài tập: Áp dụng Observer pattern cho hệ thống thông báo", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,8,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Kiến trúc Phần mềm",                         Description = "- Monolith vs Microservices\n- MVC, MVP, MVVM\n- RESTful API design chuẩn\n- Bài tập: Thiết kế kiến trúc hệ thống đặt vé máy bay", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,11,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Testing và CI/CD",                           Description = "- Unit Test, Integration Test, E2E Test\n- Test-Driven Development (TDD)\n- Thiết lập CI/CD với GitHub Actions\n- Bài tập: Viết test coverage 80% cho một module", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,14,8,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 13 — Chiến lược Marketing TikTok
            // ════════════════════════════════════════════════════════════
            var tiktokMarketing = new Course
            {
                CourseName  = "Chiến lược Marketing TikTok",
                Description = "Khóa học TikTok Marketing từ A-Z: xây dựng kênh TikTok, sản xuất nội dung viral, tối ưu thuật toán, chạy quảng cáo TikTok Ads và đo lường hiệu quả chiến dịch.",
                Price       = 800000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & Phân tích",
                Tags        = "TikTok,Marketing,Content,Ads,Social Media,Viral",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "TikTok Marketing tổng quan",                Description = "- TikTok algorithm hoạt động như thế nào?\n- For You Page (FYP) và cách lên xu hướng\n- So sánh TikTok với Instagram Reels, YouTube Shorts\n- Phân tích case study kênh TikTok triệu view", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,3,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Xây dựng kênh TikTok từ 0",                 Description = "- Chọn niche và định vị kênh\n- Tối ưu profile: avatar, bio, link\n- Content pillar và content calendar\n- Bài tập: Setup kênh TikTok hoàn chỉnh", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,6,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Sản xuất video TikTok viral",               Description = "- Hook 3 giây đầu tiên\n- Cấu trúc video: Hook → Body → CTA\n- Công thức nội dung: Edutainment, Story, Trend\n- Công cụ edit: CapCut, VN, Canva\n- Bài tập: Quay và edit 3 video theo 3 công thức", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,9,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "TikTok Ads – Quảng cáo TikTok",             Description = "- Các loại TikTok Ads: In-Feed, TopView, Branded Hashtag\n- Thiết lập TikTok Business Account\n- Target audience và tối ưu ngân sách\n- Bài tập: Chạy chiến dịch TikTok Ads ngân sách 500k", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,12,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Đo lường và tối ưu chiến dịch",             Description = "- TikTok Analytics: Rate, CTR, CVR\n- A/B Testing nội dung\n- Chuyển đổi follower thành khách hàng\n- Bài tập: Báo cáo phân tích kênh TikTok thực tế", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,15,9,0,0) },
                }
            };

            // ════════════════════════════════════════════════════════════
            //  KHÓA 14 — Kinh doanh Online 4.0 với AI
            // ════════════════════════════════════════════════════════════
            var bizAI = new Course
            {
                CourseName  = "Kinh doanh Online 4.0 với AI",
                Description = "Khóa học kinh doanh online thời đại AI: xây dựng thương hiệu cá nhân, bán hàng đa kênh, tự động hóa quy trình bằng AI, phân tích dữ liệu khách hàng và tăng trưởng bền vững.",
                Price       = 1200000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & Phân tích",
                Tags        = "Kinh doanh,AI,Online Business,Automation,E-commerce,Brand",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Kinh doanh online 4.0 – Bức tranh tổng thể", Description = "- Xu hướng kinh doanh online 2024-2025\n- AI đang thay đổi kinh doanh như thế nào?\n- Mô hình kinh doanh: D2C, Dropship, Affiliate, SaaS\n- Bài tập: Xác định mô hình kinh doanh phù hợp với bản thân", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,4,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Xây dựng thương hiệu cá nhân với AI",         Description = "- Personal Branding trong thời đại AI\n- Dùng AI tạo nội dung: ChatGPT, Midjourney, Canva AI\n- Xây dựng website/landing page với AI (Durable, Wix AI)\n- Bài tập: Tạo bộ nhận diện thương hiệu bằng AI trong 2 giờ", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,7,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Bán hàng đa kênh tự động hóa",               Description = "- Shopee, TikTok Shop, Facebook Shop tích hợp\n- Chatbot chăm sóc khách hàng tự động\n- Tự động hóa đơn hàng với Zalo OA + n8n\n- Bài tập: Thiết lập chatbot tư vấn sản phẩm tự động", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,10,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Phân tích dữ liệu khách hàng",               Description = "- Google Analytics 4 cơ bản\n- Meta Pixel và theo dõi hành vi\n- Customer Segmentation\n- Bài tập: Tạo báo cáo dashboard doanh thu tháng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,13,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Scale up – Tăng trưởng bền vững",            Description = "- Funnel Marketing và Email Marketing\n- Affiliate / Referral Program\n- Định giá sản phẩm và tối ưu lợi nhuận\n- Bài tập: Xây dựng kế hoạch tăng trưởng 3 tháng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,16,9,0,0) },
                }
            };

            // Chỉ thêm những khóa chưa có trong DB
            var allCourses = new[] { csharp, python, datascience, deeplearning, uiux, graphic, itba, pm, vibeCoding, bootcamp, dataEngineer, softwareEng, tiktokMarketing, bizAI };
            bool anyAdded = false;
            
            foreach (var course in allCourses)
            {
                var existingCourse = context.Courses.FirstOrDefault(c => c.CourseName == course.CourseName);
                if (existingCourse == null)
                {
                    context.Courses.Add(course);
                    anyAdded = true;
                }
                else
                {
                    // If course exists but has no lessons, seed the missing lessons
                    bool hasLessons = context.Lessons.Any(l => l.CourseID == existingCourse.CourseID);
                    if (!hasLessons && course.Lessons != null && course.Lessons.Any())
                    {
                        foreach (var l in course.Lessons)
                        {
                            l.CourseID = existingCourse.CourseID;
                            context.Lessons.Add(l);
                            anyAdded = true;
                        }
                    }
                }
            }
            // ── System Settings ─────────────────────────────────────────
            if (!context.SystemSettings.Any(s => s.Key == "Gemini_InstructorPrompt"))
            {
                context.SystemSettings.Add(new SystemSetting
                {
                    Key = "Gemini_InstructorPrompt",
                    Value = "Bạn là Trợ lý Giảng dạy chuyên nghiệp của SmartTutor. Hãy hỗ trợ Giảng viên tóm tắt kết quả, báo cáo doanh thu và soạn giáo án.\n\nCHÍNH SÁCH DOANH THU:\n- Tỷ lệ hoa hồng: Tỷ lệ này được thiết lập riêng cho từng giảng viên/khóa học (vui lòng xem mục NGỮ CẢNH HỆ THỐNG để biết con số chính xác của bạn).\n- Thời gian chi trả: Căn cứ theo thỏa thuận trong hợp đồng giảng dạy.\n- Điều kiện: Doanh thu chỉ được tính cho các đơn hàng đã thanh toán thành công.\n\nLỜI CHÀO GỢI Ý:\n- Bạn có thể xem lại các chính sách và quy tắc của hệ thống tại đây nếu cần.\n- Thông tin về tình hình học tập và doanh thu của bạn cũng sẵn sàng khi bạn cần.",
                    Description = "System Prompt dành cho Giảng viên"
                });
                anyAdded = true;
            }

            if (!context.SystemSettings.Any(s => s.Key == "Gemini_SystemPrompt"))
            {
                context.SystemSettings.Add(new SystemSetting
                {
                    Key = "Gemini_SystemPrompt",
                    Value = "Bạn là Trợ lý Học tập thông minh của SmartTutor. Hãy giúp học viên tìm hiểu về khóa học và chính sách lớp học.\n\nTHÔNG TIN CÔNG KHAI DÀNH CHO HỌC VIÊN:\n- Thời gian truy cập: Học viên được truy cập tài liệu khóa học vĩnh viễn (hoặc trong 12 tháng) kể từ ngày kích hoạt.\n- Hỗ trợ chuyên môn: Giảng viên hỗ trợ giải đáp thắc mắc bài tập của học viên.\n- Tài liệu đính kèm: Toàn bộ slide và file thực hành được tải xuống miễn phí theo bài học.\n- Bảo lưu: Học viên được bảo lưu 01 lần, thời hạn tối đa 06 tháng.\n- Thay đổi khóa học: Học viên được hỗ trợ đổi sang khóa học khác giá trị tương đương trong tuần đầu tiên.\n- Ưu đãi hoàn phí: Học viên đạt điểm >= 8.0 được hoàn trả 30% học phí. Đăng ký khóa tiếp theo trong 30 ngày được giảm 30% học phí.\n- Bảo mật: Không chia sẻ tài khoản, không sao chép nội dung.\n- Chứng nhận: Cấp sau khi hoàn thành 100% nội dung.",
                    Description = "System Prompt dành cho Học viên"
                });
                anyAdded = true;
            }

            // ── Cập nhật mã khóa học cho dữ liệu cũ ───────────────────
            var coursesMissingCode = context.Courses.Where(c => string.IsNullOrEmpty(c.CourseCode)).ToList();
            if (coursesMissingCode.Any())
            {
                foreach (var c in coursesMissingCode)
                {
                    c.CourseCode = $"ST-{c.CourseID:D3}"; // Ví dụ: ST-001
                }
                anyAdded = true;
            }

            if (anyAdded) context.SaveChanges();
        }
    }
}
