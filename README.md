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
