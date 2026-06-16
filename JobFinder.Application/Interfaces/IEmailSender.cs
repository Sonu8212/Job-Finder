namespace JobFinder.Application.Interfaces
{
    /// <summary>
    /// Low-level "how to deliver an email" abstraction. Today this is
    /// backed directly by SMTP (see Infrastructure.Services.SmtpEmailSender).
    /// When Azure Service Bus is introduced, INotificationService will publish
    /// a message to a queue/topic instead of calling this directly, and a
    /// separate consumer (worker/function) will call this same interface to
    /// actually send the mail — so this contract doesn't need to change.
    /// </summary>
    public interface IEmailSender
    {
        Task SendEmailAsync(string toAddress, string subject, string htmlBody);
    }
}
