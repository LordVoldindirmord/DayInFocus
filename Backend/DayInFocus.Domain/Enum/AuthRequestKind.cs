namespace DayInFocus.Domain.Enum
{
    /// <summary>
    /// Группа HTTP-маршрутов с общим счетчиком запросов одного IP.
    /// </summary>
    public enum AuthRequestKind
    {
        /// <summary>
        /// Вход по паролю.
        /// </summary>
        Login,

        /// <summary>
        /// Создание аккаунта.
        /// </summary>
        Registration,

        /// <summary>
        /// Запросы писем подтверждения и восстановления.
        /// </summary>
        Email,

        /// <summary>
        /// Подтверждение почты, первичный выбор тем и установка пароля по токену.
        /// </summary>
        Token,
    }
}