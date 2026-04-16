using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AuthService.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendVerificationEmailAsync(string toEmail, string fullName, string token)
        {
            var senderEmail = _config["EmailSettings:SenderEmail"]!;
            var senderName = _config["EmailSettings:SenderName"]!;
            var smtpHost = _config["EmailSettings:SmtpHost"]!;
            var smtpPort = int.Parse(_config["EmailSettings:SmtpPort"]!);
            var appPassword = _config["EmailSettings:AppPassword"]!;

            // Verification link
            var verificationLink = $"http://localhost:5001/api/auth/verify?token={token}";

            // Build email
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(senderName, senderEmail));
            message.To.Add(new MailboxAddress(fullName, toEmail));
            message.Subject = "Confirm Your Email - Doc Appointment System";

            message.Body = new TextPart("html")
            {
                Text = $@"
                    <h2>Welcome, {fullName}!</h2>
                    <p>Thank you for registering with Doc Appointment System.</p>
                    <p>Please confirm your email by clicking the link below:</p>
                    <a href='{verificationLink}' 
                       style='background-color:#4CAF50; color:white; padding:10px 20px; 
                              text-decoration:none; border-radius:5px;'>
                        Verify Email
                    </a>
                    <p>This link will expire in 24 hours.</p>
                    <p>If you did not register, please ignore this email.</p>
                "
            };

            // Send email
            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(senderEmail, appPassword);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }
    }
}