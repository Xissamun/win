# WinHello

Конвейер развёртывания и управления Windows 11: автоматическая установка ОС,
пост-инсталляционная настройка и повседневное обслуживание через GUI-менеджер
**WinHello**.

Полное описание проекта, архитектуры и итераций — в [PLAN.md](PLAN.md).

## Статус

Этап 0 — каркас решения: solution, проекты, абстракции, CLI, тесты, CI,
JSON-схемы данных.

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
```

`doctor` печатает окружение и проверяет state store и запуск процессов.

## Требования

- Windows 10/11
- .NET SDK 10.0.100+
