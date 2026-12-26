# Visual QA PowerRoute 0.1.0

Дата проверки: 26.12.2026

## Реально выполненные проверки

| Сценарий | Результат | Наблюдение |
| --- | --- | --- |
| Запуск опубликованного `PowerRoute.exe` | PASS | Окно открылось, процесс отвечал, accessibility tree доступен |
| Основной экран в светлой теме | PASS | Видны активный план `Ultimate Performance`, источник `От сети`, время снимка, история и статус `Состояние обновлено безопасно` |
| Read-only граница | PASS | В окне явно показаны `Только чтение` и `Без изменения системных настроек` |
| Локальная история | PASS | После запуска в списке появились новые снимки состояния |
| Тёмная тема при QA-пути данных | PASS с ограничением | Приложение запустилось с `POWERROUTE_DATA_ROOT` и `Theme=Dark`, UI tree остался целым |
| Версия в интерфейсе | PASS | Боковая панель показывает `Release 0.1.0` |
| Пустые и ограниченные разделы | PASS по исходнику и UI tree | Правила показывают `Активных правил нет`, профили объясняют текущий read-only режим, roadmap-тексты удалены |
| DPI 100% | PASS | `GetDpiForWindow` вернул 96 DPI, scale 1.00 |
| Portable ZIP | PASS | `PowerRoute-0.1.0-win-x64.zip` создан через `scripts/package.ps1` |
| Self-contained ZIP | PASS | ZIP создан с `scripts/package.ps1 -SelfContained` |
| Installer source | PASS | `installer/PowerRoute.iss` проверен, `ISCC.exe` отсутствует |

## Что было исправлено

- заменён текст о будущем появлении профилей на описание текущего read-only доступа
- заменён placeholder правила на явное пустое состояние `Активных правил нет`
- версия в боковой панели изменена на `Release 0.1.0`
- имя публикуемого файла изменено на `PowerRoute.exe`
- добавлен безопасный QA-путь данных через `POWERROUTE_DATA_ROOT`
- добавлены release scripts, installer source, license и privacy note

## Ограничения проверки

- CUA accessibility tree работает для PowerRoute. Снимок экрана CUA в этой среде отдаёт другое активное окно QuickActions, поэтому пиксельный визуальный осмотр цветов и отступов по скриншоту недоступен.
- Системный масштаб Windows не менялся. Реально измерен текущий scale 100% через `GetDpiForWindow`. Масштабы 125% и 200% не переключались, чтобы не менять настройки пользователя. Для них выполнен статический review layout: окно имеет `MinWidth=960`, `MinHeight=620`, а все содержательные страницы находятся в `ScrollViewer`.
- Полную live-клавиатурную последовательность через CUA завершить не удалось, потому что инструмент не активировал окно для input actions. Accessibility tree показывает все nav buttons, refresh button, theme buttons и системный focusable title bar. В стилях присутствует видимый focus border.
- Ошибку Windows Power API в живом окне не моделировал. Error banner, retry action и loading state проверены по XAML и code path, сборка проходит без warnings.

## Команды проверки

```powershell
dotnet build .\PowerRoute.sln --configuration Release
dotnet test .\PowerRoute.sln --configuration Release --no-build
.\scripts\publish.ps1 -Configuration Release -Runtime win-x64
.\scripts\package.ps1 -Configuration Release -Runtime win-x64
.\scripts\package.ps1 -Configuration Release -Runtime win-x64 -SelfContained
.\scripts\build-installer.ps1 -Configuration Release -Runtime win-x64
```

Сборка и тесты завершились с кодом 0. Inno Setup compiler не найден, поэтому installer оставлен исходником `.iss`, а portable ZIP создан.

