namespace DayInFocus.Domain.InternalModel.Auth
{
    /// <summary>
    /// Результат отправки письма или отказа из-за интервала получателя, общего бюджета или заполнения счетчиков.
    /// </summary>
    public record EmailSendResult
    {
        /// <summary>
        /// SMTP-сервер принял письмо; доставка адресату не гарантируется.
        /// </summary>
        public bool IsSent { get; init; }

        /// <summary>
        /// Ожидание при ограничении получателя, общего бюджета или емкости. Ноль при успешной отправке.
        /// </summary>
        public TimeSpan RetryAfter { get; init; }
    }
}