# configs

Пользовательские файлы, которыми управляет `manifest.json`.

Текущий курируемый набор собран с этого ПК:

- `windows-terminal/settings.json` → `%LOCALAPPDATA%\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json`
- `flow-launcher/Settings.json` → `%APPDATA%\FlowLauncher\Settings\Settings.json`
- `git/gitconfig` → `%USERPROFILE%\.gitconfig`
- `imageglass/igconfig.json` → `%LOCALAPPDATA%\ImageGlass\igconfig.json`
- `audacity/audacity.cfg` → `%APPDATA%\audacity\audacity.cfg`
- `krita/kritarc` → `%LOCALAPPDATA%\kritarc`

Порядок:

```powershell
winhello configs plan      # что изменится в системе
winhello configs apply     # репозиторий -> система (с резервной копией)
winhello configs backup    # система -> репозиторий
winhello git status
winhello git commit --message "configs: update"
winhello git push
```

## Добавить новый конфиг

В GUI на странице «Конфиги» нажми **«Добавить конфиг»**: выбери файл, задай
идентификатор, путь назначения, стратегию и процессы. WinHello скопирует файл
в `configs/<id>/` и допишет запись в `manifest.json`.

То же самое из CLI:

```powershell
winhello configs add --source "$env:APPDATA\NewApp\config.json" `
  --id newapp-settings --target "%APPDATA%\NewApp\config.json" `
  --strategy jsonMerge --processes "NewApp"
```

После добавления выполни `configs plan`, затем `git commit` / `git push`.

Не кладите сюда пароли, токены и ключи: репозиторий публичный.
