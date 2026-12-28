using DayInFocus.Domain.InternalModel.Tarot;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace DayInFocus.Tests;

public sealed class TarotDeckTests
{
    [Fact]
    public async Task DeckContainsAllMajorAndMinorArcana()
    {
        string[] major =
        [
            "Шут", "Маг", "Верховная Жрица", "Императрица", "Император", "Иерофант",
            "Влюбленные", "Колесница", "Сила", "Отшельник", "Колесо Фортуны",
            "Справедливость", "Повешенный", "Смерть", "Умеренность", "Дьявол",
            "Башня", "Звезда", "Луна", "Солнце", "Суд", "Мир"
        ];
        string[] suits = ["Жезлов", "Кубков", "Мечей", "Пентаклей"];
        string[] ranks =
        [
            "Туз", "Двойка", "Тройка", "Четверка", "Пятерка", "Шестерка", "Семерка",
            "Восьмерка", "Девятка", "Десятка", "Паж", "Рыцарь", "Королева", "Король"
        ];
        var minor = from suit in suits
                    from rank in ranks
                    select $"{rank} {suit}";
        var expected = major
            .Concat(minor)
            .Order(StringComparer.Ordinal);

        var root = Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_CONTENT_ROOT") ?? AppContext.BaseDirectory;
        var json = await File.ReadAllTextAsync(Path.Combine(
            root,
            "wwwroot/tarot/cards.json"
        ));
        var cards = JsonSerializer.Deserialize<TarotCardDefinition[]>(
            json,
            JsonSerializerOptions.Web
        )!;

        Assert.Equal(
            expected,
            cards
                .Select(card => card.Name)
                .Order(StringComparer.Ordinal)
        );
        Assert.Distinct(cards.Select(card => card.Id));
        Assert.Distinct(cards.Select(card => card.Image));
        Assert.Distinct(cards.Select(card => card.Meaning));

        XNamespace svg = "http://www.w3.org/2000/svg";

        foreach (var card in cards)
        {
            Assert.NotEqual(
                Guid.Empty,
                card.Id
            );
            Assert.False(string.IsNullOrWhiteSpace(card.Meaning));

            var image = XElement.Load(Path.Combine(
                root,
                "SeedData/tarot",
                card.Image
            ));

            Assert.Equal(
                svg + "svg",
                image.Name
            );
            Assert.Equal(
                card.Name,
                image.Element(svg + "title")?.Value
            );
        }
    }
}