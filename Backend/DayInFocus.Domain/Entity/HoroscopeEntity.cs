namespace DayInFocus.Domain.Entity;

/// <summary>Вариант развлекательного гороскопа. Правки справочника не меняют историю установок.</summary>
public sealed class HoroscopeEntity
{
    /// <summary>Положительный стабильный ключ и порядок выбора. Задается каталогом, БД его не генерирует.</summary>
    public int Id { get; init; }

    /// <summary>Текст гороскопа. Обязательное поле, в БД до 2000 символов.</summary>
    public required string Text { get; init; }
}