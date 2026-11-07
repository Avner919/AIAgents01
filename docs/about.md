# О проекте AIAgents01

Репозиторий: [Avner919/AIAgents01](https://github.com/Avner919/AIAgents01).

## Краткое описание

Проект содержит консольную утилиту `Exchange` для управления файловым обменом с ГП через внешний клиент `m_exchng.exe` (ElpClient). Утилита запускает клиент, координирует его работу через именованные события Windows, ожидает завершения обмена с заданным таймаутом и записывает диагностические сообщения в лог. Результат выполнения возвращается кодом завершения процесса.

Настройки загружаются из `embeddedsettings.json`, затем `appsettings.json` и переменных окружения; последующие источники переопределяют предыдущие. Для реального обмена нужны Windows, установленный внешний клиент и настроенные каталоги входящих и исходящих файлов.

## Стек

- **C# / .NET 8** — консольное приложение `Exchange/Exchange.csproj` с целевой платформой `net8.0`.
- **Windows API через .NET** — управление процессами и синхронизация через `EventWaitHandle`.
- **Microsoft.Extensions.Configuration** — загрузка JSON-конфигурации, переменных окружения и привязка настроек к моделям.
- **NLog 6.0.4 / NLog.Web.AspNetCore 6.0.4** — журналирование с настройками в `Exchange/exchangeNlog.config`.
- **xUnit 2.9.3 / Microsoft.NET.Test.Sdk 17.14.1 / xunit.runner.visualstudio 3.1.5** — тестовый проект `Tests/Exchange.Tests.csproj` и запуск через `dotnet test`.
- **.NET CLI / NuGet** — сборка, восстановление зависимостей и тестирование; решение `AIPractice1.slnx` требует SDK с поддержкой формата `.slnx`.

Существующий end-to-end тест `Tests/ProgramEndToEndTests.cs` проверяет ошибку запуска при некорректной конфигурации в изолированном временном каталоге, не затрагивая реальные процессы клиента обмена. Команда запуска всех тестов: `dotnet test AIPractice1.slnx` из корня репозитория.

## Проектные навыки агента

- [run-and-fix-tests](../.agents/skills/run-and-fix-tests/SKILL.md) — автоматически запускает все тесты после изменений кода, устраняет причины падений в рамках задачи и повторно проверяет решение.
- [review-pull-request](../.agents/skills/review-pull-request/SKILL.md) — по явному запросу пользователя (`$review-pull-request` с URL или номером PR) проверяет pull request на ошибки, регрессии и пробелы в тестах, возвращая замечания в чат.

# HomeWork #1

1) Rename failure

![image-20261027102722069](C:\Projects\GitHub\AIAgents01\Docs\Screenshots\img2.png)

2. Session 2. Claude-mem up and running

![image-20261027103822022](C:\Projects\GitHub\AIAgents01\docs\Screenshots\img1.png)

# HomeWork #2

Before compact

![](C:\Projects\GitHub\AIAgents01\docs\Screenshots\context_status.png)

After compact

![](C:\Projects\GitHub\AIAgents01\docs\Screenshots\context_status_compacted.png)

# HomeWork #3

![](C:\Projects\GitHub\AIAgents01\docs\ScreenShots\UiAdmin1.png)

![](C:\Projects\GitHub\AIAgents01\docs\ScreenShots\UiAdmin2.png)

![](C:\Projects\GitHub\AIAgents01\docs\ScreenShots\UiAdmin3.png)
