using System.Net;
using System.Net.Mail;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;

namespace VRAcademy.Api.Services;

public sealed class SmtpEmailNotificationService : IEmailNotificationService
{
    private readonly IConfiguration _configuration;

    public SmtpEmailNotificationService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    internal static bool IsConfigured(IConfiguration configuration)
    {
        var email = configuration.GetSection("Email");
        return email.GetValue<bool>("Enabled") && !string.IsNullOrWhiteSpace(email["Host"])
            && email.GetValue("Port", 587) is >= 1 and <= 65535
            && IsSingleAddress(email["FromAddress"]);
    }

    internal static bool IsSingleAddress(string? value) =>
        !string.IsNullOrWhiteSpace(value) && MailAddress.TryCreate(value, out var address)
        && string.Equals(address.Address, value.Trim(), StringComparison.OrdinalIgnoreCase);

    public Result<ReminderResponse> SendReminder(Worker worker, string subject, string message)
    {
        if (!IsSingleAddress(worker.Email))
        {
            return Result<ReminderResponse>.Failure("Radnik nema email adresu.");
        }

        var section = _configuration.GetSection("Email");
        var host = section["Host"];
        var fromAddress = section["FromAddress"];

        if (!IsConfigured(_configuration))
        {
            return Result<ReminderResponse>.Failure("Email servis nije konfigurisan.");
        }

        using var messageToSend = new MailMessage(fromAddress!, worker.Email)
        {
            Subject = subject.Trim(),
            Body = message.Trim(),
            IsBodyHtml = false
        };

        using var smtpClient = new SmtpClient(host, section.GetValue("Port", 587))
        {
            EnableSsl = section.GetValue("EnableSsl", true),
            Timeout = 30000
        };

        var userName = section["UserName"];
        var password = section["Password"];
        if (!string.IsNullOrWhiteSpace(userName) && !string.IsNullOrWhiteSpace(password))
        {
            smtpClient.Credentials = new NetworkCredential(userName, password);
        }

        smtpClient.Send(messageToSend);

        return Result<ReminderResponse>.Success(new ReminderResponse(
            worker.Id,
            worker.Email,
            DateTimeOffset.UtcNow));
    }
}
