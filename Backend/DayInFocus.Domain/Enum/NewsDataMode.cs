namespace DayInFocus.Domain.Enum
{
    /// <summary>
    /// Режим происхождения новостной публикации в подборке.
    /// </summary>
    public enum NewsDataMode
    {
        /// <summary>
        /// Публикация сохранена из успешно обновленного источника.
        /// </summary>
        Live,

        /// <summary>
        /// Публикация сохранена ранее и показывается при известном сбое обновления источника.
        /// </summary>
        Cached,

        /// <summary>
        /// Публикация взята из явно помеченного офлайн-снимка.
        /// </summary>
        Sample,
    }
}