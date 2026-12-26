using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.ResponseModel;

namespace DayInFocus.Service.Auth.Interfaces
{
    /// <summary>
    /// <b>ВНУТРЕННИЙ</b> сервис первичной настройки интересов. Право на выбор и выдачу сессии проверяет
    /// <see cref="IAuthService"/>. Все изменения выполняются в транзакции вызывающего кода.
    /// </summary>
    public interface IOnboardingService
    {
        /// <summary>
        /// Возвращает каталог с текущим выбором пользователя.
        /// </summary>
        /// <param name="userId">Идентификатор аккаунта.</param>
        /// <returns>Темы по названию или пустой список, если каталог пуст.</returns>
        /// <exception cref="Exception">Ошибка чтения из БД.</exception>
        Task<IReadOnlyList<InterestTopicResponse>> GetTopicsAsync(Guid userId);

        /// <summary>
        /// Сохраняет полный первичный выбор без изменения весов. Установка флага завершения
        /// погашает все временные токены аккаунта, смена SecurityStamp отзывает старые cookie.
        /// </summary>
        /// <param name="user">Проверенный аккаунт, заблокированный для изменения в текущей транзакции.</param>
        /// <param name="topicIds">Выбранные темы. Повторы учитываются один раз.</param>
        /// <returns>200 при сохранении, 400 при пустом или неизвестном выборе, 409 при пустом каталоге
        /// или конфликте обновления. При ошибке вызывающий код откатывает транзакцию.</returns>
        /// <exception cref="Exception">Ошибка записи в БД или вызова Identity.</exception>
        Task<InternalResponse<bool>> CompleteAsync(
            UserEntity user,
            IReadOnlyCollection<Guid> topicIds);
    }
}