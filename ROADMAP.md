# Roadmap PowerRoute

## 0.3.0, текущий релиз

- [x] WPF shell на .NET 8
- [x] Fluent-inspired светлая и темная тема
- [x] Русская навигация и состояния интерфейса
- [x] Перечисление power schemes и friendly names
- [x] Preview перед ручным переключением
- [x] `PowerSetActiveScheme` write-flow
- [x] Backup и undo последнего переключения
- [x] История снимков и операций
- [x] Правила по AC и Battery с opt-in автоматизации
- [x] Настройки подтверждения, hotkeys и темы
- [x] 10 unit/integration тестов
- [x] Portable ZIP, self-contained ZIP и self-contained installer EXE
- [x] Architecture, UI/UX, threat model, visual QA, LICENSE и privacy note

## 0.4.0, системная интеграция

- [ ] single-instance guard
- [ ] tray menu и запуск вместе с Windows
- [ ] background monitor после пробуждения и смены источника
- [ ] глобальные hotkeys с регистрацией Windows
- [ ] уведомления с причиной автоматического переключения
- [ ] diagnostics bundle с кодами Windows API

## 0.5.0, редактор параметров

- [ ] read-only перечисление AC/DC параметров каждой схемы
- [ ] preview отдельных параметров
- [ ] backup набора параметров
- [ ] undo для изменения параметров
- [ ] signed release review

## После 0.5

- [ ] SQLite для расширенной истории
- [ ] импорт и экспорт профилей с валидацией
- [ ] правила по приложениям
- [ ] резервное копирование и восстановление
- [ ] отдельное решение о синхронизации и приватности
