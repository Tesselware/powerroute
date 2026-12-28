# Visual QA PowerRoute 0.3.0

Дата проверки: 26.12.2026

## Проверки

| Сценарий | Результат | Наблюдение |
| --- | --- | --- |
| Запуск опубликованного `PowerRoute.exe` | PASS | Окно открылось, accessibility tree доступен |
| Обзор в светлой теме | PASS | Видны активный план, источник, снимок и история |
| Перечисление планов | PASS | Windows integration test прочитал схемы через `powercfg /LIST` и friendly name API |
| Preview переключения | PASS по UI code path | `SwitchPreviewWindow` показывает текущий и целевой план, GUID и backup notice |
| Write API | PASS | Integration test вызвал `PowerSetActiveScheme` для уже активного GUID и перечитал результат |
| Backup и undo | PASS по unit/UI flow | `PowerPlanBackup`, `PowerPlanSwitchRecord` и undo action сохраняются через JSON storage |
| Правила | PASS по UI flow | Создание, пауза, удаление и opt-in автоматизации подключены к storage |
| Hotkeys | PASS по UI code path | `Ctrl+Shift+R`, `Ctrl+Shift+P`, `Ctrl+Shift+H` обрабатываются при включенной настройке |
| История переключений | PASS по UI code path | Отдельный список показывает примененные, отмененные и ошибочные операции |
| Светлая и темная тема | PASS по resource dictionaries | Light и Dark содержат новые ComboBox, CheckBox, preview и history states |
| DPI 100% | PASS | Проверено через `GetDpiForWindow`, 96 DPI, scale 1.00 |
| Portable ZIP | PASS | Обычный и self-contained ZIP содержат `PowerRoute.exe`, LICENSE, PRIVACY.md и release README |
| Installer EXE | PASS | `scripts/build-installer.ps1` создает self-contained `PowerRoute-0.3.0-Setup.exe` с embedded payload |
| Installer smoke start | PASS | PowerRoute-0.3.0-Setup.exe запускался, процесс отвечал и был закрыт без установки |

## Исправления 0.3.0

- убран read-only-only flow для профилей
- добавлены реальные `PowerSetActiveScheme` и список системных планов
- добавлены preview, backup, undo и история write operations
- добавлены правила по AC и Battery
- добавлены настройки подтверждения, автоматизации и hotkeys
- добавлены 5 новых unit/integration тестов, всего 10 тестов
- обновлены architecture, threat model, UX/UI, privacy, release и roadmap документы

## Ограничения проверки

- CUA accessibility tree работает для PowerRoute. Screenshot channel в этой среде иногда отдает другое активное окно, поэтому пиксельный визуальный осмотр цветов и отступов ограничен.
- В одном запуске опубликованного 0.3.0 процесс отвечал, но CUA вернул Accessibility state unavailable. XAML compile check, integration tests и process smoke check прошли.
- Системный масштаб Windows не менялся. Реально измерен текущий scale 100%. Масштабы 125% и 200% не переключались, чтобы не менять настройки пользователя. Для них выполнен статический review layout с `MinWidth=960`, `MinHeight=620` и ScrollViewer на страницах.
- Live keyboard input через CUA может не активировать окно в этой среде. Code path, visible focus styles и accessibility tree проверены отдельно.
- Полное автоматическое правило оценивается при открытии и ручном refresh, без фонового сервиса.

## Команды проверки

```powershell
dotnet clean .\PowerRoute.sln --configuration Release
dotnet build .\PowerRoute.sln --configuration Release
dotnet test .\PowerRoute.sln --configuration Release --no-build
.\scripts\publish.ps1 -Configuration Release -Runtime win-x64
.\scripts\package.ps1 -Configuration Release -Runtime win-x64
.\scripts\package.ps1 -Configuration Release -Runtime win-x64 -SelfContained
.\scripts\build-installer.ps1 -Configuration Release -Runtime win-x64
```

Сборка и тесты завершаются с кодом 0. Installer EXE собирается собственным WPF bootstrapper и не требует Inno Setup.




