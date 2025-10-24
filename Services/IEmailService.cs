namespace UniversityBookingSystem.Services
{
    public interface IEmailService
    {
        Task<bool> SendBookingConfirmationToStudents(int bookingId);
        Task<bool> SendEmail(string toEmail, string subject, string htmlBody);
        Task<bool> SendBulkEmail(List<string> toEmails, string subject, string htmlBody);
    }
}