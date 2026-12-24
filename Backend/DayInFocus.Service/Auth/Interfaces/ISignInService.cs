using DayInFocus.Domain.Entity;

namespace DayInFocus.Service.Auth.Interfaces
{
    /// <summary>
    /// <b>ВНУТРЕННИЙ</b> сервис для работы с cookie-аутентификацией и серверными сессиями
    /// </summary>
    public interface ISignInService
    {
        /// <summary>
        /// Установить cookie для пользователя (вход)
        /// </summary>
        Task SignInAsync(UserEntity user, bool isPersistent);

        /// <summary>
        /// Удалить cookie (выход)
        /// </summary>
        Task SignOutAsync();
    }
}