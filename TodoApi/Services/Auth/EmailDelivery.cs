using System.Net.Mail;
using System.Threading.Channels;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKitSmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace TodoApi.Services.Auth;

public enum SmtpTlsMode
{
    None,
    StartTls,
    ImplicitTls
}

public sealed class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? FromAddress { get; set; }
    public string FromName { get; set; } = "TodoApi";
    public string? PublicBaseUrl { get; set; }
    public SmtpTlsMode TlsMode { get; set; } = SmtpTlsMode.StartTls;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) &&
        Port is > 0 and <= 65535 &&
        MailAddress.TryCreate(FromAddress, out _) &&
        Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var publicUri) &&
        publicUri.Scheme == Uri.UriSchemeHttps &&
        publicUri.AbsolutePath == "/" &&
        string.IsNullOrEmpty(publicUri.UserInfo) &&
        string.IsNullOrEmpty(publicUri.Query) &&
        string.IsNullOrEmpty(publicUri.Fragment) &&
        Enum.IsDefined(TlsMode) &&
        (string.IsNullOrWhiteSpace(Username) == string.IsNullOrWhiteSpace(Password)) &&
        (TlsMode != SmtpTlsMode.None || string.IsNullOrWhiteSpace(Username));

    public bool IsUnconfigured =>
        string.IsNullOrWhiteSpace(Host) &&
        string.IsNullOrWhiteSpace(Username) &&
        string.IsNullOrWhiteSpace(Password) &&
        string.IsNullOrWhiteSpace(FromAddress) &&
        string.IsNullOrWhiteSpace(PublicBaseUrl) &&
        Port == 587 &&
        FromName == "TodoApi" &&
        TlsMode == SmtpTlsMode.StartTls;

    public bool IsValidConfiguration => IsUnconfigured || IsConfigured;
}

public sealed record InvitationEmail(string Email, string InvitationUrl);

public interface IInvitationEmailQueue
{
    bool TryQueue(InvitationEmail email);
    IAsyncEnumerable<InvitationEmail> ReadAllAsync(CancellationToken cancellationToken);
}

public sealed class InvitationEmailQueue : IInvitationEmailQueue
{
    private readonly Channel<InvitationEmail> _channel = Channel.CreateBounded<InvitationEmail>(
        new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public bool TryQueue(InvitationEmail email) => _channel.Writer.TryWrite(email);

    public IAsyncEnumerable<InvitationEmail> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendInvitationAsync(InvitationEmail email, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    private readonly SmtpOptions _options = options.Value;

    public bool IsConfigured => _options.IsConfigured;

    public async Task SendInvitationAsync(InvitationEmail email, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("SMTP email delivery is not configured.");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress!));
        message.To.Add(MailboxAddress.Parse(email.Email));
        message.Subject = "You are invited to TodoApi";
        message.Body = new TextPart("plain")
        {
            Text = "You have been invited to create a TodoApi account.\n\n" +
                   $"Accept the invitation using this link:\n{email.InvitationUrl}\n\n" +
                   "If you were not expecting this invitation, you can ignore this message."
        };

        using var client = new MailKitSmtpClient { Timeout = 10_000 };
        var security = _options.TlsMode switch
        {
            SmtpTlsMode.StartTls => SecureSocketOptions.StartTls,
            SmtpTlsMode.ImplicitTls => SecureSocketOptions.SslOnConnect,
            SmtpTlsMode.None => SecureSocketOptions.None,
            _ => throw new InvalidOperationException("Invalid SMTP TLS mode.")
        };

        await client.ConnectAsync(_options.Host!, _options.Port, security, cancellationToken);
        if (!string.IsNullOrWhiteSpace(_options.Username))
            await client.AuthenticateAsync(_options.Username, _options.Password!, cancellationToken);
        await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}

public sealed class InvitationEmailWorker(
    IInvitationEmailQueue queue,
    IEmailSender emailSender,
    ILogger<InvitationEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await emailSender.SendInvitationAsync(email, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to send an invitation email.");
            }
        }
    }
}
