using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using SmartTutor.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly IServiceScopeFactory _scopeFactory;

        public EmailService(IConfiguration config, IServiceScopeFactory scopeFactory)
        {
            _config = config;
            _scopeFactory = scopeFactory;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            string senderEmail = "";
            string password = "";
            string smtpServer = _config["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
            int port = int.Parse(_config["EmailSettings:Port"] ?? "587");
            string senderName = _config["EmailSettings:SenderName"] ?? "SmartTutor System";

            // Tạo scope để truy cập Database
            using (var scope = _scopeFactory.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var settings = await dbContext.SystemSettings.Where(s => s.Key.StartsWith("EmailSettings:")).ToListAsync();
                
                senderEmail = settings.FirstOrDefault(s => s.Key == "EmailSettings:SenderEmail")?.Value ?? _config["EmailSettings:SenderEmail"];
                password = settings.FirstOrDefault(s => s.Key == "EmailSettings:Password")?.Value ?? _config["EmailSettings:Password"];
            }

            if (string.IsNullOrEmpty(senderEmail) || string.IsNullOrEmpty(password) || senderEmail == "SENDER_EMAIL")
            {
                // Nếu chưa cấu hình email, log ra console để debug thay vì lỗi sập app
                Console.WriteLine("Warning: EmailSettings are missing. Skipping email sending.");
                return;
            }

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(senderName, senderEmail));
            email.To.Add(MailboxAddress.Parse(to));
            email.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = body
            };
            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            try
            {
                await smtp.ConnectAsync(smtpServer, port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(senderEmail, password);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                // Log lỗi ra console nếu gửi mail thất bại
                Console.WriteLine($"Error sending email: {ex.Message}");
            }
        }
    }
}
