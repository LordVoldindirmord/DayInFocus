namespace DayInFocus.Domain.InternalModel.Seed;

/// <summary>Начальная роль Identity.</summary>
public sealed record RoleDefinition
{
    /// <summary>Постоянный идентификатор для создания.</summary>
    public required Guid Id { get; init; }

    /// <summary>Служебное имя роли.</summary>
    public required string Name { get; init; }

    /// <summary>Описание до 256 символов.</summary>
    public required string Description { get; init; }
}