# DayInFocus

## Быстрый запуск на Windows

Понадобятся .NET SDK 10, Node.js 22.22.2 или новее в ветке 22 и запущенный PostgreSQL.

### Настройки и база

Создайте файл `%APPDATA%\Microsoft\UserSecrets\DayInFocusSecrets\secrets.json` (при необходимости создайте папку). Укажите свой пароль PostgreSQL, адрес Mail.ru и пароль приложения для этого ящика.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=DayInFocus;Username=postgres;Password=YOUR_POSTGRES_PASSWORD"
  },
  "Smtp": {
    "Username": "example@mail.ru",
    "Password": "YOUR_MAIL_APP_PASSWORD"
  }
}
```

Пустую базу `DayInFocus` создайте один раз в pgAdmin или командой `createdb -h localhost -U postgres DayInFocus`. При запуске API сам создаст таблицы и заполнит справочники.

### Запуск

Из корня репозитория запустите API в PowerShell.

```powershell
dotnet dev-certs https --trust
dotnet run --project Backend/DayInFocusAPI --launch-profile https
```

Во втором терминале, также из корня репозитория, запустите клиент.

```powershell
Set-Location Frontend
npm ci
npm run https:setup
if (!(Test-Path .env.local)) { Copy-Item .env.example .env.local }
npm run dev
```

Откройте [DayInFocus](https://localhost:3001), зарегистрируйтесь и подтвердите почту. Для проверки без почтового ящика Mail.ru используйте [локальную тестовую почту](Frontend/README.md#запуск-из-чистого-клона).

## Основные экраны

### Мой день

На главном экране видны календарь, привычки на выбранную дату и персональная лента новостей.

![Календарь, две выполненные привычки и лента новостей](Frontend/docs/screens/readme-day.png)

### Темная тема

Тема переключается кнопкой в шапке. На снимке открыт гороскоп для выбранного дня.

![Кабинет в темной теме с гороскопом, привычками и новостями](Frontend/docs/screens/readme-dark.png)

| Вход | Профиль |
| --- | --- |
| ![Экран входа в DayInFocus](Frontend/docs/screens/readme-login.png) | ![Профиль с датой рождения, знаком зодиака и интересами](Frontend/docs/screens/readme-profile.png) |
| Можно войти по логину или почте, зарегистрироваться или восстановить пароль. | Дата рождения определяет возраст и знак зодиака. Выбранные темы влияют на новости. |

| История привычек | Развлечения |
| --- | --- |
| ![История выполненных привычек за месяц](Frontend/docs/screens/readme-history.png) | ![Гороскоп, вытянутая карта Таро и результат броска кубика](Frontend/docs/screens/readme-games.png) |
| История показывает, какие привычки выполнены в каждый день месяца. | Карта Таро сохраняется за выбранным днем, а последний бросок кубика виден при любой дате. |

## Как оценка меняет подборку

До оценки новость из темы «Наука и образование» стояла второй с баллом 0,60. После нажатия «Интересно» поправка всей темы выросла с 0,00 до +0,02. Балл этой новости стал 0,62, и она поднялась на первое место.

| До оценки | После оценки «Интересно» |
| --- | --- |
| ![Новость на втором месте с баллом 0,60 до оценки](Frontend/docs/screens/readme-news-before.png) | ![Та же новость на первом месте с баллом 0,62 после оценки](Frontend/docs/screens/readme-news-after.png) |

Лента показывает, как изменились поправка и позиция. В настройках можно сбросить оценки и сохранить выбранные интересы.
