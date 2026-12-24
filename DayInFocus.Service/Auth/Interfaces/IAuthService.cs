using DayInFocus.Domain.DTO.Request.Auth;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.ResponseModel;

namespace DayInFocus.Service.Auth.Interfaces
{
    /// <summary>
    /// Сервис регистрации и авторизации пользователей
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Зарегистрировать нового пользователя
        /// </summary>
        /// <param name="request">Данные для регистрации пользователя</param>
        /// <returns>При успехе аккаунт создан; DTO отдельно сообщает о принятии письма SMTP-сервером
        /// и ожидании при ограничении. При ошибке подготовки или отправки письма аккаунт сохраняется, отправка отмечается неуспешной.
        /// SMTP-отправка не гарантирует доставку адресату.</returns>
        Task<InternalResponse<RegisterResponse>> RegisterAsync(RegisterRequest request);

        /// <summary>
        /// Авторизовать пользователя по логину или email и паролю.
        /// <para>После проверки пароля отклоняет действующую блокировку Identity и неподтвержденный email.
        /// При отказе новая cookie и серверная сессия не создаются. Все попытки ограничиваются до проверки пароля отдельно от блокировки Identity;
        /// ограничитель не отзывает существующие сессии и не меняет AccessFailedCount.</para>
        /// </summary>
        /// <param name="request">Проверенные данные для входа и признак сохранения cookie.</param>
        /// <returns>Аккаунт и успешный ответ при входе; 401 при неверных учетных данных;
        /// 403 при действующей блокировке или неподтвержденном email после правильного пароля;
        /// 429 при исчерпании бюджета попыток либо емкости счетчиков.</returns>
        /// <exception cref="Exception">Ошибка хранилища Identity или выдачи сессии.</exception>
        Task<InternalResponse<LoginResponse>> LoginAsync(LoginRequest request);

        /// <summary>
        /// Подтвердить email пользователя по токену из письма
        /// </summary>
        /// <param name="request">Токен подтверждения из ссылки</param>
        /// <returns>True после подтверждения; 404 при отсутствии пользователя, 409 при повторном подтверждении, 400 при неверном токене. Вход не выполняется.</returns>
        Task<InternalResponse<bool>> ConfirmEmailAsync(ConfirmEmailRequest request);

        /// <summary>
        /// Обработать запрос письма для сброса пароля без раскрытия наличия и состояния аккаунта.
        /// Письмо отправляется только существующему аккаунту с подтвержденной почтой.
        /// Ошибки и ограничение частоты фиксируются в служебных журналах.
        /// </summary>
        /// <param name="request">Данные пользователя, забывшего пароль</param>
        /// <returns>Нейтральный ответ 200 с true для любого корректного запроса, включая отсутствие
        /// аккаунта, неподходящее состояние, ограничение отправки и ошибки обработки.
        /// True не подтверждает отправку или доставку письма.</returns>
        Task<InternalResponse<bool>> ForgotPasswordAsync(ForgotPasswordRequest request);

        /// <summary>
        /// Сбросить пароль по токену из письма
        /// </summary>
        /// <param name="request">Токен сброса, новый пароль и подтверждение</param>
        /// <returns>Флаг успешности операции (true - операция успешна, false - что-то пошло не так)</returns>
        Task<InternalResponse<bool>> ResetPasswordAsync(ResetPasswordRequest request);

        /// <summary>
        /// Обработать запрос повторного подтверждения без раскрытия наличия и состояния аккаунта.
        /// Письмо отправляется только существующему аккаунту с неподтвержденной почтой.
        /// Ошибки и ограничение частоты фиксируются в служебных журналах.
        /// </summary>
        /// <param name="request">Email пользователя</param>
        /// <returns>Нейтральный ответ 200 с true для любого корректного запроса, включая отсутствие
        /// аккаунта, неподходящее состояние, ограничение отправки и ошибки обработки.
        /// True не подтверждает отправку или доставку письма.</returns>
        Task<InternalResponse<bool>> ResendConfirmationAsync(ResendConfirmationRequest request);

        /// <summary>
        /// Выход из системы (удаление cookie)
        /// </summary>
        /// <returns>Флаг успешности операции</returns>
        Task<InternalResponse<bool>> LogoutAsync();
    }
}