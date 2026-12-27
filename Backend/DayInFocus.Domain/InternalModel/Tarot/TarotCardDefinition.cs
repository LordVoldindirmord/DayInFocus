namespace DayInFocus.Domain.InternalModel.Tarot;

/// <summary>Строка локального каталога до проверки и импорта.</summary>
public sealed record TarotCardDefinition
{
    /// <summary>Постоянный непустой идентификатор карты.</summary>
    public Guid Id { get; init; }

    /// <summary>Название до 100 символов.</summary>
    public string Name { get; init; } = "";

    /// <summary>Развлекательное толкование до 2000 символов.</summary>
    public string Meaning { get; init; } = "";

    /// <summary>Имя файла без пути относительно wwwroot/tarot.</summary>
    public string Image { get; init; } = "";
}