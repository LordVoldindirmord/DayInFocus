using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class TopicIdsAttribute : ValidationAttribute
{
    private static readonly NotEmptyGuidAttribute NotEmpty = new();

    /// <inheritdoc/>
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is null)
            return ValidationResult.Success;

        if (value is not Guid[] ids || ids.Length is < 1 or > 100)
            return new ValidationResult("Выберите от 1 до 100 тем");

        var seen = new HashSet<Guid>();

        foreach (var id in ids)
        {
            if (!NotEmpty.IsValid(id))
                return new ValidationResult("Идентификатор темы не может быть пустым");

            if (!seen.Add(id))
                return new ValidationResult("Темы не должны повторяться");
        }

        return ValidationResult.Success;
    }
}