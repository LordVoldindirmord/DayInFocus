namespace DayInFocus.Domain.Entity;

/// <summary>Вариант установки для новых выдач. Правки справочника не меняют историю установок.</summary>
public sealed class InstallationPhraseEntity
{
    /// <summary>Положительный стабильный ключ и порядок выбора. Задается каталогом, БД его не генерирует.</summary>
    public int Id { get; init; }

    /// <summary>Заголовок. Обязательное поле, в БД до 100 символов.</summary>
    public required string Name { get; init; }

    /// <summary>Текст установки. Обязательное поле, в БД до 2000 символов.</summary>
    public required string Description { get; init; }
}