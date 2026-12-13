# Восстановление после настроек безопасности WinHello

Документ обязателен к прочтению перед первым `winhello security apply`.
Правило `33ddedf1-c6e0-47cb-833e-de6133960387` **блокирует загрузку в Безопасном режиме**,
поэтому аварийное восстановление строится на точках восстановления и WinRE.

## 1. Что делает WinHello до изменений

`security apply`:

1. Проверяет доступность Microsoft Defender.
2. **Обязательно** создаёт точку восстановления и проверяет, что она появилась.
   Если точку создать нельзя, изменения **не применяются**.
3. Сохраняет снимок исходного состояния:
   `%LOCALAPPDATA%\WinHello\state\security-snapshot.json`
   (все ASR-правила, четыре параметра Defender, четыре митигации).
4. Только после этого меняет ASR, Defender и Exploit Protection.
5. Проверяет результат через `Get-MpPreference` и `Get-ProcessMitigation`.

Откат без загрузки Windows не нужен, если точка восстановления создана.
Проверить её наличие можно так:

```powershell
Get-ComputerRestorePoint | Sort-Object CreationTime | Select-Object -Last 3
```

Если System Restore отключён, включи его заранее:

```powershell
Enable-ComputerRestore -Drive 'C:\'
vssadmin resize shadowstorage /for=C: /on=C: /maxsize=10%
```

## 2. Симптомы

- Windows не загружается, зависает или уходит в циклическую перезагрузку.
- Перестали запускаться программы, установщики, portable-EXE, файлы с USB.
- Office-макросы, скрипты или Adobe Reader блокируются без возможности исключения.
- Не работает Безопасный режим (это ожидаемо из-за правила `33ddedf1`).

## 3. Основной путь: точка восстановления через WinRE

1. Войди в среду восстановления:
   - **Shift + Перезагрузка** в меню Пуск, или
   - Параметры → Система → Восстановление → Перезагрузить сейчас, или
   - трижды прерви загрузку кнопкой питания, или
   - загрузись с установочного USB Windows.
2. Выбери: **Поиск и устранение неисправностей → Дополнительные параметры → Восстановление системы**.
3. Выбери точку с описанием `WinHello security baseline ...` или более раннюю.
4. Дождись завершения и загрузи Windows.
5. Проверь состояние:

```powershell
winhello security status
winhello security verify
```

Если снимок WinHello остался, выполни `winhello security revert`, чтобы вернуть
исходные ASR/Defender/митигации, и только затем удаляй снимок вручную.

## 4. Резервный путь: офлайн-реестр из WinRE

Используй, только если точки восстановления нет или она не помогает.
Все команды выполняются в **Командной строке** WinRE. Буква системного диска
может быть не `C:` — проверь через `diskpart` → `list volume`.

### 4.1. Загрузить кусты реестра

```bat
reg load HKLM\WHSOFT C:\Windows\System32\config\SOFTWARE
reg load HKLM\WHSYS C:\Windows\System32\config\SYSTEM
```

### 4.2. Удалить управляемые ASR-правила

Правила лежат в:

```text
HKLM\WHSOFT\Microsoft\Windows Defender\Windows Defender Exploit Guard\ASR\Rules
```

Удали значения с именами GUID из `data/asr-rules.json` (`managedRuleIds`).
Например:

```bat
reg delete "HKLM\WHSOFT\Microsoft\Windows Defender\Windows Defender Exploit Guard\ASR\Rules" /v 9e6c4e1f-7d60-472d-ba1a-a39ef669e4b2 /f
reg delete "HKLM\WHSOFT\Microsoft\Windows Defender\Windows Defender Exploit Guard\ASR\Rules" /v 33ddedf1-c6e0-47cb-833e-de6133960387 /f
```

Остальные GUID из `managedRuleIds` удали так же. Не трогай значения,
которых нет в списке: это чужие ASR-правила.

### 4.3. Сбросить системные митигации

Определи активный набор:

```bat
reg query HKLM\WHSYS\Select /v Current
```

Обычно это `ControlSet001`. Сбрось системные митигации, удалив значения:

```bat
reg delete "HKLM\WHSYS\ControlSet001\Control\Session Manager\Kernel" /v MitigationOptions /f
reg delete "HKLM\WHSYS\ControlSet001\Control\Session Manager\Kernel" /v MitigationAuditOptions /f
```

Это вернёт DEP/CFG/ASLR к значениям по умолчанию. Защита WinHello будет
отключена — примени её заново после успешной загрузки, предварительно
убедившись, что точка восстановления создаётся.

### 4.4. Выгрузить кусты и перезагрузиться

```bat
reg unload HKLM\WHSOFT
reg unload HKLM\WHSYS
wpeutil reboot
```

## 5. Если Windows загружается, но ASR мешает работе

1. Открой **Безопасность Windows → Защита от вирусов и угроз → Управление настройками → Защита от подделки**.
   Если Tamper Protection включён, временно отключи его: иначе Defender отклонит изменения.
2. Выполни откат:

```powershell
winhello security revert
```

3. Если снимок повреждён, удали конкретное правило вручную:

```powershell
Remove-MpPreference -AttackSurfaceReductionRules_Ids '01443614-cd74-433a-b99e-2ecdc07bfc25'
```

4. Для точечного исключения программы используй **Безопасность Windows → Защита от вирусов и угроз →
   Управление настройками → Исключения**. Не отключай правило `9e6c4e1f` (LSASS) и
   `56a863a9` (уязвимые драйверы) без крайней необходимости.

## 6. Проверка целостности после аварии

```powershell
SFC /scannow
DISM /Online /Cleanup-Image /RestoreHealth
```

Если Windows не загружается, те же команды выполняются офлайн из WinRE:

```bat
sfc /scannow /offbootdir=C:\ /offwindir=C:\Windows
DISM /Image:C:\ /Cleanup-Image /RestoreHealth
```

## 7. Профилактика

- Держи `deploy/RECOVERY.md` и установочный USB Windows под рукой.
- Не применяй `security apply` на машине без работающей точки восстановления.
- После крупного обновления Windows проверяй `winhello security verify`: обновление
  может сбросить часть политик.
- Перед изменениями, которые могут заблокировать USB/EXE, проверь сценарий
  восстановления на тестовой машине.
- Не удаляй `security-snapshot.json` вручную, пока не убедился, что откат
  действительно не нужен.
