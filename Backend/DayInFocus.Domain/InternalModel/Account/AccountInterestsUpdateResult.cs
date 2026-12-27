namespace DayInFocus.Domain.InternalModel.Account
{
    /// <summary>
    /// Результат атомарного изменения интересов пользователя для обработки сервисом.
    /// </summary>
    public sealed record AccountInterestsUpdateResult
    {
        /// <summary>
        /// Значение <c>true</c> означает, что учетная запись существует и была заблокирована в транзакции.
        /// </summary>
        public required bool AccountExists { get; init; }

        /// <summary>
        /// Значение <c>true</c> означает, что все переданные темы существуют в каталоге.
        /// Для отсутствующей учетной записи равно <c>false</c>.
        /// </summary>
        public required bool AllTopicsExist { get; init; }

        /// <summary>
        /// Обновленные данные профиля при успешном изменении либо <c>null</c>,
        /// если учетная запись отсутствует или набор тем содержит неизвестные идентификаторы.
        /// </summary>
        public required AccountProfileData? UpdatedProfile { get; init; }
    }
}