# DayInFocus

## Быстрый запуск на Windows

Понадобятся PowerShell, .NET SDK 10 и среда ASP.NET Core 10, Node.js 22.22.2 или новее в ветке 22, npm и запущенный PostgreSQL с `createdb` в PATH. Откройте три терминала PowerShell в корне клонированного репозитория.

В первом терминале подготовьте клиент и запустите локальную тестовую почту. Подтвердите доверие к сертификату, если Windows запросит подтверждение.

```powershell
dotnet dev-certs https --trust
Set-Location Frontend
npm ci
npm run https:setup
if (!(Test-Path .env.local)) { Copy-Item .env.example .env.local }
node scripts/test-mail.mjs
```

Во втором терминале создайте пустую базу и запустите API. Укажите роль PostgreSQL с правом создавать базы. Если имя `dayinfocus_test_local` занято, задайте другое в `$database`. API применит миграции при запуске.

```powershell
Set-Location Backend
$database = 'dayinfocus_test_local'
$role = Read-Host 'Роль PostgreSQL'
createdb -h localhost -U $role $database
if ($LASTEXITCODE -ne 0) { throw 'Не удалось создать базу PostgreSQL' }

$db = [System.Data.Common.DbConnectionStringBuilder]::new()
$db['Host'] = 'localhost'
$db['Database'] = $database
$db['Username'] = $role
$db['Password'] = [Net.NetworkCredential]::new('', (Read-Host 'Пароль PostgreSQL' -AsSecureString)).Password
$db['Timezone'] = 'UTC'
$env:ConnectionStrings__DefaultConnection = $db.ConnectionString
$env:Smtp__Host = 'localhost'
$env:Smtp__Port = '25291'
$env:Smtp__Username = 'calendar@example.test'
$env:Smtp__Password = [Guid]::NewGuid().ToString()
dotnet run --project DayInFocusAPI --launch-profile https
```

В третьем терминале запустите клиент.

```powershell
Set-Location Frontend
npm run dev
```

Откройте [DayInFocus](https://localhost:3001) и зарегистрируйтесь с адресом `@example.test`, который появился в первом терминале. Откройте ссылку на локальный почтовый ящик из того же терминала, подтвердите адрес и выберите темы новостей. Платные сервисы и ключи API для запуска не нужны.