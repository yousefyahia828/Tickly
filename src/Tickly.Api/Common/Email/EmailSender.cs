using FluentEmail.Core;

namespace Tickly.Api.Common.Email;

internal sealed class EmailSender(
    IFluentEmail fluentEmail,
    ILogger<EmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Sending email to {Email}...", recipient);

            var response = await fluentEmail
                .To(recipient)
                .Subject(subject)
                .Body(body, isHtml: true)
                .SendAsync(cancellationToken);

            if (!response.Successful)
            {
                using (logger.BeginScope(new Dictionary<string, object> { ["Errors"] = response.ErrorMessages }))
                {
                    logger.LogError("Failed to send email to {Email}", recipient);
                }

                throw new InvalidOperationException(
                    $"Could not send email to {recipient}");
            }

            logger.LogInformation("Email sent to {Email} successfully", recipient);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {Email}", recipient);
            throw;
        }
    }
}
