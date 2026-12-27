namespace DayInFocus.Domain.InternalModel.Seed;

/// <summary>Каталог тем и лент из одного файла.</summary>
public sealed record NewsCatalog
{
    /// <summary>Непустой список тем.</summary>
    public required TopicDefinition[] Topics { get; init; }

    /// <summary>Непустой список лент.</summary>
    public required SourceDefinition[] Sources { get; init; }
}