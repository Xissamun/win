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
- Этап 3 — развёртывание: каталоги ПО (winget, GitHub Releases, вручную),
  SHA256-сравнение конфигов, стратегии `overwrite`/`jsonMerge`/`textAppend`,
  резервные копии, git-синхронизация, обслуживание (SFC, DISM, точки
  восстановления) и WPF-интерфейс с журналом выполнения в реальном времени.
- Этап 4 — CI/CD: GitHub Actions собирает автономный single-file `WinHello.exe`
  (`win-x64`, .NET 10), публикует релиз с `SHA256SUMS` и выкладывает статический
  сайт с данными и скриптами на GitHub Pages.
- Этап 5 — данные с текущего ПК: 98 твиков реестра (O&O recommended + WinUtil,
  без буфера обмена), каталог программ с категориями, курируемые конфиги и
  добавление новых конфигов из GUI/CLI; ручная разметка диска в `autounattend.xml`
  и ожидание интернета в `bootstrap.ps1`.

## Структура

```
src/
  WinHello.App            WPF-оболочка (MVVM, CommunityToolkit.Mvvm)
  WinHello.Core           доменные модели и абстракции (без привязки к ОС)
    Deployment/           манифест конфигов, план, применение, бэкап
    Software/             каталоги winget/GitHub/ручной установки
    Git/                  абстракция git-операций
    Maintenance/          точки восстановления, SFC, DISM
  WinHello.Infrastructure пути, логирование, запуск процессов, state store, DI
  WinHello.Cli            headless-раннер для тестов и автоматизации
tests/
  WinHello.Tests          xUnit
data/
  schema/                 JSON-схемы публичных данных
  manifest.json           какие файлы из configs/ куда и как разворачивать
  winget.json             каталог пакетов winget
  github.json             каталог релизов GitHub с SHA256
  manual.json             карточки ручной установки
deploy/                   autounattend.xml, bootstrap.ps1, RECOVERY.md
configs/                  личные конфиги, синхронизируемые через git
site/                     статическая страница GitHub Pages
.github/workflows/        CI, Release (exe) и Pages (статика)
```

## Сборка и тесты

```powershell
dotnet build WinHello.slnx
dotnet test WinHello.slnx
```

Автономная сборка (как в релизе):

```powershell
dotnet publish src/WinHello.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o publish
```

Публичные JSON-файлы из `data/` встроены в сборку. Если рядом с `WinHello.exe`
нет каталога `data/`, приложение распаковывает встроенные данные в
`%LOCALAPPDATA%\WinHello\data`. Поэтому релиз состоит из одного exe.

## Релизы и GitHub Pages

- `.github/workflows/ci.yml` — сборка и тесты на каждый push и pull request.
- `.github/workflows/release.yml` — по тегу `v*` (или вручную) собирает
  self-contained `WinHello.exe`, пишет `SHA256SUMS` и создаёт GitHub Release.
  Если заданы секреты `SIGNING_PFX_BASE64` и `SIGNING_PFX_PASSWORD`, файл
  дополнительно подписывается Authenticode.
- `.github/workflows/pages.yml` — публикует `site/`, `data/` и `deploy/` на
  GitHub Pages: <https://xissamun.github.io/win/>. Перед первым запуском
  включи Pages в Settings → Pages → Source: **GitHub Actions** (GITHUB_TOKEN
  не может создать сайт сам).

Релиз:

```powershell
git tag v0.1.0
git push origin v0.1.0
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

dotnet run --project src/WinHello.Cli -- software validate
dotnet run --project src/WinHello.Cli -- software list --profile desktop
dotnet run --project src/WinHello.Cli -- software installed
dotnet run --project src/WinHello.Cli -- software upgrades
dotnet run --project src/WinHello.Cli -- software install --id Microsoft.PowerShell
dotnet run --project src/WinHello.Cli -- software github
dotnet run --project src/WinHello.Cli -- software manual

dotnet run --project src/WinHello.Cli -- configs validate
dotnet run --project src/WinHello.Cli -- configs plan --profile desktop
dotnet run --project src/WinHello.Cli -- configs apply --profile desktop --dry-run
dotnet run --project src/WinHello.Cli -- configs backup --dry-run
dotnet run --project src/WinHello.Cli -- configs sync --message "configs: sync"

dotnet run --project src/WinHello.Cli -- git status
dotnet run --project src/WinHello.Cli -- maintenance status
dotnet run --project src/WinHello.Cli -- maintenance sfc
dotnet run --project src/WinHello.Cli -- maintenance dism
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

Каталог объединяет рекомендованные настройки O&O ShutUp10 и твики WinUtil,
переписанные нативно в реестр: телеметрия, рекламный идентификатор, журнал
действий, поиск и Cortana, рекомендации меню Пуск, Edge, службы телеметрии
(`Start=4`), Game DVR, интерфейс и питание. Всё, что касается буфера обмена и
истории буфера, намеренно исключено. Служебные твики меняют только параметр
`Start` службы и требуют перезагрузки; удаление пакетов Appx в набор не входит.

## Программы

Три каталога в `data/`:

- `winget.json` — пакеты для `winget install` (id, профили, scope, optional).
- `github.json` — прямые ссылки на релизы GitHub: `repo`, шаблон имени asset,
  тип установщика (`exe`, `msi`, `msix`, `portableZip`) и ожидаемый `sha256`.
  Хеш проверяется после скачивания, при несовпадении файл удаляется.
- `manual.json` — карточки со ссылкой на сайт, где установка выполняется вручную.

Стартовый каталог собран с текущего ПК (44 winget-пакета, 2 GitHub-релиза и
7 карточек) и разбит на категории: разработка, браузеры, аудио/видео, графика,
игры, утилиты, система, сеть, драйверы и среды выполнения. Категория хранится
в поле `category`, GUI группирует по ней списки.

`software install` идёт через `winget install --id ... --accept-*`;
`software upgrades` и `software install --all` обновляют/ставят всё
необязательное по профилю. Артефакты GitHub скачиваются в
`%LOCALAPPDATA%\WinHello\cache\downloads`.

## Конфиги

`data/manifest.json` описывает, какие файлы из `configs/` куда копировать:

- `source` — путь внутри `configs/`; абсолютные пути и `..` запрещены;
- `target` — путь в профиле пользователя (поддерживаются `%APPDATA%`,
  `%LOCALAPPDATA%`, `%USERPROFILE%`, `%DOCUMENTS%`);
- `strategy` — `overwrite`, `jsonMerge` (слияние JSON с сохранением чужих
  ключей) или `textAppend` (идемпотентное дописывание блока);
- `processes` — процессы, которые закрываются перед записью;
- `tags` — профили, для которых действует запись.

`configs plan` сравнивает SHA256 источника и цели. `configs apply` перед
перезаписью существующего файла складывает его копию в
`%LOCALAPPDATA%\WinHello\backups\configs\<timestamp>`. `configs backup`
делает обратное — копирует текущее состояние системы в репозиторий, а
`configs sync` дополнительно выполняет `git add -A`, `git commit` и `git push`.

Курируемый набор сейчас снят с этого ПК: Windows Terminal, Flow Launcher, Git,
ImageGlass, Audacity и Krita. Новые файлы добавляются кнопкой **«Добавить
конфиг»** на странице «Конфиги» или командой:

```powershell
winhello configs add --source "$env:APPDATA\NewApp\config.json" `
  --id newapp --target "%APPDATA%\NewApp\config.json" --strategy jsonMerge
```

Сервис копирует файл в `configs/<id>/` и дописывает запись в `manifest.json`.

## Интерфейс

`WinHello.App` — WPF-оболочка на MVVM (CommunityToolkit.Mvvm) с тёмной темой:
страницы `Обзор`, `Твики`, `Безопасность`, `Программы`, `Конфиги`,
`Обслуживание`, переключатель профиля `Desktop`/`Laptop` в шапке и
встроенная консоль журнала, куда в реальном времени дублируется stdout
PowerShell, winget и git.

Запуск:

```powershell
dotnet run --project src/WinHello.App
```

## Обслуживание

`maintenance status` показывает доступность System Restore и число точек;
`restore` создаёт точку; `sfc` запускает `sfc /scannow`; `dism` —
`DISM /Online /Cleanup-Image /RestoreHealth`. Операции требуют прав
администратора и могут занимать от 10 до 60 минут.

## Требования

- Windows 10/11 x64
- Для разработки: .NET SDK 10.0.100+
- Для запуска релизного `WinHello.exe` установленный .NET не нужен
