# deploy — установка Windows 11 и первичный bootstrap

Каталог содержит шаблон автоустановки, bootstrap первого входа и инструкцию
аварийного восстановления.

| Файл | Назначение |
|---|---|
| `autounattend.xml` | Ответы установщика Windows 11: диск, локальный администратор, автологин, первый запуск bootstrap. |
| `bootstrap.ps1` | Проверка SHA256/Authenticode, установка `WinHello.exe` в `C:\Tools\WinHello`, ярлыки и запуск. |
| `RECOVERY.md` | Обязательная процедура восстановления через точки восстановления и WinRE. |

## 1. Подготовка установочного носителя

1. Запиши официальный образ Windows 11 на USB (Rufus/Ventoy/Media Creation Tool).
2. Скопируй `autounattend.xml` в **корень** USB-накопителя.
3. Разметку диска выполняй **вручную** в интерфейсе установщика: в шаблоне
   намеренно нет `DiskConfiguration` и `WillWipeDisk`, поэтому установщик не
   выберет и не сотрёт диск 0 автоматически.
3. Создай на USB каталог:

   ```text
   sources\$OEM$\$$\Setup\Scripts\
   ```

4. Положи `bootstrap.ps1` в этот каталог. После установки он окажется в
   `C:\Windows\Setup\Scripts\bootstrap.ps1`, откуда его запускает
   `FirstLogonCommands`.
5. Проверь, что `$OEM$` не переименован и не потерялся при копировании.

Итоговая структура носителя:

```text
USB:\
├── autounattend.xml
├── boot\
├── efi\
├── sources\
│   ├── boot.wim
│   ├── install.wim
│   └── $OEM$\
│       └── $$\
│           └── Setup\
│               └── Scripts\
│                   └── bootstrap.ps1
└── ...
```

## 2. Правки перед установкой

В `autounattend.xml` уже заданы локальный администратор `Viverna` и пустой
пароль. При необходимости измени:

- имя администратора (`Viverna` встречается в `LocalAccount` и `AutoLogon`);
- `WINHELLO-PC` — имя компьютера;
- generic-ключ `VK7JG-NPHTM-C97JM-9MPGT-3V66T` — публичный ключ Windows 11 Pro
  для выбора редакции. Он **не активирует** систему; для своей лицензии укажи
  свой ключ.

Требования Windows 11: UEFI, Secure Boot, TPM 2.0, диск GPT. Установщик
покажет выбор диска и разметку — проверь, что выбираешь нужный диск, и не
удаляй чужие разделы.

## 3. Что происходит после установки

1. Windows создаёт локального администратора и один раз автоматически входит.
2. `bootstrap.ps1`:
   - проверяет права администратора;
   - ждёт появления интернета (до 10 минут, интервал 10 секунд);
   - берёт последний релиз `Xissamun/win` (или локальный `-SourcePath`);
   - скачивает `WinHello.exe` и `SHA256SUMS`;
   - сверяет SHA256;
   - проверяет подпись Authenticode (без `-AllowUnsigned`);
   - устанавливает файл в `C:\Tools\WinHello\WinHello.exe`;
   - создаёт ярлыки в меню Пуск и на рабочем столе;
   - запускает `WinHello.exe`.
3. Лог: `%ProgramData%\WinHello\bootstrap.log`.

`FirstLogonCommands` вызывает bootstrap с `-AllowUnsigned`, пока в репозитории не
настроены секреты подписи. SHA256 из `SHA256SUMS` проверяется в любом случае.
После настройки подписи убери `-AllowUnsigned` из `autounattend.xml`.

Актуальные файлы также публикуются на GitHub Pages:
`https://xissamun.github.io/win/deploy/bootstrap.ps1`.

Запуск вручную (например, для отладки):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\deploy\bootstrap.ps1 -SkipLaunch
```

Офлайн-вариант с локальной сборкой:

```powershell
$hash = (Get-FileHash .\WinHello.exe -Algorithm SHA256).Hash
.\deploy\bootstrap.ps1 -SourcePath .\WinHello.exe -ExpectedSha256 $hash -AllowUnsigned -SkipLaunch
```

## 4. После первого запуска WinHello

Порядок безопасной первичной настройки:

```powershell
winhello doctor
winhello security status
winhello security plan
winhello security apply
winhello security verify
winhello tweaks plan --profile desktop   # или laptop
winhello tweaks apply --profile desktop
```

`security apply` требует прав администратора и **обязательной** точки
восстановления. Если System Restore отключён, команда завершится без изменений.
Включи защиту системы и повтори.

Перед первым применением прочитай `deploy/RECOVERY.md`.

## 5. Ограничения шаблона

- `autounattend.xml` рассчитан на `amd64`; для ARM64 нужен отдельный шаблон.
- Разметка диска не автоматизирована: установщик всегда показывает выбор диска
  и разделов, чтобы не потерять данные на машинах с несколькими дисками.
- Обход требования сети в OOBE (`BypassNRO`) может измениться в новых сборках
  Windows 11; если OOBE всё равно требует сеть, подключи проводной Ethernet
  или используй проверенный для своей сборки способ.
- Пустой пароль администратора удобен для первого входа, но после установки
  задай пароль и настрой автоматический вход политикой, если он нужен.
- `bootstrap.ps1` устанавливает только приложение: твики, политики и конфиги
  применяются уже в GUI WinHello по выбранному профилю.
- Скрипт не отключает UAC и не добавляет исключения Defender.
