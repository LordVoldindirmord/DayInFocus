using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.InternalModel.Tarot;
using Microsoft.AspNetCore.Hosting;

namespace DayInFocus.DAL.Seeder.Seeders;

public sealed class TarotCardSeeder(
    ISeedRepository repository,
    IWebHostEnvironment environment,
    TarotStorage storage) : ITarotCardSeeder
{
    /// <inheritdoc/>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var cards = await ReadCatalogAsync(cancellationToken);

        await repository.AddCardsAsync(
            cards,
            cancellationToken
        );
    }

    /// <summary>Проверяет все записи, включая повторные идентификаторы и ссылки за пределы каталога.</summary>
    /// <param name="cancellationToken">Отмена чтения.</param>
    /// <returns>Проверенные карты с уникальными идентификаторами.</returns>
    /// <exception cref="InvalidDataException">Поврежден каталог или не найдено изображение.</exception>
    /// <exception cref="IOException">Не удалось прочитать файл.</exception>
    private async Task<TarotCardDefinition[]> ReadCatalogAsync(CancellationToken cancellationToken)
    {
        var directory = Path.Combine(
            environment.WebRootPath ?? Path.Combine(
                environment.ContentRootPath,
                "wwwroot"
            ),
            "tarot"
        );
        var cards = await CatalogFile.ReadAsync<TarotCardDefinition[]>(
            directory,
            "cards.json",
            cancellationToken
        );

        if (cards.Length == 0)
            throw new InvalidDataException("Пустой каталог cards.json");

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var images = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<Guid>();

        for (var index = 0; index < cards.Length; index++)
        {
            var card = cards[index];

            if (card == null || card.Id == Guid.Empty || !ids.Add(card.Id)
                || !names.Add(card.Name) || !CatalogFile.IsText(
                    card.Name,
                    100
                )
                || !CatalogFile.IsText(
                    card.Meaning,
                    2000
                ))
                throw new InvalidDataException($"Некорректная запись cards.json [{index}], карта {card?.Id}");

            var file = card.Image;

            if (string.IsNullOrWhiteSpace(file) || file.Length > 255 || !images.Add(file)
                || file.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or '.'))
                || Path.GetExtension(file) is not (".svg" or ".webp" or ".png" or ".jpg" or ".jpeg")
                || !char.IsAsciiLetterOrDigit(file[0]) || file.Contains(".."))
                throw new InvalidDataException($"cards.json [{index}], карта {card.Id}, недопустимое имя {file}");
        }

        // Проверяем всю поставку до копирования в настроенное хранилище.
        var imagesToInstall = new FileInfo[cards.Length];
        CheckImages(
            cards,
            index => imagesToInstall[index] = storage.ValidateImage(cards[index].Image)
        );
        CheckImages(
            cards,
            index => storage.InstallImage(imagesToInstall[index])
        );

        return cards;
    }

    /// <summary>Добавляет к ошибке проверки или установки файла позицию карты в каталоге.</summary>
    /// <param name="cards">Проверенные записи каталога.</param>
    /// <param name="process">Действие с изображением по индексу карты.</param>
    /// <exception cref="InvalidDataException">Изображение отсутствует, недоступно или имеет недопустимый путь.</exception>
    private static void CheckImages(
        TarotCardDefinition[] cards,
        Action<int> process)
    {
        for (var index = 0; index < cards.Length; index++)
        {
            var card = cards[index];

            try
            {
                process(index);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                throw new InvalidDataException(
                    $"cards.json [{index}], карта {card.Id}, недоступно изображение {card.Image}",
                    exception
                );
            }
        }
    }
}