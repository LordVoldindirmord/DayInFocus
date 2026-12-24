namespace DayInFocus.Domain.DTO.Response.Auth
{
    /// <summary>
    /// Результат создания аккаунта и отдельное состояние отправки подтверждения.
    /// </summary>
    public record RegisterResponse
    {
        /// <summary>
        /// Аккаунт создан и сохранен, в том числе при ошибке отправки письма.
        /// </summary>
        public bool AccountCreated { get; init; }

        /// <summary>
        /// SMTP-сервер принял письмо. Не гарантирует доставку в почтовый ящик.
        /// </summary>
        public bool ConfirmationEmailSent { get; init; }

        /// <summary>
        /// Ожидание в секундах при ограничении частоты. Null при отсутствии ограничения.
        /// </summary>
        public int? RetryAfterSeconds { get; init; }
    }
}