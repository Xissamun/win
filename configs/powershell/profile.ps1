# WinHello — профиль PowerShell 7.
# Файл управляется manifest.json; правки в системе сохраняются командой
# `winhello configs backup`, затем коммитятся в репозиторий.

Set-StrictMode -Version Latest

$env:EDITOR = 'code'
$env:PAGER = 'less'

Set-Alias ll Get-ChildItem
Set-Alias grep Select-String

function prompt {
    $branch = ''
    if (Get-Command git -ErrorAction SilentlyContinue) {
        $name = git branch --show-current 2>$null
        if ($name) { $branch = " [$name]" }
    }

    $location = $ExecutionContext.SessionState.Path.CurrentLocation
    "$location$branch`nPS> "
}

Import-Module PSReadLine -ErrorAction SilentlyContinue
Set-PSReadLineOption -PredictionSource History -ErrorAction SilentlyContinue
Set-PSReadLineOption -EditMode Windows -ErrorAction SilentlyContinue
