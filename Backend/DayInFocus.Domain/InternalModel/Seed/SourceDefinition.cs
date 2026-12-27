namespace DayInFocus.Domain.InternalModel.Seed;

/// <summary>Источник публикаций.</summary>
public sealed record SourceDefinition
{
    /// <summary>Постоянный идентификатор источника.</summary>
    public required Guid Id { get; init; }

    /// <summary>Ссылка на тему из того же файла.</summary>
    public required Guid TopicId { get; init; }

    /// <summary>Название до 200 символов.</summary>
    public required string Name { get; init; }

    /// <summary>Абсолютный адрес RSS до 2048 символов.</summary>
    public required string FeedUrl { get; init; }
}