<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# Tesselware PowerRoute 0.3.0
[Product page](https://tesselware.github.io/site/apps/powerroute/) · [Latest release](https://github.com/Tesselware/powerroute/releases/latest) · [Actions](https://github.com/Tesselware/powerroute/actions)


PowerRoute, локальный менеджер профилей питания для Windows 11 от Tesselware Labs. Брендовая основа проекта: `Tesselware`, `Tesselware Labs` и tagline `Open-source tools for a calmer Windows`.

## Что входит в релиз

- нативное WPF-приложение на .NET 8
- русская Fluent-inspired оболочка в светлой и тёмной теме
- чтение активного плана через `PowerGetActiveScheme` и `PowerReadFriendlyName`
- чтение источника питания и батареи через `GetSystemPowerStatus`
- read-only fallback через `powercfg.exe /GETACTIVESCHEME`
- перечисление системных планов через `powercfg.exe /LIST` и friendly name Windows API
- переключение плана через `PowerSetActiveScheme` после preview и подтверждения
- backup предыдущего плана и undo последнего переключения
- правила по источнику питания с явным opt-in автоматизации
- история операций переключения и горячие клавиши окна
- рабочая навигация по обзору, профилям, правилам, истории и настройкам
- локальная история последних 20 проверок
- загрузка, успех, предупреждение и ошибка с повтором
- unit tests, CI workflow и portable packaging

Версия 0.3.0 умеет менять активный план Windows. Ручное действие проходит через preview, backup и историю, а последнюю операцию можно отменить. Приложение не требует прав администратора и не отправляет данные в сеть.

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
.\src\PowerRoute.App\bin\Debug
et8.0-windows\PowerRoute.exe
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

Обычный portable ZIP появится в `artifacts\PowerRoute-0.3.0-win-x64.zip`, self-contained вариант в `artifacts\PowerRoute-0.3.0-win-x64-self-contained.zip`. По умолчанию ZIP использует установленный .NET 8 Desktop Runtime. Для self-contained варианта:

```powershell
.\scripts\package.ps1 -SelfContained
```

Installer source и bootstrapper находятся в `src\PowerRoute.Installer`. Скрипт `scripts\build-installer.ps1` создает self-contained `artifacts\installer\PowerRoute-0.3.0-Setup.exe`.

## Локальные данные

PowerRoute сохраняет состояние в:

```text
%LocalAppData%\Tesselware\PowerRoute\local-state.json
```

Файл содержит тему, настройки подтверждения, правила, до 20 снимков состояния, до 30 операций переключения и последний backup. Запись проходит через временный файл. Для локального QA можно указать `POWERROUTE_DATA_ROOT`, обычный запуск эту переменную не требует.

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
│   ├── PowerRoute.Platform.Windows/
│   └── PowerRoute.Installer/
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

Код платформы использует read-only API для чтения и `PowerSetActiveScheme` для выбранного пользователем плана. Операции записи параметров, Task Scheduler, реестр, сеть и elevation в релиз 0.3.0 не входят.









