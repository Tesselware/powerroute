# Tesselware PowerRoute 0.1.0
[Product page](https://tesselware.github.io/site/apps/powerroute/) · [Latest release](https://github.com/Tesselware/powerroute/releases/latest) · [Actions](https://github.com/Tesselware/powerroute/actions)


PowerRoute, локальный менеджер профилей питания для Windows 11 от Tesselware Labs. Брендовая основа проекта: `Tesselware`, `Tesselware Labs` и tagline `Open-source tools for a calmer Windows`.

## Что входит в релиз

- нативное WPF-приложение на .NET 8
- русская Fluent-inspired оболочка в светлой и тёмной теме
- чтение активного плана через `PowerGetActiveScheme` и `PowerReadFriendlyName`
- чтение источника питания и батареи через `GetSystemPowerStatus`
- read-only fallback через `powercfg.exe /GETACTIVESCHEME`
- рабочая навигация по обзору, профилям, правилам, истории и настройкам
- локальная история последних 20 проверок
- загрузка, успех, предупреждение и ошибка с повтором
- unit tests, CI workflow и portable packaging

Версия 0.1.0 работает в режиме только чтения. Она не меняет системные планы, не требует прав администратора и не отправляет данные в сеть.

## Требования Windows

- Windows 11 x64
- .NET 8 Desktop Runtime для обычного portable ZIP
- .NET 8 SDK для сборки из исходников
- PowerShell для build и packaging scripts

WinUI 3 отсутствовал в рабочей среде, поэтому релиз использует WPF с локальными Fluent-inspired стилями.

## Запуск из исходников

```powershell
dotnet restore .\PowerRoute.sln
dotnet build .\PowerRoute.sln --configuration Debug
dotnet run --project .\src\PowerRoute.App\PowerRoute.App.csproj --configuration Debug
```

Запуск собранного файла:

```powershell
.\src\PowerRoute.App\bin\Debug\net8.0-windows\PowerRoute.exe
```

## Проверка

```powershell
dotnet test .\PowerRoute.sln --configuration Debug
```

CI workflow находится в `.github/workflows/ci.yml` и запускается на `windows-latest`.

## Публикация и упаковка

```powershell
.\scripts\publish.ps1
.\scripts\package.ps1
```

Обычный portable ZIP появится в `artifacts\PowerRoute-0.1.0-win-x64.zip`, self-contained вариант в `artifacts\PowerRoute-0.1.0-win-x64-self-contained.zip`. По умолчанию ZIP использует установленный .NET 8 Desktop Runtime. Для self-contained варианта:

```powershell
.\scripts\package.ps1 -SelfContained
```

Исходник Inno Setup находится в `installer\PowerRoute.iss`. Скрипт `scripts\build-installer.ps1` сначала создает ZIP, затем собирает installer, если `ISCC.exe` доступен в `PATH`.

## Локальные данные

PowerRoute сохраняет состояние в:

```text
%LocalAppData%\Tesselware\PowerRoute\local-state.json
```

Файл содержит выбранную тему и до 20 снимков состояния. Запись проходит через временный файл. Для локального QA можно указать `POWERROUTE_DATA_ROOT`, обычный запуск эту переменную не требует.

## Структура

```text
15-powerroute/
├── docs/
│   ├── architecture.md
│   ├── ux-ui.md
│   ├── threat-model.md
│   └── visual-qa.md
├── src/
│   ├── PowerRoute.App/
│   ├── PowerRoute.Core/
│   └── PowerRoute.Platform.Windows/
├── tests/
├── scripts/
├── installer/
├── release/
├── .github/workflows/
├── LICENSE
├── PRIVACY.md
├── PowerRoute.sln
└── ROADMAP.md
```

## Документы

- [Архитектура](docs/architecture.md)
- [UI/UX план](docs/ux-ui.md)
- [Модель угроз](docs/threat-model.md)
- [Visual QA](docs/visual-qa.md)
- [Release и packaging](release/README.md)
- [Installer](installer/README.md)
- [MIT License](LICENSE)
- [Privacy note](PRIVACY.md)

## Безопасная граница

Код платформы использует только read-only вызовы. `PowerSetActiveScheme`, операции записи параметров, Task Scheduler, реестр, сеть и elevation в релиз 0.1.0 не входят.



