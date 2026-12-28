using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace DayInFocus.DAL.Seeder;

public sealed class TarotStorage
{
    // Только выпущенные до переноса пары. Новые записи JSON не расширяют область обновления.
    internal static readonly IReadOnlyDictionary<Guid, string> LegacyPaths = new Dictionary<Guid, string>
    {
        [Guid.Parse("d99ef826-5912-44de-8a2c-0f47a02f9601")] = "/tarot/sun.svg",
        [Guid.Parse("d99ef826-5912-44de-8a2c-0f47a02f9602")] = "/tarot/moon.svg",
        [Guid.Parse("d99ef826-5912-44de-8a2c-0f47a02f9603")] = "/tarot/star.svg",
        [Guid.Parse("d99ef826-5912-44de-8a2c-0f47a02f9604")] = "/tarot/world.svg",
        [Guid.Parse("d99ef826-5912-44de-8a2c-0f47a02f9605")] = "/tarot/wheel.svg",
        [Guid.Parse("d99ef826-5912-44de-8a2c-0f47a02f9606")] = "/tarot/justice.svg",
    };

    private readonly string _source;
    private readonly string _destination;

    public TarotStorage(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var root = environment.ContentRootPath;
        var project = File.Exists(Path.Combine(
            root,
            "DayInFocusAPI.csproj"
        ));
        var configured = configuration["FileStorage:RootPath"] ?? (project ? "../File" : "File");

        RootPath = Path.GetFullPath(
            configured,
            root
        );
        _source = Path.GetFullPath(
            project ? "../File/tarot" : "SeedData/tarot",
            root
        );
        _destination = Path.Combine(
            RootPath,
            "tarot"
        );
    }

    public string RootPath { get; }

    public static bool IsLegacyPath(string? path) => LegacyPaths.Values.Contains(path);

    internal FileInfo ValidateImage(string file)
    {
        var source = FindImage(
            _source,
            file
        );

        if (source == null)
            throw new InvalidDataException($"Нет штатного изображения {file}");

        return source;
    }

    internal void InstallImage(FileInfo source)
    {
        if (_source == _destination)
            return;

        var file = source.Name;
        var destination = FindImage(
            _destination,
            file
        );

        if (destination != null)
            return;

        Directory.CreateDirectory(_destination);

        try
        {
            File.Copy(
                source.FullName,
                Path.Combine(
                    _destination,
                    file
                ),
                overwrite: false
            );
        }
        catch (IOException) when (FindImage(
            _destination,
            file
        ) != null)
        {
            // Другой экземпляр успел установить файл первым.
        }
    }

    /// <summary>Проверяет регистр имени даже на Windows и запрещает ссылки внутри хранилища.</summary>
    /// <param name="path">Каталог изображений.</param>
    /// <param name="file">Проверенное имя без компонентов пути.</param>
    /// <returns>Файл с точным именем или null, если его нет.</returns>
    /// <exception cref="InvalidDataException">Обнаружена ссылка либо пустой файл или не совпадает регистр.</exception>
    /// <exception cref="IOException">Ошибка чтения каталога.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к каталогу.</exception>
    private static FileInfo? FindImage(
        string path,
        string file)
    {
        var directory = new DirectoryInfo(path);

        if (directory.LinkTarget != null)
            throw new InvalidDataException($"Ссылка вместо каталога {directory.FullName}");

        if (!directory.Exists)
            return null;

        var image = directory
            .EnumerateFiles(file)
            .FirstOrDefault();

        if (image != null && (image.Name != file || image.LinkTarget != null || image.Length == 0))
            throw new InvalidDataException($"Недопустимый путь {image.FullName}");

        return image;
    }
}