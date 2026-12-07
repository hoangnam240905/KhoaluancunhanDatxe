using Backend.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Backend.Services;

public sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var from = string.IsNullOrWhiteSpace(settings.FromEmail) ? settings.SmtpUsername : settings.FromEmail;
        if (string.IsNullOrWhiteSpace(settings.SmtpHost) || string.IsNullOrWhiteSpace(from)
            || string.IsNullOrWhiteSpace(settings.SmtpUsername) || string.IsNullOrWhiteSpace(settings.SmtpPassword))
        {
            throw new InvalidOperationException("SMTP host, sender and credentials are required.");
        }

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(string.IsNullOrWhiteSpace(settings.FromName) ? "DriveX" : settings.FromName, from));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient { Timeout = 15000 };
        var security = settings.SmtpPort == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        var stage = "connect";
        try
        {
            await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, security, cancellationToken);
            stage = "authenticate";
            await client.AuthenticateAsync(settings.SmtpUsername, settings.SmtpPassword, cancellationToken);
            stage = "send";
            await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), cancellationToken);
            logger.LogInformation("Sent email '{Subject}'.", subject);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "SMTP send failed at {Stage} ({Host}:{Port}).", stage, settings.SmtpHost, settings.SmtpPort);
            throw;
        }
    }
}
