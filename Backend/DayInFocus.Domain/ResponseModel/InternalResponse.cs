using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.ResponseModel
{
    /// <summary>
    /// Универсальный класс-обертка для ответов от сервисного слоя
    /// Содержит данные, статус и описание ошибки
    /// </summary>
    /// <typeparam name="T">Тип возвращаемых данных</typeparam>
    public class InternalResponse<T> : ApiResponse<T>
    {
        /// <summary>
        /// Код статуса выполнения операции
        /// </summary>
        public StatusCode StatusCode { get; set; }

        /// <summary>
        /// Ожидание до повторного HTTP-запроса при 429; не включается в публичные данные ответа.
        /// </summary>
        public int? RetryAfterSeconds { get; set; }

        /// <summary>
        /// Флаг успешного выполнения операции
        /// </summary>
        public new bool IsSuccess =>
            StatusCode == StatusCode.OK ||
            StatusCode == StatusCode.Created ||
            StatusCode == StatusCode.NoContent;

        /// <summary>
        /// Преобразовать к BaseResponse (получить именно новый объект)
        /// </summary>
        /// <returns>Объект класса BaseResponse</returns>
        public ApiResponse<T> GetApiResponse() => new ApiResponse<T>
        {
            Description = Description,
            Data = Data,
            IsSuccess = IsSuccess,
        };

        /// <summary>
        /// Переупаковать ответ с другим типом данных (Data будет null/default).
        /// Используется, когда нужно вернуть ошибку из метода, который ожидает другой тип.
        /// </summary>
        /// <typeparam name="TNew">Новый тип данных</typeparam>
        /// <returns>Новый InternalResponse с тем же статусом, описанием и временем ожидания; Data = default</returns>
        public InternalResponse<TNew> Repack<TNew>()
        {
            return new InternalResponse<TNew>
            {
                StatusCode = this.StatusCode,
                Description = this.Description,
                RetryAfterSeconds = this.RetryAfterSeconds,
                Data = default
            };
        }
    }
}