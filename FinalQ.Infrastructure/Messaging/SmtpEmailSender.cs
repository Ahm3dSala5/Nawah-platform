using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using FinalQ.Application.Abstractions;

namespace FinalQ.Infrastructure.Messaging;

// Without Smtp:Host, messages are written to the log in Development only.
public class SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger, IHostEnvironment env)
    : IEmailSender
{
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var host = config["Smtp:Host"];
        if (string.IsNullOrEmpty(host))
        {
            if (env.IsDevelopment()) logger.LogInformation("Email to {To}: {Subject}: {Body}", to, subject, body);
            else logger.LogWarning("No email provider configured; '{Subject}' was not sent.", subject);
            return;
        }
        try
        {
            using var client = new SmtpClient(host, config.GetValue("Smtp:Port", 587))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(config["Smtp:User"], config["Smtp:Password"])
            };
            using var message = new MailMessage(config["Smtp:From"] ?? config["Smtp:User"]!, to, subject, body);
            await client.SendMailAsync(message, ct);
        }
        catch (SmtpException e)
        {
            // The user can ask for the message again; the request itself must not fail.
            logger.LogError(e, "Could not send '{Subject}'.", subject);
        }
    }
}
