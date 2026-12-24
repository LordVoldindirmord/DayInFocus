# Клиент DayInFocus

Клиент использует React, TypeScript, Vite, React Compiler и SCSS. Сейчас в нем есть стартовый экран с названием приложения. Подключение к API будет добавлено после согласования контрактов.

## Запуск

Открой папку `Frontend` в VS Code и выполни команды в терминале этой папки. Для локального запуска по HTTPS нужен действующий доверенный сертификат разработки ASP.NET Core.

```powershell
npm ci
npm run https:setup
npm run dev
```

Клиент откроется по адресу [https://localhost:3001](https://localhost:3001). Команда `npm run https:setup` экспортирует существующий сертификат и ключ в локальную папку `.certs`. Команды сборки и проверки не используют сертификат.

## Проверки

```powershell
npm run typecheck
npm run lint
npm run build
```

Сборка сохраняется в `dist`. Команда `npm run preview` показывает ее на том же HTTPS-адресе. Для модульных тестов настроен Vitest с командой `npm test`. Файлы тестов можно размещать в `tests/unit`.
