# Архитектура PowerRoute 0.3.0

## Назначение

PowerRoute управляет активным планом питания Windows 11 и объясняет, почему этот план выбран. Релиз 0.3.0 добавляет реальное перечисление планов, безопасное переключение, backup и undo, правила по источнику питания, локальную историю операций и горячие клавиши окна.

## Стек

- WPF на .NET 8 для Windows 11
- Fluent-inspired ресурсы в `Themes/Light.xaml` и `Themes/Dark.xaml`
- C# domain и application code без внешнего UI-пакета
- JSON в `%LocalAppData%\\Tesselware\\PowerRoute\\local-state.json`
- P/Invoke в `powrprof.dll` и `kernel32.dll`
- `powercfg.exe /LIST` только как read-only fallback для перечисления схем

WinUI 3 отсутствовал в рабочей среде, поэтому WPF остается выбранным desktop-стеком.

## Проекты

```text
src/PowerRoute.Core/
  Models/PowerStateSnapshot.cs
  Models/PowerPlanInfo.cs
  Models/PowerPlanBackup.cs
  Models/PowerPlanSwitchRecord.cs
  Models/PowerRouteRule.cs
  Models/AppSettings.cs
  Storage/LocalDataStore.cs
  Services_IPowerStateReader.cs
  Services_IPowerPlanManager.cs

src/PowerRoute.Platform.Windows/
  WindowsPowerStateReader.cs
  WindowsPowerPlanManager.cs

src/PowerRoute.Installer/
  embedded self-contained payload and per-user setup EXE

src/PowerRoute.App/
  MainWindow.xaml
  MainWindow.xaml.cs
  SwitchPreviewWindow.xaml
  Themes/
```

`Core` содержит модели, storage и интерфейсы. `Platform.Windows` знает о Win32 и `powercfg`. `App` соединяет зависимости, управляет страницами и показывает пользовательские состояния.

## Windows API

### Чтение состояния

- `GetSystemPowerStatus` возвращает источник питания, заряд и оценку оставшегося времени.
- `PowerGetActiveScheme` возвращает GUID активного плана.
- `PowerReadFriendlyName` возвращает friendly name плана.
- `powercfg.exe /GETACTIVESCHEME` используется только при недоступности native friendly name.

### Перечисление планов

`WindowsPowerPlanManager` запускает `powercfg.exe /LIST` с фиксированным аргументом. GUID и имя проходят валидацию регулярным выражением. Friendly name затем уточняется через `PowerReadFriendlyName`. Пользовательский ввод в команду не попадает.

### Запись и восстановление

`PowerSetActiveScheme` применяется только к GUID из перечисленного списка. Перед вызовом UI создает `PowerPlanBackup` с предыдущим GUID и именем.

## Безопасный write-flow

1. Пользователь открывает раздел «Профили».
2. PowerRoute показывает список схем, активную схему и GUID.
3. Пользователь нажимает `Переключить`.
4. Если включена настройка подтверждения, открывается preview с текущим и новым планом.
5. После `Применить план` сохраняется backup текущего плана.
6. Вызывается `PowerSetActiveScheme`.
7. PowerRoute перечитывает активный план и пишет `PowerPlanSwitchRecord`.
8. На карточке обзора появляется `Отменить переключение`.
9. Undo вызывает тот же API для предыдущего GUID, пишет отдельную запись и помечает backup как восстановленный.

Если API вернула ошибку, backup остается без изменения, а история получает запись с `Succeeded=false` и текстом ошибки. Пользователь видит следующий шаг через error banner.

## Правила

`PowerRouteRule` связывает источник `Ac` или `Battery` с конкретным планом. Правила сохраняются локально. Автоматические действия выключены по умолчанию и включаются отдельной настройкой.

Включенное правило проверяется после ручного обновления состояния. Если источник совпал и целевой план отличается от активного, PowerRoute применяет его через тот же backup/history flow. Это исключает отдельный небезопасный путь для автоматизации.

В текущем релизе нет фонового monitor service. Правила оцениваются при открытии и ручном обновлении, поэтому приложение не переключает план в фоне без явного включения автоматизации и активного окна.

## Persistence

`LocalDataState` хранит:

- настройки темы, подтверждения переключений, hotkeys и автоматических правил
- до 20 снимков состояния
- до 30 операций переключения
- правила источника питания
- последний backup для undo

Сохранение идет во временный файл и затем заменяет целевой. Старые JSON-файлы без новых полей загружаются с default-значениями благодаря nullable-safe моделям.

## Горячие клавиши

Горячие клавиши действуют внутри окна PowerRoute:

- `Ctrl+Shift+R` обновляет состояние
- `Ctrl+Shift+P` открывает профили
- `Ctrl+Shift+H` открывает историю

Настройка `Включить горячие клавиши` сохраняется локально. Глобальная регистрация хоткеев и tray-интеграция пока не входят в релиз.

## Ограничения 0.3.0

- API Windows может отказать в переключении, это показывается как ошибка с историей операции.
- Undo хранит только последний backup PowerRoute. Изменение плана другим приложением после переключения может сделать backup устаревшим.
- Редактирование отдельных AC/DC параметров схемы не входит в релиз.
- Правила работают при ручном обновлении и не являются фоновым сервисом.
- Запуск вместе с Windows, tray и single-instance guard остаются отдельными задачами.
- Синхронизация, сеть, telemetry и импорт внешних файлов отсутствуют.



