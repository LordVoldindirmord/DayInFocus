namespace DayInFocus.Domain.InternalModel.Auth
{
    /// <summary>
    /// Защищаемые данные для однократного завершения первичного выбора тем.
    /// </summary>
    public sealed record OnboardingTicket
    {
        /// <summary>
        /// Аккаунт, прошедший проверку пароля или первое подтверждение почты.
        /// </summary>
        public required Guid UserId { get; init; }

        /// <summary>
        /// Метка Identity на момент проверки, меняется при сбросе пароля.
        /// </summary>
        public required string SecurityStamp { get; init; }

        /// <summary>
        /// Признак постоянной cookie из исходного запроса входа.
        /// </summary>
        public required bool RememberMe { get; init; }

        /// <summary>
        /// Момент окончания действия в UTC, исключая указанную границу.
        /// </summary>
        public required DateTimeOffset ExpiresAt { get; init; }
    }
}