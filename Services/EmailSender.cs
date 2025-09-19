using Microsoft.AspNetCore.Identity.UI.Services;
using System.Threading.Tasks;



namespace TourismManagementSystem.Services // Make sure namespace matches your new folder
{
    // This is a dummy email sender for development purposes.
    // It just logs that an email would have been sent, but doesn't actually send it.
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // For development, you can log the email content here
            // For example: Console.WriteLine($"To: {email}, Subject: {subject}, Body: {htmlMessage}");
            // Or use a logger: _logger.LogInformation($"Email to {email}: {subject}\n{htmlMessage}");

            // Return a completed task, indicating the "sending" operation is done.
            return Task.CompletedTask;
        }
    }
}