# configs

Пользовательские файлы, которыми управляет `manifest.json`.

- `vscode/settings.json` → `%APPDATA%\Code\User\settings.json`
- `windows-terminal/settings.json` → `%LOCALAPPDATA%\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json`
- `powershell/profile.ps1` → `%USERPROFILE%\Documents\PowerShell\Microsoft.PowerShell_profile.ps1`

Порядок:

```powershell
winhello configs plan      # что изменится в системе
winhello configs apply     # репозиторий -> система (с резервной копией)
winhello configs backup    # система -> репозиторий
winhello git status
winhello git commit --message "configs: update"
winhello git push
```

Не кладите сюда пароли, токены и ключи: репозиторий публичный.
