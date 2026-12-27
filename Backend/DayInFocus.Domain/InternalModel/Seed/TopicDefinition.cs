namespace DayInFocus.Domain.InternalModel.Seed;

/// <summary>Тема новостей.</summary>
public sealed record TopicDefinition
{
    /// <summary>Постоянный идентификатор темы.</summary>
    public required Guid Id { get; init; }

    /// <summary>Название до 100 символов.</summary>
    public required string Name { get; init; }
}