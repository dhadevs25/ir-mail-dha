using IrMailSystem.Shared.Models;
using Microsoft.Extensions.Logging;
using System.Net.Mail;
using System.Net;
using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;

namespace IrMailSystem.Shared.Services.EmailSender;

public class EmailAttachment
{
    public string FileName { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
    public string ContentType { get; set; } = "application/octet-stream";
}

public interface IEmailSenderService
{
    Task<BaseResponse<bool>> SendEmailAsync(
        SmtpConfig smtp,
        string to,
        string subject,
        string body,
        List<EmailAttachment>? attachments = null,
        List<string>? cc = null,
        List<string>? bcc = null
    );

    // OLD: tạm giữ để tương thích, sẽ gọi sang overload mới
    [Obsolete("Use the overload with SmtpConfig to bind the exact SMTP account.")]
    Task<BaseResponse<bool>> SendEmailAsync(
        string to,
        string subject,
        string body,
        List<EmailAttachment>? attachments = null,
        List<string>? cc = null,
        List<string>? bcc = null
    );
}


public class EmailSenderService : IEmailSenderService
{
    private readonly IrMailSystemDbContext _db;

    public EmailSenderService(IrMailSystemDbContext db)
    {
        _db = db;
    }

    // NEW: gửi qua SMTP chỉ định
    public async Task<BaseResponse<bool>> SendEmailAsync(
        SmtpConfig smtp,
        string to,
        string subject,
        string body,
        List<EmailAttachment>? attachments = null,
        List<string>? cc = null,
        List<string>? bcc = null)
    {
        var resp = new BaseResponse<bool> { Data = false };

        using var client = new SmtpClient(smtp.SmtpHost, smtp.SmtpPort);
        client.UseDefaultCredentials = false;
        client.EnableSsl = (smtp.SecurityProtocol ?? "").ToLowerInvariant().Contains("ssl")
                        || (smtp.SecurityProtocol ?? "").ToLowerInvariant().Contains("tls");
        client.Credentials = new NetworkCredential(smtp.SenderEmail, smtp.Password);
        client.DeliveryMethod = SmtpDeliveryMethod.Network;
        client.Timeout = 30000;

        using var msg = new MailMessage
        {
            From = new MailAddress(smtp.SenderEmail),
            Subject = subject ?? string.Empty,
            Body = body ?? string.Empty,
            IsBodyHtml = true
        };
        msg.To.Add(new MailAddress(to));

        if (cc != null)
            foreach (var c in cc.Where(x => !string.IsNullOrWhiteSpace(x)))
                try { msg.CC.Add(new MailAddress(c)); } catch { /* ignore */ }

        if (bcc != null)
            foreach (var b in bcc.Where(x => !string.IsNullOrWhiteSpace(x)))
                try { msg.Bcc.Add(new MailAddress(b)); } catch { /* ignore */ }

        if (attachments != null)
        {
            foreach (var a in attachments)
            {
                try
                {
                    var ms = new System.IO.MemoryStream(a.Content);
                    var attach = new Attachment(ms, a.FileName ?? "attachment", a.ContentType ?? "application/octet-stream");
                    msg.Attachments.Add(attach);
                }
                catch (Exception ex)
                {
                    SharedSerilog.Warning(ex, "Failed to add attachment {FileName}", a.FileName ?? "");
                }
            }
        }

        try
        {
            SharedSerilog.Debug("Sending email to {To} via SMTP[{Id}] {Host}:{Port} (Sender={Sender})",
                to, smtp.Id, smtp.SmtpHost, smtp.SmtpPort, smtp.SenderEmail);

            await client.SendMailAsync(msg);
            resp.Data = true;
            resp.Message = "Sent";
            return resp;
        }
        catch (SmtpException sex)
        {
            SharedSerilog.Warning(sex, "SMTP[{Id}] send failed to {To} via {Host}:{Port}: {Error}",
                smtp.Id, to, smtp.SmtpHost, smtp.SmtpPort, sex.Message);
            resp.Message = sex.ToString();
            return resp;
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Unexpected error while sending via SMTP[{Id}] {Host}:{Port} to {To}: {Error}",
                smtp.Id, smtp.SmtpHost, smtp.SmtpPort, to, ex.Message);
            resp.Message = ex.ToString();
            return resp;
        }
    }

    // OLD: tạm giữ — chọn SMTP đầu theo order rồi gọi sang overload mới
    [Obsolete("Use the overload with SmtpConfig to bind the exact SMTP account.")]
    public async Task<BaseResponse<bool>> SendEmailAsync(
        string to, string subject, string body,
        List<EmailAttachment>? attachments = null, List<string>? cc = null, List<string>? bcc = null)
    {
        var smtp = await _db.SmtpConfigs
            .Where(s => s.IsActive && !s.IsDeleted)
            .OrderBy(s => s.Order).ThenBy(s => s.CreatedAt)
            .FirstOrDefaultAsync();

        if (smtp == null)
            throw new NotFoundException("No active SMTP configuration found");

        return await SendEmailAsync(smtp, to, subject, body, attachments, cc, bcc);
    }
}
