namespace DayInFocus.Service.Auth.Interfaces
{
    /// <summary>
    /// <b>ВНУТРЕННИЙ</b> сервис для ограничения новых попыток входа независимо от блокировки Identity и действующих сессий.
    /// Singleton с ограниченной емкостью; учет сбрасывается при перезапуске процесса.
    /// </summary>
    public interface ILoginRateLimiter
    {
        /// <summary>
        /// Атомарно резервировать попытку до проверки пароля; успех также расходует бюджет.
        /// Отказы не продлевают окно и не вытесняют действующие счетчики.
        /// </summary>
        /// <param name="identityKey">Id найденного аккаунта либо хеш нормализованного неизвестного идентификатора.</param>
        /// <returns>Ноль при разрешении или время ожидания при исчерпании бюджета либо емкости.</returns>
        /// <exception cref="ArgumentException">Ключ пустой или длиннее 256 символов.</exception>
        TimeSpan TryAcquire(string identityKey);
    }
}