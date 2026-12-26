using DayInFocus.Domain.InternalModel.Auth;

namespace DayInFocus.Service.Auth.Interfaces
{
    /// <summary>
    /// <b>ВНУТРЕННИЙ</b> сервис отправки HTML-писем с общим минутным интервалом на получателя.
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Резервирует попытку и отправляет письмо через SMTP с STARTTLS и проверкой отзыва сертификата.
        /// При ограничении не подключается к SMTP. Ошибка отключения логируется отдельно и не меняет
        /// результат отправки. Ошибка основной операции выходит к вызывающему коду.
        /// </summary>
        /// <param name="to">Адрес единственного получателя без отображаемого имени.</param>
        /// <param name="subject">Тема письма.</param>
        /// <param name="body">HTML-содержимое письма.</param>
        /// <returns>Принятие письма SMTP-сервером либо оставшийся интервал при ограничении.
        /// Успех не гарантирует доставку адресату.</returns>
        /// <exception cref="InvalidOperationException">Не задана обязательная настройка SMTP.</exception>
        /// <exception cref="FormatException">Некорректный адрес или порт SMTP.</exception>
        /// <exception cref="Exception">Ошибка подключения, аутентификации или передачи письма.</exception>
        Task<EmailSendResult> SendEmailAsync(
            string to,
            string subject,
            string body);
    }
}