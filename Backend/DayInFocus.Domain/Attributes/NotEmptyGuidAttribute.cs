using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.Attributes
{
    /// <summary>
    /// Проверяет, что идентификатор отличается от <see cref="Guid.Empty"/>.
    /// <para>Значение <c>null</c> допустимо; обязательность задается отдельно через <see cref="RequiredAttribute"/>.</para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class NotEmptyGuidAttribute : ValidationAttribute
    {
        public NotEmptyGuidAttribute() : base("{0} должен содержать непустой Guid") { }

        /// <inheritdoc/>
        public override bool IsValid(object? value) => value is null || value is Guid id && id != Guid.Empty;
    }
}