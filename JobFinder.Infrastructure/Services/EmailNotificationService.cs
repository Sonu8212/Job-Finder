using JobFinder.Application.Interfaces;

namespace JobFinder.Infrastructure.Services
{
    public class EmailNotificationService : INotificationService
    {
        private readonly IEmailSender _emailSender;

        public EmailNotificationService(IEmailSender emailSender)
        {
            _emailSender = emailSender;
        }

        public Task SendEmailConfirmationAsync(string toAddress, string userFullName, string confirmationLink)
        {
            var subject = "Confirm your JobFinder account";
            var body = $"""
                <p>Hi {System.Net.WebUtility.HtmlEncode(userFullName)},</p>
                <p>Thanks for registering with JobFinder. Please confirm your email address by clicking the link below:</p>
                <p><a href="{confirmationLink}">Confirm my email</a></p>
                <p>If you didn't create this account, you can safely ignore this email.</p>
                """;

            return _emailSender.SendEmailAsync(toAddress, subject, body);
        }
    }
}
