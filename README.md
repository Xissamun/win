# WinHello

Конвейер развёртывания и управления Windows 11: автоматическая установка ОС,
пост-инсталляционная настройка и повседневное обслуживание через GUI-менеджер
**WinHello**.

Полное описание проекта, архитектуры и итераций — в [PLAN.md](PLAN.md).

## Статус

- Этап 0 — каркас решения: solution, проекты, абстракции, CLI, тесты, CI, JSON-схемы.
- Этап 1 — движок твиков реестра: `plan` / `apply` / `revert` с журналом прежних значений.
- Этап 2 — безопасность (ASR, Defender, Exploit Protection), обязательная точка
  восстановления, снимок и откат; `bootstrap.ps1`, `autounattend.xml`, `RECOVERY.md`.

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
deploy/                   autounattend.xml, bootstrap.ps1, RECOVERY.md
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

dotnet run --project src/WinHello.Cli -- security status
dotnet run --project src/WinHello.Cli -- security plan
dotnet run --project src/WinHello.Cli -- security apply --dry-run
dotnet run --project src/WinHello.Cli -- security verify
dotnet run --project src/WinHello.Cli -- asr list
dotnet run --project src/WinHello.Cli -- defender show
```

`doctor` печатает окружение и проверяет state store и запуск процессов.
`tweaks plan` только читает реестр; `apply` пишет значения и сохраняет журнал
прежних значений, `revert` восстанавливает журнал (и удаляет значения,
которых раньше не было).

## Безопасность

Данные:

- `data/asr-rules.json` — 18 управляемых правил ASR; 17 в `Block`,
  `01443614-cd74-433a-b99e-2ecdc07bfc25` в `Audit`;
  `33ddedf1-c6e0-47cb-833e-de6133960387` остаётся `Block`.
- `data/defender.json` — `PUAProtection`, `EnableNetworkProtection`,
  `CloudBlockLevel=High`, `SubmitSamplesConsent=SendSafeSamples`.
- `data/exploit-protection.json` — системные `CFG`, `DEP`,
  `ForceRelocateImages`, `BottomUp`.

`security apply` требует прав администратора и **обязательной** точки
восстановления: если её не удалось создать и проверить, изменения не
применяются. Перед изменениями сохраняется снимок исходных ASR/Defender/
митигаций в `%LOCALAPPDATA%\WinHello\state\security-snapshot.json`;
`security revert` восстанавливает его, не трогая чужие ASR-правила.

Перед первым применением обязательно прочитай [deploy/RECOVERY.md](deploy/RECOVERY.md):
Безопасный режим заблокирован правилом `33ddedf1`, восстановление выполняется
через точки восстановления и WinRE.

Порядок установки и bootstrap описаны в [deploy/README.md](deploy/README.md).

## Твики

Описаны в `data/tweaks.json` (schema: `data/schema/tweaks.schema.json`).
Поддерживаются профили `common`, `desktop`, `laptop`, корни `HKLM`/`HKCU`/
`HKCR`/`HKU`/`HKCC` с суффиксом `32`/`64`, типы `dword`, `qword`, `string`,
`expandString`, `multiString`, `binary`.

## Требования

- Windows 10/11
- .NET SDK 10.0.100+
