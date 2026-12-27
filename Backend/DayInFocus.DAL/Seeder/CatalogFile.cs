using System.Text.Json;

namespace DayInFocus.DAL.Seeder;

internal static class CatalogFile
{
    internal static async Task<T> ReadAsync<T>(
        string directory,
        string file,
        CancellationToken cancellationToken) where T : class
    {
        var path = Path.Combine(
            directory,
            file
        );

        try
        {
            await using var stream = File.OpenRead(path);

            return await JsonSerializer.DeserializeAsync<T>(
                stream,
                JsonSerializerOptions.Web,
                cancellationToken
            ) ?? throw new InvalidDataException($"Пустой каталог {file}");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Ошибка {file} в {exception.Path}, строка {exception.LineNumber}",
                exception
            );
        }
    }

    internal static void Validate<T>(
        T[]? items,
        string section,
        Func<T, bool> isValid) where T : class
    {
        if (items is not { Length: > 0 })
            throw new InvalidDataException($"Пустой каталог {section}");

        for (var index = 0; index < items.Length; index++)
        {
            if (items[index] == null || !isValid(items[index]))
                throw new InvalidDataException($"Некорректная запись или дубликат {section}[{index}]");
        }
    }

    internal static bool IsText(
        string? value,
        int limit) =>
            !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Contains('\0');
}