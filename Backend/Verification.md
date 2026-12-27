# Проверка API DayInFocus

## Обработка ошибок БД и начальные данные

Проверка выполнена 27 декабря 2026 года на .NET SDK 11.0.101, ASP.NET Core 10.0.16, dotnet-ef 10.0.16 и отдельном PostgreSQL 17.4. Рабочая БД не использовалась. Сборка в папке проекта и в чистой копии прошла без ошибок и предупреждений. В каждом из трех прогонов прошли все 26 тестов без пропусков. Это 20 проверок исполнителя, пять проверок возраста и один сквозной сценарий с несколькими группами проверок.

| Прогон | База | Результат |
| --- | --- | --- |
| Основной проект, Debug | `dayinfocus_test_main` | 26 из 26 |
| Чистая копия, Debug | `dayinfocus_test_clean` | 26 из 26 |
| Чистая копия, Release с каталогом публикации | `dayinfocus_test_published` | 26 из 26 |

Чистая копия собрана из рабочих файлов по `git ls-files -co --exclude-standard -- Backend Frontend` с проверкой хешей. В нее вошли правки из индекса и новые файлы, без предыдущих результатов сборки. Исходные 103 изменения в индексе сохранились. Новая доработка оставлена вне индекса. В четырех публичных интерфейсах кабинета изменена только документация. Auth, DTO, маршруты и исходники клиента сохранены.

### Команды

Запускайте из `Backend`. Параметры подключения описаны в [README](README.md#воспроизводимая-проверка). Для каждого запуска интеграционного сценария нужна своя пустая тестовая база. В проверке использовался отдельный кластер на `127.0.0.1:55487`, публикация выполнялась во временные каталоги вне проекта.

```powershell
dotnet build DayInFocusAPI.slnx -p:ShouldRunNpmInstall=false -p:ShouldRunBuildScript=false
dotnet test DayInFocus.Tests --no-build
dotnet ef migrations has-pending-model-changes --project DayInFocus.DAL --startup-project DayInFocusAPI --no-build
dotnet publish DayInFocusAPI/DayInFocusAPI.csproj --no-restore -c Release -o $publish
git diff --check
```

Переменная `$publish` обозначает полный путь к новому каталогу публикации. После переключения `DAYINFOCUS_TEST_DB` на следующую пустую базу файлы публикации проверяются так.

```powershell
$env:DAYINFOCUS_TEST_CONTENT_ROOT = $publish
dotnet test DayInFocus.Tests -c Release --no-restore
```

Для проверки миграции на прежней схеме в отдельной копии исходного Backend выполнены шесть прежних тестов на `dayinfocus_test_legacy`. Затем `ConnectionStrings__DefaultConnection` в процессе проверки задан для этой же тестовой базы. Из обновленного проекта выполнена команда ниже.

```powershell
dotnet ef database update --project DayInFocus.DAL --startup-project DayInFocusAPI --no-build
```

### Что подтвердили проверки

| Проверка | Фактический результат |
| --- | --- |
| Исполнитель | Сохранил исходные объекты ответов, пропустил отмену до запуска и во время операции. Конфликт EF и четыре SQLSTATE напрямую или внутри EF дали 409 и Warning. Проверена глубокая цепочка причин. Прочие ошибки дали 500 и Error. Логгер получил исходное исключение и имя операции один раз. |
| Кабинет | Проверены 401 до входа, 400 при валидации, 404 для чужой привычки, первичный выбор тем, два владельца, параллельные оценки, сброс и изменение интересов. |
| Откаты | Ограничение `test_failure` нарушилось при изменении веса после вставки оценки. Ни одна запись не сохранилась. Ограничение `test_import` на седьмой публикации отменило предыдущие изменения статей. Метка успеха осталась прежней. Оба HTTP-ответа содержали код 500, нейтральное описание и пустые данные. В файле ошибок найдена ровно одна прикладная запись на каждый сбой с типом PostgresException и именем метода. |
| RSS | Управляемый отказ HTTP 503 дал 200 с `cached` или `sample`. Повтор после сбоя БД успешно обновил ленту. Реальные сайты и доставка SMTP в этой доработке не проверялись. |
| Сидеры | На пустой базе созданы 2 роли, 3 темы, 3 источника, 6 карт, 12 установок и 12 гороскопов. Повторный и параллельный запуск восстановил пропуски и сохранил роль с другим UUID, связи, правки, оценки и веса. Проверена регистрация параллельно с запуском и отказ при несовместимой теме источника. |
| Ошибка входного файла | Для каждого из четырех каталогов повреждена последняя запись в отдельной копии. Хост остановился, в исключении указаны файл и индекс. Справочник не заполнен частично, в журнале присутствуют Critical и имя сидера. |
| Развлечения | Проверены одна фактическая установка при гонке, прежняя выдача после правки, новые тексты из БД после перезапуска, стабильный гороскоп и 409 при пустом необходимом каталоге. |
| Схема | Миграция `AddEntertainmentCatalogs` применилась с нуля и поверх четырех прежних миграций. Для 19 прежних прикладных таблиц совпали количества и контрольные суммы всех строк до обновления, после него и после старта двух экземпляров. EF не обнаружил расхождений модели со снимком. |
| Запуск публикации | В дополнение к тестовому хосту запускались два процесса `dotnet DayInFocusAPI.dll` на разных локальных портах на чистой схеме и на обновленной базе. Шесть SVG, JSON Таро и пробный файл по префиксу `/File` дали 200, три файла в `/SeedData` дали 404, запрос новостей без входа дал 401. На базе без схемы процесс завершился с ошибкой. В журнале одна прикладная запись Critical с `TarotCardSeeder.SeedAsync` и PostgresException. |

Первоначальный запуск интеграционного сценария в ограниченной среде не получил доступа к журналу Windows. Итоговые прогоны выполнены с доступом к системному журналу на новых тестовых базах. Тестовые письма перехвачены в памяти, ответы RSS смоделированы. Внешняя публикация не выполнялась.

### Вклад исполнителей

Три исполнителя DeepSeek Flash работали через Harness в режиме headless с уровнем high в раздельных копиях согласованных исходников. Первый подготовил исполнитель и модульные тесты, второй подключил его к десяти операциям профиля, привычек и новостей, третий отделил ошибки загрузки RSS от ошибок репозитория. Все три сессии завершены с кодом 0 и статусом completed.

Codex сверил изменения, проверил сохранность исходных тел десяти методов, уточнил фильтр сетевых ошибок, сообщения журнала и проверки исполнителя. Codex также подключил пять методов развлечений, реализовал каталоги, миграцию, загрузку, проверки и транзакции, регистрацию зависимостей, диагностику запуска, интеграционные проверки и документацию. Все сборки и проверки PostgreSQL выполнены ведущим агентом.

### Измененные и новые файлы этой доработки

В таблице приведены все 55 файлов относительно `Backend`.

| Каталог | Файлы |
| --- | --- |
| `DayInFocus.DAL/Configurations` | [HoroscopeConfiguration.cs](DayInFocus.DAL/Configurations/HoroscopeConfiguration.cs), [InstallationPhraseConfiguration.cs](DayInFocus.DAL/Configurations/InstallationPhraseConfiguration.cs) |
| `DayInFocus.DAL/Context` | [DayInFocusDbContext.cs](DayInFocus.DAL/Context/DayInFocusDbContext.cs) |
| `DayInFocus.DAL/Interfaces` | [IEntertainmentRepository.cs](DayInFocus.DAL/Interfaces/IEntertainmentRepository.cs), [ISeedRepository.cs](DayInFocus.DAL/Interfaces/ISeedRepository.cs) |
| `DayInFocus.DAL/Migrations` | [20261227115611_AddEntertainmentCatalogs.Designer.cs](DayInFocus.DAL/Migrations/20261227115611_AddEntertainmentCatalogs.Designer.cs), [20261227115611_AddEntertainmentCatalogs.cs](DayInFocus.DAL/Migrations/20261227115611_AddEntertainmentCatalogs.cs), [DayInFocusDbContextModelSnapshot.cs](DayInFocus.DAL/Migrations/DayInFocusDbContextModelSnapshot.cs) |
| `DayInFocus.DAL/Repositories` | [EntertainmentRepository.cs](DayInFocus.DAL/Repositories/EntertainmentRepository.cs), [SeedRepository.cs](DayInFocus.DAL/Repositories/SeedRepository.cs) |
| `DayInFocus.DAL/Seeder` | [CatalogFile.cs](DayInFocus.DAL/Seeder/CatalogFile.cs) |
| `DayInFocus.DAL/Seeder/Interfaces` | [IEntertainmentSeeder.cs](DayInFocus.DAL/Seeder/Interfaces/IEntertainmentSeeder.cs), [INewsCatalogSeeder.cs](DayInFocus.DAL/Seeder/Interfaces/INewsCatalogSeeder.cs), [IRoleSeeder.cs](DayInFocus.DAL/Seeder/Interfaces/IRoleSeeder.cs), [ISeeder.cs](DayInFocus.DAL/Seeder/Interfaces/ISeeder.cs), [ITarotCardSeeder.cs](DayInFocus.DAL/Seeder/Interfaces/ITarotCardSeeder.cs) |
| `DayInFocus.DAL/Seeder/Seeders` | [EntertainmentSeeder.cs](DayInFocus.DAL/Seeder/Seeders/EntertainmentSeeder.cs), [NewsCatalogSeeder.cs](DayInFocus.DAL/Seeder/Seeders/NewsCatalogSeeder.cs), [RoleSeeder.cs](DayInFocus.DAL/Seeder/Seeders/RoleSeeder.cs), [Seeder.cs](DayInFocus.DAL/Seeder/Seeders/Seeder.cs), [TarotCardSeeder.cs](DayInFocus.DAL/Seeder/Seeders/TarotCardSeeder.cs) |
| `DayInFocus.Domain/Entity` | [HoroscopeEntity.cs](DayInFocus.Domain/Entity/HoroscopeEntity.cs), [InstallationPhraseEntity.cs](DayInFocus.Domain/Entity/InstallationPhraseEntity.cs) |
| `DayInFocus.Domain/InternalModel/Entertainment` | [DailyInstallationData.cs](DayInFocus.Domain/InternalModel/Entertainment/DailyInstallationData.cs) |
| `DayInFocus.Domain/InternalModel/Seed` | [EntertainmentCatalog.cs](DayInFocus.Domain/InternalModel/Seed/EntertainmentCatalog.cs), [NewsCatalog.cs](DayInFocus.Domain/InternalModel/Seed/NewsCatalog.cs), [RoleDefinition.cs](DayInFocus.Domain/InternalModel/Seed/RoleDefinition.cs), [SourceDefinition.cs](DayInFocus.Domain/InternalModel/Seed/SourceDefinition.cs), [TopicDefinition.cs](DayInFocus.Domain/InternalModel/Seed/TopicDefinition.cs) |
| `DayInFocus.Service/Account/Implementations` | [AccountService.cs](DayInFocus.Service/Account/Implementations/AccountService.cs) |
| `DayInFocus.Service/Account/Interfaces` | [IAccountService.cs](DayInFocus.Service/Account/Interfaces/IAccountService.cs) |
| `DayInFocus.Service/Common/Implementations` | [ServiceExecutor.cs](DayInFocus.Service/Common/Implementations/ServiceExecutor.cs) |
| `DayInFocus.Service/Common/Interfaces` | [IServiceExecutor.cs](DayInFocus.Service/Common/Interfaces/IServiceExecutor.cs) |
| `DayInFocus.Service/Entertainment/Implementations` | [EntertainmentService.cs](DayInFocus.Service/Entertainment/Implementations/EntertainmentService.cs) |
| `DayInFocus.Service/Entertainment/Interfaces` | [IEntertainmentService.cs](DayInFocus.Service/Entertainment/Interfaces/IEntertainmentService.cs) |
| `DayInFocus.Service/Habits/Implementations` | [HabitService.cs](DayInFocus.Service/Habits/Implementations/HabitService.cs) |
| `DayInFocus.Service/Habits/Interfaces` | [IHabitService.cs](DayInFocus.Service/Habits/Interfaces/IHabitService.cs) |
| `DayInFocus.Service/News/Implementations` | [NewsImporter.cs](DayInFocus.Service/News/Implementations/NewsImporter.cs), [NewsService.cs](DayInFocus.Service/News/Implementations/NewsService.cs) |
| `DayInFocus.Service/News/Interfaces` | [INewsService.cs](DayInFocus.Service/News/Interfaces/INewsService.cs) |
| `DayInFocus.Tests` | [CabinetTests.cs](DayInFocus.Tests/CabinetTests.cs), [CatalogStartupTests.cs](DayInFocus.Tests/CatalogStartupTests.cs), [DayInFocus.Tests.csproj](DayInFocus.Tests/DayInFocus.Tests.csproj), [RecordingLogger.cs](DayInFocus.Tests/RecordingLogger.cs), [ServiceExecutorTests.cs](DayInFocus.Tests/ServiceExecutorTests.cs), [TestApi.cs](DayInFocus.Tests/TestApi.cs) |
| `DayInFocusAPI` | [DayInFocusAPI.csproj](DayInFocusAPI/DayInFocusAPI.csproj) |
| `DayInFocusAPI/Extensions` | [DependencyInjection.cs](DayInFocusAPI/Extensions/DependencyInjection.cs), [FileLoggingExtension.cs](DayInFocusAPI/Extensions/FileLoggingExtension.cs), [WebApplicationExtension.cs](DayInFocusAPI/Extensions/WebApplicationExtension.cs) |
| `DayInFocusAPI/SeedData` | [entertainment.json](DayInFocusAPI/SeedData/entertainment.json), [news.json](DayInFocusAPI/SeedData/news.json), [roles.json](DayInFocusAPI/SeedData/roles.json) |
| `Backend` | [README.md](README.md), [Verification.md](Verification.md) |

## Предыдущий отчет о реализации кабинета

Ниже сохранены результаты предыдущего этапа до добавления новой миграции. Сведения о числе тестов, реальных RSS и составе исполнителей в этой части относятся только к тому этапу.

Реализованы четыре публичных сервиса, 15 новых маршрутов и прежний `GET /api/account/me`. Полная таблица методов, тел запросов и результатов находится в [README](README.md#контракт-кабинета). Контроллеры вызывают сервисы напрямую. Доступ новых функций к данным проходит через шесть репозиториев Scoped. Схема БД и клиент не менялись.

### Что запустить

Команды выполняются из `Backend`. Переменные окружения, отдельная пустая база для тестирования и параметры SMTP описаны в [инструкции](README.md). При проверке использованы .NET SDK 11.0.101, среда выполнения ASP.NET Core 10.0.16 и PostgreSQL 17.

```powershell
dotnet build DayInFocusAPI.slnx -p:ShouldRunNpmInstall=false -p:ShouldRunBuildScript=false
dotnet test DayInFocus.Tests --no-restore
dotnet ef database update --project DayInFocus.DAL --startup-project DayInFocusAPI --no-build
dotnet publish DayInFocusAPI/DayInFocusAPI.csproj -c Release
git ls-files DayInFocusAPI/wwwroot/tarot
```

### Результаты

Сборка прошла без ошибок и предупреждений. Выполнены пять проверок возраста и один сквозной сценарий с несколькими группами проверок. Тест использовал чистую базу отдельного экземпляра PostgreSQL и применил все миграции. Запуск EF после миграций подтвердил актуальность схемы.

| Область | Что проверено |
| --- | --- |
| Вход | Два новых аккаунта, получение токена из готового письма, подтверждение, отсутствие доступа до выбора, отказ при пустом и повторяющемся выборе, вход после сохранения и повторный вход без выбора. |
| Доступ и данные | Все 16 маршрутов кабинета без cookie вернули 401. Второй пользователь не видит чужих привычек, даты рождения, броска или оценки. Чужая и отсутствующая привычки дали 404. |
| MVC и профиль | Оболочка ошибок, обязательные поля, явное false, пустые GUID, диапазоны истории и лимита, повторный query-параметр, неправильный формат и невозможные даты. Проверены пустой профиль, границы шести лет, 29 февраля, знак и смена тем. |
| Привычки | Обрезка имени, крайние даты, одновременные отметки, независимость дней, обе границы истории, повторное снятие, повторное чтение с нового хоста. |
| Развлечения | Стабильная установка при параллельных запросах, гороскоп с учетом даты рождения, пустые результаты до POST, 409 при пустой колоде, повторы с единственной картой, полное совпадение POST и GET, параллельные броски и вытягивания. |
| Тестовые RSS | Успех, пустой канал, HTTP 503, повторный импорт с тем же GUID и новой ссылкой, сохранение оценки, недопустимые ссылки, обрезка заголовка, неизвестная дата, кеш, неоцениваемый снимок и свежесть после перезапуска. При шести параллельных запросах выполнена одна загрузка каждой ленты. |
| Оценки | Проверены баллы и объяснение, замена оценки, пределы ±0,50, влияние интересов на первую карточку, сброс, последующая оценка и конкурентные операции изменения интересов, оценки и сброса. |
| Откат | Ограничение `test_failure` в отдельной БД вызвало ошибку при записи веса после вставки оценки. Запрос вернул 500. В БД не осталось ни оценки, ни измененного веса. |
| Начальные данные | Повторный запуск и четыре одновременных запуска на частично заполненной БД восстановили каталог и отсутствующие связи. Проверено сохранение измененной карты, истории, выбора и веса. Некорректный путь к изображению в тестовой публикации остановил запуск до записи новой карты. |
| Комплект и публикация | Проверены индекс Git и чистый локальный клон временного снимка индекса. После публикации все шесть SVG и пробный файл по префиксу `/File` вернули 200. Реальный запрос подборки через HTTPS сохранил по 30 статей с датами от каждого из трех источников. |

В интеграционном тесте исходящее письмо перехватывалось на границе `IEmailService`. Доставка на внешний почтовый ящик не проверялась. Код штатного SMTP сохранен. Проверка реальных RSS проводилась отдельно от управляемых ответов и отражает состояние источников во время запуска.

### Распределение работы

Четыре исполнителя DeepSeek Flash подготовили профиль, привычки, развлечения и подборку с оценками. После уточнения каждый вынес доступ к данным в свой репозиторий. Codex проверил и доработал эти изменения, реализовал импорт RSS, заполнение справочников, карты, общую привязку дат, регистрацию зависимостей, интеграционные тесты и документацию.

### Измененные и добавленные файлы

Пути приведены относительно `Backend`. Включены все исходники, данные, тесты и документы из задачи.

| Папка | Файлы |
| --- | --- |
| `DayInFocus.DAL/Interfaces` | [IAccountRepository.cs](DayInFocus.DAL/Interfaces/IAccountRepository.cs), [IEntertainmentRepository.cs](DayInFocus.DAL/Interfaces/IEntertainmentRepository.cs), [IHabitRepository.cs](DayInFocus.DAL/Interfaces/IHabitRepository.cs), [INewsImportRepository.cs](DayInFocus.DAL/Interfaces/INewsImportRepository.cs), [INewsRepository.cs](DayInFocus.DAL/Interfaces/INewsRepository.cs), [ISeedRepository.cs](DayInFocus.DAL/Interfaces/ISeedRepository.cs) |
| `DayInFocus.DAL/Repositories` | [AccountRepository.cs](DayInFocus.DAL/Repositories/AccountRepository.cs), [EntertainmentRepository.cs](DayInFocus.DAL/Repositories/EntertainmentRepository.cs), [HabitRepository.cs](DayInFocus.DAL/Repositories/HabitRepository.cs), [NewsImportRepository.cs](DayInFocus.DAL/Repositories/NewsImportRepository.cs), [NewsRepository.cs](DayInFocus.DAL/Repositories/NewsRepository.cs), [SeedRepository.cs](DayInFocus.DAL/Repositories/SeedRepository.cs) |
| `DayInFocus.DAL/Seeder/Interfaces` | [INewsCatalogSeeder.cs](DayInFocus.DAL/Seeder/Interfaces/INewsCatalogSeeder.cs), [ITarotCardSeeder.cs](DayInFocus.DAL/Seeder/Interfaces/ITarotCardSeeder.cs) |
| `DayInFocus.DAL/Seeder/Seeders` | [NewsCatalogSeeder.cs](DayInFocus.DAL/Seeder/Seeders/NewsCatalogSeeder.cs), [RoleSeeder.cs](DayInFocus.DAL/Seeder/Seeders/RoleSeeder.cs), [Seeder.cs](DayInFocus.DAL/Seeder/Seeders/Seeder.cs), [TarotCardSeeder.cs](DayInFocus.DAL/Seeder/Seeders/TarotCardSeeder.cs) |
| `DayInFocus.Domain/Attributes` | [TopicIdsAttribute.cs](DayInFocus.Domain/Attributes/TopicIdsAttribute.cs) |
| `DayInFocus.Domain/DTO/Request/Account` | [UpdateBirthDateRequest.cs](DayInFocus.Domain/DTO/Request/Account/UpdateBirthDateRequest.cs), [UpdateInterestsRequest.cs](DayInFocus.Domain/DTO/Request/Account/UpdateInterestsRequest.cs) |
| `DayInFocus.Domain/DTO/Request/Auth` | [CompleteOnboardingRequest.cs](DayInFocus.Domain/DTO/Request/Auth/CompleteOnboardingRequest.cs) |
| `DayInFocus.Domain/DTO/Request/Common` | [SelectedDateQuery.cs](DayInFocus.Domain/DTO/Request/Common/SelectedDateQuery.cs) |
| `DayInFocus.Domain/DTO/Request/Entertainment` | [DrawTarotRequest.cs](DayInFocus.Domain/DTO/Request/Entertainment/DrawTarotRequest.cs) |
| `DayInFocus.Domain/DTO/Request/Habits` | [CreateHabitRequest.cs](DayInFocus.Domain/DTO/Request/Habits/CreateHabitRequest.cs), [HabitHistoryQuery.cs](DayInFocus.Domain/DTO/Request/Habits/HabitHistoryQuery.cs), [SetHabitCompletionRequest.cs](DayInFocus.Domain/DTO/Request/Habits/SetHabitCompletionRequest.cs) |
| `DayInFocus.Domain/DTO/Request/News` | [NewsFeedQuery.cs](DayInFocus.Domain/DTO/Request/News/NewsFeedQuery.cs), [SetNewsFeedbackRequest.cs](DayInFocus.Domain/DTO/Request/News/SetNewsFeedbackRequest.cs) |
| `DayInFocus.Domain/DTO/Response/Account` | [ProfileResponse.cs](DayInFocus.Domain/DTO/Response/Account/ProfileResponse.cs) |
| `DayInFocus.Domain/DTO/Response/Entertainment` | [DailyEntertainmentResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/DailyEntertainmentResponse.cs), [DailyInstallationResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/DailyInstallationResponse.cs), [DiceRollResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/DiceRollResponse.cs), [HoroscopeResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/HoroscopeResponse.cs), [LastDiceRollResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/LastDiceRollResponse.cs), [LastTarotDrawResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/LastTarotDrawResponse.cs), [TarotCardResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/TarotCardResponse.cs), [TarotDrawResponse.cs](DayInFocus.Domain/DTO/Response/Entertainment/TarotDrawResponse.cs) |
| `DayInFocus.Domain/DTO/Response/Habits` | [HabitCompletionResponse.cs](DayInFocus.Domain/DTO/Response/Habits/HabitCompletionResponse.cs), [HabitDayItemResponse.cs](DayInFocus.Domain/DTO/Response/Habits/HabitDayItemResponse.cs), [HabitHistoryResponse.cs](DayInFocus.Domain/DTO/Response/Habits/HabitHistoryResponse.cs), [HabitResponse.cs](DayInFocus.Domain/DTO/Response/Habits/HabitResponse.cs), [HabitsForDateResponse.cs](DayInFocus.Domain/DTO/Response/Habits/HabitsForDateResponse.cs) |
| `DayInFocus.Domain/DTO/Response/News` | [NewsFeedResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsFeedResponse.cs), [NewsFeedbackResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsFeedbackResponse.cs), [NewsItemResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsItemResponse.cs), [NewsPersonalizationResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsPersonalizationResponse.cs), [NewsRecommendationReasonResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsRecommendationReasonResponse.cs), [NewsSourceStatusResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsSourceStatusResponse.cs), [NewsTopicWeightResponse.cs](DayInFocus.Domain/DTO/Response/News/NewsTopicWeightResponse.cs) |
| `DayInFocus.Domain/Enum` | [NewsDataMode.cs](DayInFocus.Domain/Enum/NewsDataMode.cs), [NewsSourceState.cs](DayInFocus.Domain/Enum/NewsSourceState.cs), [ZodiacSign.cs](DayInFocus.Domain/Enum/ZodiacSign.cs) |
| `DayInFocus.Domain/InternalModel/Account` | [AccountInterestsUpdateResult.cs](DayInFocus.Domain/InternalModel/Account/AccountInterestsUpdateResult.cs), [AccountProfileData.cs](DayInFocus.Domain/InternalModel/Account/AccountProfileData.cs) |
| `DayInFocus.Domain/InternalModel/Entertainment` | [DailyInstallationData.cs](DayInFocus.Domain/InternalModel/Entertainment/DailyInstallationData.cs) |
| `DayInFocus.Domain/InternalModel/Habit` | [HabitHistoryData.cs](DayInFocus.Domain/InternalModel/Habit/HabitHistoryData.cs) |
| `DayInFocus.Domain/InternalModel/News` | [NewsArticleData.cs](DayInFocus.Domain/InternalModel/News/NewsArticleData.cs), [NewsFeedData.cs](DayInFocus.Domain/InternalModel/News/NewsFeedData.cs), [NewsFeedbackSaveResult.cs](DayInFocus.Domain/InternalModel/News/NewsFeedbackSaveResult.cs) |
| `DayInFocus.Domain/InternalModel/Tarot` | [TarotCardDefinition.cs](DayInFocus.Domain/InternalModel/Tarot/TarotCardDefinition.cs) |
| `DayInFocus.Service/Account/Implementations` | [AccountService.cs](DayInFocus.Service/Account/Implementations/AccountService.cs), [BirthDateCalculator.cs](DayInFocus.Service/Account/Implementations/BirthDateCalculator.cs) |
| `DayInFocus.Service/Account/Interfaces` | [IAccountService.cs](DayInFocus.Service/Account/Interfaces/IAccountService.cs) |
| `DayInFocus.Service` | [DayInFocus.Service.csproj](DayInFocus.Service/DayInFocus.Service.csproj), [EventTimeExtensions.cs](DayInFocus.Service/EventTimeExtensions.cs) |
| `DayInFocus.Service/Entertainment/Implementations` | [EntertainmentService.cs](DayInFocus.Service/Entertainment/Implementations/EntertainmentService.cs) |
| `DayInFocus.Service/Entertainment/Interfaces` | [IEntertainmentService.cs](DayInFocus.Service/Entertainment/Interfaces/IEntertainmentService.cs) |
| `DayInFocus.Service/Habits/Implementations` | [HabitService.cs](DayInFocus.Service/Habits/Implementations/HabitService.cs) |
| `DayInFocus.Service/Habits/Interfaces` | [IHabitService.cs](DayInFocus.Service/Habits/Interfaces/IHabitService.cs) |
| `DayInFocus.Service/News/Implementations` | [NewsImporter.cs](DayInFocus.Service/News/Implementations/NewsImporter.cs), [NewsService.cs](DayInFocus.Service/News/Implementations/NewsService.cs), [RssReader.cs](DayInFocus.Service/News/Implementations/RssReader.cs) |
| `DayInFocus.Service/News/Interfaces` | [INewsImporter.cs](DayInFocus.Service/News/Interfaces/INewsImporter.cs), [INewsService.cs](DayInFocus.Service/News/Interfaces/INewsService.cs) |
| `DayInFocus.Tests` | [AgeTests.cs](DayInFocus.Tests/AgeTests.cs), [CabinetTests.cs](DayInFocus.Tests/CabinetTests.cs), [DayInFocus.Tests.csproj](DayInFocus.Tests/DayInFocus.Tests.csproj), [PostgresFactAttribute.cs](DayInFocus.Tests/PostgresFactAttribute.cs), [TestApi.cs](DayInFocus.Tests/TestApi.cs), [TestMailbox.cs](DayInFocus.Tests/TestMailbox.cs), [TestRssHandler.cs](DayInFocus.Tests/TestRssHandler.cs) |
| Корень Backend | [DayInFocusAPI.slnx](DayInFocusAPI.slnx), [README.md](README.md), [Verification.md](Verification.md) |
| `DayInFocusAPI/Binding` | [CalendarDateBinder.cs](DayInFocusAPI/Binding/CalendarDateBinder.cs), [CalendarDateConverter.cs](DayInFocusAPI/Binding/CalendarDateConverter.cs) |
| `DayInFocusAPI/Controllers` | [AccountController.cs](DayInFocusAPI/Controllers/AccountController.cs), [AuthController.cs](DayInFocusAPI/Controllers/AuthController.cs), [EntertainmentController.cs](DayInFocusAPI/Controllers/EntertainmentController.cs), [HabitsController.cs](DayInFocusAPI/Controllers/HabitsController.cs), [NewsController.cs](DayInFocusAPI/Controllers/NewsController.cs) |
| `DayInFocusAPI/Extensions` | [DependencyInjection.cs](DayInFocusAPI/Extensions/DependencyInjection.cs), [ServiceCollectionExtension.cs](DayInFocusAPI/Extensions/ServiceCollectionExtension.cs) |
| `DayInFocusAPI` | [Program.cs](DayInFocusAPI/Program.cs), [news-sample.json](DayInFocusAPI/news-sample.json) |
| `DayInFocusAPI/wwwroot/tarot` | [cards.json](DayInFocusAPI/wwwroot/tarot/cards.json), [justice.svg](DayInFocusAPI/wwwroot/tarot/justice.svg), [moon.svg](DayInFocusAPI/wwwroot/tarot/moon.svg), [star.svg](DayInFocusAPI/wwwroot/tarot/star.svg), [sun.svg](DayInFocusAPI/wwwroot/tarot/sun.svg), [wheel.svg](DayInFocusAPI/wwwroot/tarot/wheel.svg), [world.svg](DayInFocusAPI/wwwroot/tarot/world.svg) |
