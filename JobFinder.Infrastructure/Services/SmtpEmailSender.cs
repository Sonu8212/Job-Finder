using System.Net;
using System.Net.Mail;
using JobFinder.Application.Interfaces;
using JobFinder.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobFinder.Infrastructure.Services
{
    /// <summary>
    /// Sends email via SMTP. Swap this out (e.g. for SendGrid's API, or a
    /// Service Bus consumer that eventually calls something like this) by
    /// implementing IEmailSender and registering it instead — no other
    /// code depends on this class directly.
    /// </summary>
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<EmailSettings> settings, ILogger<SmtpEmailSender> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toAddress, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(_settings.SmtpHost))
            {
                // Don't block registration/etc. on email infra being unconfigured
                // in a fresh dev environment — log instead of throwing.
                _logger.LogWarning(
                    "EmailSettings:SmtpHost is not configured — skipping email to {ToAddress} with subject '{Subject}'. Body:\n{Body}",
                    toAddress, subject, htmlBody);
                return;
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.FromAddress, _settings.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toAddress);

            using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
            {
                EnableSsl = _settings.EnableSsl,
                Credentials = new NetworkCredential(_settings.SmtpUsername, _settings.SmtpPassword)
            };

            await client.SendMailAsync(message);
        }
    }
}
