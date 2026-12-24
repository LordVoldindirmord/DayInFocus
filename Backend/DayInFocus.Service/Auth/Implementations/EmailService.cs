using DayInFocus.Domain.InternalModel.Auth;
using DayInFocus.Service.Auth.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace DayInFocus.Service.Auth.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IEmailRateLimiter _rateLimiter;
        private readonly ILogger<EmailService> _logger;
        private readonly Func<ISmtpClient> _createClient;

        public EmailService(
            IConfiguration configuration,
            IEmailRateLimiter rateLimiter,
            ILogger<EmailService> logger) : this(
                configuration,
                rateLimiter,
                logger,
                () => new SmtpClient()
            )
        {
        }

        public EmailService(
            IConfiguration configuration,
            IEmailRateLimiter rateLimiter,
            ILogger<EmailService> logger,
            Func<ISmtpClient> createClient)
        {
            _configuration = configuration;
            _rateLimiter = rateLimiter;
            _logger = logger;
            _createClient = createClient;
        }

        /// <inheritdoc/>
        public async Task<EmailSendResult> SendEmailAsync(
            string to,
            string subject,
            string body)
        {
            var recipient = new MailboxAddress(
                string.Empty,
                to.Trim()
            );
            var retryAfter = _rateLimiter.TryAcquire(recipient.Address);

            if (retryAfter > TimeSpan.Zero)
            {
                _logger.LogWarning(
                    "Отправка письма ограничена. Повтор возможен через {RetryAfterSeconds} с",
                    (int)Math.Ceiling(retryAfter.TotalSeconds)
                );

                return new EmailSendResult { RetryAfter = retryAfter };
            }

            // Первичную ошибку журналирует вызывающий сценарий либо общий HTTP-обработчик.
            await SendViaSmtpAsync(
                recipient,
                subject,
                body
            );
            _logger.LogInformation("Письмо принято SMTP-сервером");

            return new EmailSendResult { IsSent = true };
        }

        /// <summary>
        /// Выполняет физическую отправку и отдельно завершает SMTP-соединение.
        /// </summary>
        /// <param name="recipient">Разобранный адрес получателя.</param>
        /// <param name="subject">Тема письма.</param>
        /// <param name="body">HTML-содержимое письма.</param>
        /// <returns>Задача передачи письма SMTP-серверу.</returns>
        /// <exception cref="Exception">Ошибка настройки или основной операции SMTP.</exception>
        private async Task SendViaSmtpAsync(
            MailboxAddress recipient,
            string subject,
            string body)
        {
            var host = _configuration["Smtp:Host"]
                ?? throw new InvalidOperationException("SMTP Host не настроен");
            var port = int.Parse(_configuration["Smtp:Port"]
                ?? throw new InvalidOperationException("SMTP Port не настроен"));
            var username = _configuration["Smtp:Username"]
                ?? throw new InvalidOperationException("SMTP Username не настроен");
            var password = _configuration["Smtp:Password"]
                ?? throw new InvalidOperationException("SMTP Password не настроен");

            using var email = new MimeMessage();
            email.From.Add(new MailboxAddress(
                "DayInFocus",
                username
            ));
            email.To.Add(recipient);
            email.Subject = subject;
            email.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = body };

            using var client = _createClient();
            client.CheckCertificateRevocation = true;

            try
            {
                await client.ConnectAsync(
                    host,
                    port,
                    SecureSocketOptions.StartTls
                );
                await client.AuthenticateAsync(
                    username,
                    password
                );
                await client.SendAsync(email);
            }
            finally
            {
                try
                {
                    if (client.IsConnected)
                        await client.DisconnectAsync(true);
                }
                catch (Exception ex)
                {
                    // Сбой завершения не означает, что принятое SMTP-сервером письмо не отправлено.
                    _logger.LogWarning(
                        ex,
                        "Не удалось корректно завершить SMTP-соединение"
                    );
                }
            }
        }
    }
}