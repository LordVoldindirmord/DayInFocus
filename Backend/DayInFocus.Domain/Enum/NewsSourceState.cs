namespace DayInFocus.Domain.Enum
{
    /// <summary>
    /// Состояние новостного источника по результатам попыток обновления.
    /// </summary>
    public enum NewsSourceState
    {
        /// <summary>
        /// Последнее обновление источника завершилось успешно, в том числе с пустой лентой.
        /// </summary>
        Available,

        /// <summary>
        /// Последняя попытка обновления источника завершилась ошибкой.
        /// </summary>
        Unavailable,

        /// <summary>
        /// Первая попытка обновления источника еще не завершена.
        /// </summary>
        NotFetched,
    }
}