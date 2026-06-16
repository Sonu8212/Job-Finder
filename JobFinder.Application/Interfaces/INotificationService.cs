namespace JobFinder.Application.Interfaces
{
    /// <summary>
    /// High-level "what to notify the user about" abstraction — callers
    /// (AuthService, etc.) depend on this, not on email/SMTP/Service Bus
    /// directly. The current implementation sends email synchronously via
    /// IEmailSender. A future implementation can instead publish to Azure
    /// Service Bus and let a background consumer call IEmailSender, without
    /// any change required at the call sites.
    /// </summary>
    public interface INotificationService
    {
        Task SendEmailConfirmationAsync(string toAddress, string userFullName, string confirmationLink);
    }
}
