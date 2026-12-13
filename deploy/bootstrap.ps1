#requires -Version 5.1
<#
.SYNOPSIS
    Zero-touch WinHello bootstrap for the first logon after Windows setup.

.DESCRIPTION
    Downloads the WinHello release asset, verifies SHA256 and Authenticode,
    installs it into C:\Tools\WinHello, creates shortcuts and starts the GUI.

    The script is safe to run again: it replaces the executable only after the
    downloaded file passed every check.

.PARAMETER Repository
    GitHub repository that publishes WinHello releases.

.PARAMETER SourcePath
    Optional local executable for offline installs. The SHA256 is still checked.

.PARAMETER ExpectedSha256
    Optional expected hash. When omitted, the release checksum asset is used.

.PARAMETER AllowUnsigned
    Allows an executable without a valid Authenticode signature. Intended only
    for local development builds; releases must be signed.

.EXAMPLE
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\bootstrap.ps1
#>
[CmdletBinding()]
param(
    [string]$Repository = 'Xissamun/win',
    [string]$AssetName = 'WinHello.exe',
    [string]$InstallDirectory = 'C:\Tools\WinHello',
    [string]$SourcePath,
    [string]$ExpectedSha256,
    [switch]$AllowUnsigned,
    [switch]$SkipLaunch,
    [ValidateRange(30, 86400)][int]$NetworkTimeoutSeconds = 600,
    [ValidateRange(2, 300)][int]$NetworkPollSeconds = 10
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$LogDirectory = Join-Path $env:ProgramData 'WinHello'
$LogPath = Join-Path $LogDirectory 'bootstrap.log'

New-Item -ItemType Directory -Path $LogDirectory -Force | Out-Null

function Write-Log {
    param(
        [Parameter(Mandatory = $true)][string]$Message,
        [ValidateSet('INFO', 'WARN', 'ERROR')][string]$Level = 'INFO'
    )

    $line = '{0} [{1}] {2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Level, $Message
    Add-Content -LiteralPath $LogPath -Value $line -Encoding UTF8
    Write-Host $line
}

function Assert-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Bootstrap requires an elevated PowerShell session.'
    }
}

function Get-LatestRelease {
    $uri = "https://api.github.com/repos/$Repository/releases/latest"
    Write-Log "Запрос последнего релиза: $uri"

    return Invoke-RestMethod -Uri $uri -UseBasicParsing -Headers @{
        'User-Agent' = 'WinHello-Bootstrap'
        'Accept'     = 'application/vnd.github+json'
    }
}

function Wait-ForInternet {
    param(
        [Parameter(Mandatory = $true)][int]$TimeoutSeconds,
        [Parameter(Mandatory = $true)][int]$PollSeconds
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $attempt = 0

    while ($true) {
        $attempt++
        try {
            $response = Invoke-WebRequest -Uri 'https://api.github.com/zen' -UseBasicParsing `
                -TimeoutSec 15 -Headers @{ 'User-Agent' = 'WinHello-Bootstrap' }
            if ($response.StatusCode -eq 200) {
                Write-Log "Интернет доступен (попытка $attempt)."
                return
            }
        }
        catch {
            # Сеть ещё не готова — ждём следующий интервал.
        }

        if ((Get-Date) -ge $deadline) {
            throw "Интернет не появился за $TimeoutSeconds секунд. Проверь кабель, Wi-Fi и прокси."
        }

        Write-Log "Ожидание интернета: попытка $attempt не удалась, повтор через $PollSeconds с." 'WARN'
        Start-Sleep -Seconds $PollSeconds
    }
}

function Get-ReleaseHash {
    param([Parameter(Mandatory = $true)]$Release)

    $candidates = @('SHA256SUMS', 'SHA256SUMS.txt', "$AssetName.sha256")
    $asset = $Release.assets | Where-Object { $candidates -contains $_.name } | Select-Object -First 1
    if ($null -eq $asset) {
        return $null
    }

    $content = (Invoke-WebRequest -Uri $asset.browser_download_url -UseBasicParsing).Content
    foreach ($line in ($content -split "`r?`n")) {
        if ($line -match '^([0-9a-fA-F]{64})\s+\*?(.+)$') {
            $fileName = [IO.Path]::GetFileName($matches[2].Trim())
            if ($fileName -eq $AssetName) {
                return $matches[1].ToLowerInvariant()
            }
        }
    }

    if ($content -match '([0-9a-fA-F]{64})') {
        return $matches[1].ToLowerInvariant()
    }

    return $null
}

function New-Shortcut {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Target,
        [Parameter(Mandatory = $true)][string]$WorkingDirectory
    )

    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($Path)
    $shortcut.TargetPath = $Target
    $shortcut.WorkingDirectory = $WorkingDirectory
    $shortcut.Description = 'WinHello — настройка Windows после установки'
    $shortcut.Save()
}

$temporaryFile = Join-Path $env:TEMP ('WinHello-' + [Guid]::NewGuid().ToString('N') + '.exe')

try {
    Assert-Administrator
    Write-Log 'Старт bootstrap WinHello.'

    $release = $null
    $downloadUrl = $null

    if ($SourcePath) {
        if (-not (Test-Path -LiteralPath $SourcePath -PathType Leaf)) {
            throw "Локальный файл не найден: $SourcePath"
        }

        $sourceFile = (Resolve-Path -LiteralPath $SourcePath).Path
        Write-Log "Используется локальный файл: $sourceFile"
        Copy-Item -LiteralPath $sourceFile -Destination $temporaryFile -Force
    }
    else {
        Write-Log 'Ожидание появления интернета перед загрузкой релиза.'
        Wait-ForInternet -TimeoutSeconds $NetworkTimeoutSeconds -PollSeconds $NetworkPollSeconds

        $release = Get-LatestRelease
        $asset = $release.assets | Where-Object { $_.name -eq $AssetName } | Select-Object -First 1
        if ($null -eq $asset) {
            throw "В релизе '$($release.tag_name)' нет файла '$AssetName'."
        }

        $downloadUrl = $asset.browser_download_url
        Write-Log "Скачивание: $downloadUrl"
        Invoke-WebRequest -Uri $downloadUrl -OutFile $temporaryFile -UseBasicParsing
    }

    $expected = $ExpectedSha256
    if ($expected -and $expected.StartsWith('sha256:')) {
        $expected = $expected.Substring(7)
    }

    if (-not $expected -and $release) {
        $expected = Get-ReleaseHash -Release $release
    }

    if (-not $expected) {
        throw 'Не удалось получить ожидаемый SHA256. Укажи -ExpectedSha256 или опубликуй SHA256SUMS в релизе.'
    }

    $actual = (Get-FileHash -LiteralPath $temporaryFile -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $expected.ToLowerInvariant()) {
        throw "Несовпадение SHA256. Ожидалось $expected, получено $actual."
    }

    Write-Log "SHA256 подтверждён: $actual"

    $signature = Get-AuthenticodeSignature -LiteralPath $temporaryFile
    if ($signature.Status -ne 'Valid') {
        if (-not $AllowUnsigned) {
            throw "Подпись Authenticode недействительна ($($signature.Status)). Используй -AllowUnsigned только для локальных сборок."
        }

        Write-Log "Файл без действительной подписи ($($signature.Status)); разрешено параметром -AllowUnsigned." 'WARN'
    }
    else {
        Write-Log "Authenticode подтверждён: $($signature.SignerCertificate.Subject)"
    }

    New-Item -ItemType Directory -Path $InstallDirectory -Force | Out-Null

    $target = Join-Path $InstallDirectory $AssetName
    $processName = [IO.Path]::GetFileNameWithoutExtension($AssetName)

    Get-Process -Name $processName -ErrorAction SilentlyContinue | ForEach-Object {
        Write-Log "Останавливаю запущенный $($_.ProcessName) (PID $($_.Id))." 'WARN'
        Stop-Process -Id $_.Id -Force
    }

    Copy-Item -LiteralPath $temporaryFile -Destination $target -Force
    Unblock-File -LiteralPath $target
    Write-Log "Установлено: $target"

    $startMenu = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs'
    New-Item -ItemType Directory -Path $startMenu -Force | Out-Null
    New-Shortcut -Path (Join-Path $startMenu 'WinHello.lnk') -Target $target -WorkingDirectory $InstallDirectory

    $desktop = [Environment]::GetFolderPath('Desktop')
    if ($desktop) {
        New-Shortcut -Path (Join-Path $desktop 'WinHello.lnk') -Target $target -WorkingDirectory $InstallDirectory
    }

    Write-Log 'Ярлыки созданы.'

    # Профильные твики, безопасность и конфиги применяются в GUI WinHello.
    if (-not $SkipLaunch) {
        Write-Log 'Запуск WinHello.'
        Start-Process -FilePath $target -WorkingDirectory $InstallDirectory
    }

    Write-Log 'Bootstrap завершён успешно.'
    exit 0
}
catch {
    Write-Log $_.Exception.Message 'ERROR'
    Write-Log ($_.ScriptStackTrace) 'ERROR'
    exit 1
}
finally {
    if (Test-Path -LiteralPath $temporaryFile) {
        Remove-Item -LiteralPath $temporaryFile -Force -ErrorAction SilentlyContinue
    }
}
