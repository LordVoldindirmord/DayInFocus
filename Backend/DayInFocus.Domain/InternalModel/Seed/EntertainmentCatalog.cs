using DayInFocus.Domain.Entity;

namespace DayInFocus.Domain.InternalModel.Seed;

/// <summary>Каталог текстов для новых выдач.</summary>
public sealed record EntertainmentCatalog
{
    /// <summary>Набор установок.</summary>
    public required InstallationPhraseEntity[] Installations { get; init; }

    /// <summary>Набор гороскопов.</summary>
    public required HoroscopeEntity[] Horoscopes { get; init; }
}