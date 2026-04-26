using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

namespace SmartTutor.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly ApplicationDbContext _context;
        private const string GroqApiUrl = "https://api.groq.com/openai/v1/chat/completions";
        private const string GroqModel = "llama-3.3-70b-versatile";

        public GeminiService(HttpClient httpClient, ApplicationDbContext context)
        {
            _httpClient = httpClient;
            _context = context;
        }

        public async Task<string> GenerateResponseAsync(string prompt, string context = "", List<ChatHistory>? history = null, UserRole role = UserRole.Student)
        {
            // 1. Lấy API Key và System Prompt từ Database dựa trên vai trò
            var settings = await _context.SystemSettings.ToListAsync();
            var apiKey = settings.FirstOrDefault(s => s.Key == "Gemini_ApiKey")?.Value;
            
            string settingKey = role == UserRole.Instructor ? "Gemini_InstructorPrompt" : "Gemini_SystemPrompt";
            var systemInstructions = settings.FirstOrDefault(s => s.Key == settingKey)?.Value;

            // Fallback nếu chưa cấu hình trong Admin
            if (string.IsNullOrEmpty(systemInstructions))
            {
                systemInstructions = role == UserRole.Instructor 
                    ? "Bạn là Trợ lý Giảng dạy của SmartTutor. Hãy hỗ trợ giảng viên nhiệt tình trong việc soạn bài và quản lý lớp học."
                    : "Bạn là trợ lý học tập thông minh của SmartTutor. Hãy trả lời chuyên nghiệp, thân thiện bằng tiếng Việt.";
            }

            if (string.IsNullOrEmpty(apiKey))
            {
                return "[Hệ thống] Chưa cấu hình API Key trong phần Cấu hình hệ thống.";
            }

            // 2. Xây dựng system message (RAG & System Instructions)
            var systemMessage = systemInstructions;
            
            // QUY TẮC NGHIÊM NGẶT
            systemMessage += "\n\nQUY TẮC QUAN TRỌNG (BẮT BUỘC TUÂN THỦ):" +
                             "\n- TUYỆT ĐỐI KHÔNG sử dụng dấu sao (**) để bôi đậm. Tuyệt đối không!" +
                             "\n- Định dạng danh sách: Luôn sử dụng dấu gạch ngang (-) ở đầu dòng cho mỗi mục." +
                             "\n- Tiêu đề mục: Viết hoa toàn bộ tiêu đề (Ví dụ: 1. GIỚI THIỆU KHÓA HỌC:)." +
                             "\n- GỢI Ý KHÓA HỌC: Bất cứ khi nào bạn kể tên hoặc gợi ý các khóa học cụ thể, bạn BẮT BUỘC phải thêm tag [RECOMMEND: chủ đề hoặc tên khóa học] ở cuối câu trả lời của mình." +
                             "\n- Các chính sách: Chỉ tóm tắt các chính sách khi người dùng thực hiện các thao tác hỏi thẳng về quyền lợi bài học hoặc quy định chung của SmartTutor." +
                             "\n- Tuyệt đối không bịa đặt số liệu tài chính hoặc chính sách bảo mật của giảng viên cho học viên.";

            if (role == UserRole.Instructor)
            {
                systemMessage += "\n- Trợ lý Giảng dạy: Dùng đúng số liệu 'NGỮ CẢNH HỆ THỐNG', KHÔNG tự chế hoa hồng/doanh thu. Công thức: [Doanh thu]*[% Hoa hồng].";
            }
            else
            {
                systemMessage += "\n- Bảo mật: KHÔNG trả lời về lương/hoa hồng/chính sách giảng viên cho học viên.";
            }

            if (!string.IsNullOrEmpty(context))
            {
                systemMessage += $"\n\nNGỮ CẢNH DỮ LIỆU CÁ NHÂN:\n{context}";
            }

            // 3. Xây dựng danh sách tin nhắn bao gồm lịch sử
            var messages = new List<object>
            {
                new { role = "system", content = systemMessage }
            };

            if (history != null && history.Any())
            {
                foreach (var chat in history.OrderBy(h => h.CreatedAt).TakeLast(10))
                {
                    messages.Add(new { role = "user", content = chat.Question });
                    messages.Add(new { role = "assistant", content = chat.Answer });
                }
            }

            messages.Add(new { role = "user", content = prompt });

            // 4. Groq API — format tương thích OpenAI
            var requestBody = new
            {
                model = GroqModel,
                messages = messages.ToArray(),
                max_tokens = 2048,
                temperature = 0.7
            };

            var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            // Auth bằng Bearer token
            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var response = await _httpClient.PostAsync(GroqApiUrl, jsonContent);

            if (response.IsSuccessStatusCode)
            {
                var responseString = await response.Content.ReadAsStringAsync();

                using var jsonDoc = JsonDocument.Parse(responseString);
                var root = jsonDoc.RootElement;

                if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var firstChoice = choices[0];
                    if (firstChoice.TryGetProperty("message", out var message) &&
                        message.TryGetProperty("content", out var content))
                    {
                        return content.GetString() ?? "AI không có câu trả lời.";
                    }
                }
                return "Lỗi phân tích dữ liệu AI.";
            }

            var errorBody = await response.Content.ReadAsStringAsync();
            return $"[Lỗi AI]: {response.StatusCode} - {errorBody}";
        }

        // Giữ lại để tương thích với nút chẩn đoán trong Admin
        public async Task<string> ListModelsAsync()
        {
            var settings = await _context.SystemSettings.ToListAsync();
            var apiKey = settings.FirstOrDefault(s => s.Key == "Gemini_ApiKey")?.Value;
            if (string.IsNullOrEmpty(apiKey)) return "Chưa có API Key.";

            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var url = "https://api.groq.com/openai/v1/models";
            var response = await _httpClient.GetAsync(url);
            return await response.Content.ReadAsStringAsync();
        }
    }
}
