# WinHello

Конвейер развёртывания и управления Windows 11: автоматическая установка ОС,
пост-инсталляционная настройка и повседневное обслуживание через GUI-менеджер
**WinHello**.

Полное описание проекта, архитектуры и итераций — в [PLAN.md](PLAN.md).

## Статус

- Этап 0 — каркас решения: solution, проекты, абстракции, CLI, тесты, CI, JSON-схемы.
- Этап 1 — движок твиков реестра: `plan` / `apply` / `revert` с журналом прежних значений.

## Структура

```
src/
  WinHello.App            WPF-оболочка (MVVM, CommunityToolkit.Mvvm)
  WinHello.Core           доменные модели и абстракции (без привязки к ОС)
  WinHello.Infrastructure пути, логирование, запуск процессов, state store, DI
  WinHello.Cli            headless-раннер для тестов и автоматизации
tests/
  WinHello.Tests          xUnit
data/
  schema/                 JSON-схемы публичных данных
deploy/                   autounattend.xml, bootstrap, $OEM$ (этап 2)
configs/                  личные конфиги (этап 3)
```

## Сборка и тесты

```powershell
dotnet build WinHello.slnx
dotnet test WinHello.slnx
```

## CLI

```powershell
dotnet run --project src/WinHello.Cli -- help
dotnet run --project src/WinHello.Cli -- doctor

dotnet run --project src/WinHello.Cli -- tweaks validate
dotnet run --project src/WinHello.Cli -- tweaks list --profile desktop
dotnet run --project src/WinHello.Cli -- tweaks plan --profile desktop
dotnet run --project src/WinHello.Cli -- tweaks apply --profile desktop --dry-run
dotnet run --project src/WinHello.Cli -- tweaks apply --profile desktop
dotnet run --project src/WinHello.Cli -- tweaks revert
```

`doctor` печатает окружение и проверяет state store и запуск процессов.
`tweaks plan` только читает реестр; `apply` пишет значения и сохраняет журнал
прежних значений, `revert` восстанавливает журнал (и удаляет значения,
которых раньше не было).

## Твики

Описаны в `data/tweaks.json` (schema: `data/schema/tweaks.schema.json`).
Поддерживаются профили `common`, `desktop`, `laptop`, корни `HKLM`/`HKCU`/
`HKCR`/`HKU`/`HKCC` с суффиксом `32`/`64`, типы `dword`, `qword`, `string`,
`expandString`, `multiString`, `binary`.

## Требования

- Windows 10/11
- .NET SDK 10.0.100+
