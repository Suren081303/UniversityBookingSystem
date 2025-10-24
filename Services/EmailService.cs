using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using UniversityBookingSystem.Data;

namespace UniversityBookingSystem.Services
{
    public class EmailService : IEmailService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly string _smtpServer;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public EmailService(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

            _smtpServer = _configuration["Email:SmtpServer"] ?? "smtp.gmail.com";
            _smtpPort = int.Parse(_configuration["Email:SmtpPort"] ?? "587");
            _smtpUsername = _configuration["Email:Username"] ?? "";
            _smtpPassword = _configuration["Email:Password"] ?? "";
            _fromEmail = _configuration["Email:FromEmail"] ?? _smtpUsername;
            _fromName = _configuration["Email:FromName"] ?? "MetaClass Booking System";
        }

        public async Task<bool> SendBookingConfirmationToStudents(int bookingId)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Course)
                        .ThenInclude(c => c!.CourseStudents)
                    .Include(b => b.Classroom)
                    .Include(b => b.User)
                    .FirstOrDefaultAsync(b => b.Id == bookingId);

                if (booking == null || booking.Course == null)
                {
                    return false;
                }

                var studentEmails = booking.Course.CourseStudents
                    .Select(cs => cs.StudentEmail)
                    .ToList();

                if (!studentEmails.Any())
                {
                    return true; // No students to notify
                }

                var subject = $"Class Confirmed: {booking.Course.CourseName} - {booking.Date:MMM dd, yyyy}";

                var htmlBody = $@"
                    <html>
                    <head>
                        <style>
                            body {{ font-family: 'Segoe UI', Arial, sans-serif; }}
                            .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                            .header {{ background: linear-gradient(135deg, #0066A1 0%, #004468 100%); color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                            .content {{ background: #f5f7fa; padding: 30px; border-radius: 0 0 8px 8px; }}
                            .info-box {{ background: white; padding: 20px; border-radius: 8px; margin: 15px 0; box-shadow: 0 2px 8px rgba(0,0,0,0.1); }}
                            .label {{ font-weight: bold; color: #0066A1; }}
                            .value {{ color: #101820; margin-bottom: 10px; }}
                            .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <div class='header'>
                                <h1>🎓 Class Confirmed</h1>
                            </div>
                            <div class='content'>
                                <p>Dear Student,</p>
                                <p>Your class has been confirmed. Please find the details below:</p>
                                
                                <div class='info-box'>
                                    <div class='label'>📚 Course:</div>
                                    <div class='value'>{booking.Course.CourseName} ({booking.Course.CourseCode})</div>
                                    
                                    <div class='label'>👨‍🏫 Instructor:</div>
                                    <div class='value'>{booking.User.FullName}</div>
                                    
                                    <div class='label'>🏫 Classroom:</div>
                                    <div class='value'>Room {booking.Classroom?.RoomNumber} - {booking.Classroom?.Building}</div>
                                    
                                    <div class='label'>📅 Date:</div>
                                    <div class='value'>{booking.Date:dddd, MMMM dd, yyyy}</div>
                                    
                                    <div class='label'>🕐 Time:</div>
                                    <div class='value'>{booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}</div>
                                </div>
                                
                                <p><strong>Please arrive on time and bring all necessary materials.</strong></p>
                                
                                <div class='footer'>
                                    <p>This is an automated message from MetaClass University Booking System</p>
                                    <p>Please do not reply to this email</p>
                                </div>
                            </div>
                        </div>
                    </body>
                    </html>";

                return await SendBulkEmail(studentEmails, subject, htmlBody);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending booking confirmation: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendEmail(string toEmail, string subject, string htmlBody)
        {
            return await SendBulkEmail(new List<string> { toEmail }, subject, htmlBody);
        }

        public async Task<bool> SendBulkEmail(List<string> toEmails, string subject, string htmlBody)
        {
            try
            {
                if (string.IsNullOrEmpty(_smtpUsername) || string.IsNullOrEmpty(_smtpPassword))
                {
                    Console.WriteLine("SMTP credentials not configured. Email not sent.");
                    return false;
                }

                using var smtpClient = new SmtpClient(_smtpServer, _smtpPort)
                {
                    Credentials = new NetworkCredential(_smtpUsername, _smtpPassword),
                    EnableSsl = true
                };

                foreach (var toEmail in toEmails)
                {
                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(_fromEmail, _fromName),
                        Subject = subject,
                        Body = htmlBody,
                        IsBodyHtml = true
                    };

                    mailMessage.To.Add(toEmail);

                    await smtpClient.SendMailAsync(mailMessage);
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending email: {ex.Message}");
                return false;
            }
        }
    }
}