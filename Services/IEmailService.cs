using System.Threading.Tasks;

namespace SmartTutor.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// Gửi email bất đồng bộ.
        /// </summary>
        /// <param name="to">Email người nhận</param>
        /// <param name="subject">Tiêu đề email</param>
        /// <param name="body">Nội dung email (hỗ trợ HTML)</param>
        Task SendEmailAsync(string to, string subject, string body);
    }
}
