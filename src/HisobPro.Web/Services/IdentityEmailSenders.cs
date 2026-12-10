using System.Net;
using System.Net.Mail;
using System.Text;
using HisobPro.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace HisobPro.Web.Services;

public sealed class DevelopmentIdentityEmailSender(IWebHostEnvironment environment, ILogger<DevelopmentIdentityEmailSender> logger)
    : IEmailSender<ApplicationUser>
{
    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        WriteAsync("Confirm HisobPro email", email, confirmationLink);

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        WriteAsync("Reset HisobPro password", email, resetLink);

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        WriteAsync("Reset HisobPro password", email, resetCode);

    private async Task WriteAsync(string subject, string email, string content)
    {
        var directory = Path.Combine(environment.ContentRootPath, "App_Data", "dev-email-outbox");
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, $"{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(file,
            $"To: {email}{Environment.NewLine}Subject: {subject}{Environment.NewLine}{Environment.NewLine}{content}",
            Encoding.UTF8);
        logger.LogInformation("Development email saved to local outbox file {OutboxFile}.", file);
    }
}

public sealed class SmtpIdentityEmailSender(IConfiguration configuration) : IEmailSender<ApplicationUser>
{
    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        SendAsync(email, "Confirm your HisobPro email", $"<p>Confirm your account by following this link:</p><p><a href=\"{WebUtility.HtmlEncode(confirmationLink)}\">Confirm email</a></p>");

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        SendAsync(email, "Reset your HisobPro password", $"<p>Reset your password by following this link:</p><p><a href=\"{WebUtility.HtmlEncode(resetLink)}\">Reset password</a></p>");

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        SendAsync(email, "Reset your HisobPro password", $"<p>Your password reset code:</p><p><strong>{WebUtility.HtmlEncode(resetCode)}</strong></p>");

    private async Task SendAsync(string recipient, string subject, string htmlBody)
    {
        var section = configuration.GetSection("Email");
        var host = section["SmtpHost"]!;
        var port = section.GetValue<int>("SmtpPort");
        var username = section["Username"]!;
        var password = section["Password"]!;
        var fromAddress = section["FromAddress"]!;
        var fromName = section["FromName"] ?? "HisobPro";
        var enableSsl = section.GetValue("EnableSsl", true);

        using var message = new MailMessage
        {
            From = new MailAddress(fromAddress, fromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(recipient));

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password)
        };
        await client.SendMailAsync(message);
    }
}
