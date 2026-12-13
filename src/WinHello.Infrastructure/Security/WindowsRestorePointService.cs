using WinHello.Core.Security;

namespace WinHello.Infrastructure.Security;

/// <summary>Creates real Windows restore points and verifies that they appeared.</summary>
public sealed class WindowsRestorePointService : IRestorePointService
{
    private readonly PowerShellExecutor _shell;

    public WindowsRestorePointService(PowerShellExecutor shell)
    {
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
    }

    public async Task<RestorePointStatus> GetStatusAsync(
        CancellationToken cancellationToken = default)
    {
        const string script = """
            $ErrorActionPreference = 'Stop'
            try {
                $points = @(Get-ComputerRestorePoint)
                $last = $points | Sort-Object CreationTime | Select-Object -Last 1
                $lastText = $null
                if ($null -ne $last) { $lastText = [string]$last.CreationTime }
                [pscustomobject]@{
                    Available = $true
                    Count = $points.Count
                    LastCreationTime = $lastText
                    Error = $null
                } | ConvertTo-Json -Compress
            } catch {
                [pscustomobject]@{
                    Available = $false
                    Count = 0
                    LastCreationTime = $null
                    Error = $_.Exception.Message
                } | ConvertTo-Json -Compress
            }
            """;

        var status = await _shell
            .RunJsonAsync<RestorePointStatusDto>(script, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return new RestorePointStatus(
            status.Available,
            status.Count,
            status.LastCreationTime,
            status.Error);
    }

    public async Task<RestorePointInfo> CreateAsync(
        string description,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var quotedDescription = PowerShellExecutor.Quote(description);

        var script = $$"""
            $ErrorActionPreference = 'Stop'
            $key = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'
            $frequency = $null
            try {
                $frequency = (Get-ItemProperty -Path $key -Name SystemRestorePointCreationFrequency -ErrorAction Stop).SystemRestorePointCreationFrequency
            } catch {
                $frequency = $null
            }

            try {
                New-ItemProperty -Path $key -Name SystemRestorePointCreationFrequency -Value 0 -PropertyType DWord -Force | Out-Null
                $before = @(Get-ComputerRestorePoint)
                Checkpoint-Computer -Description {{quotedDescription}} -RestorePointType MODIFY_SETTINGS | Out-Null
                $after = @(Get-ComputerRestorePoint)
                [pscustomobject]@{
                    Created = ($after.Count -gt $before.Count)
                    Description = {{quotedDescription}}
                    Error = $null
                } | ConvertTo-Json -Compress
            } catch {
                [pscustomobject]@{
                    Created = $false
                    Description = {{quotedDescription}}
                    Error = $_.Exception.Message
                } | ConvertTo-Json -Compress
            } finally {
                try {
                    if ($null -eq $frequency) {
                        Remove-ItemProperty -Path $key -Name SystemRestorePointCreationFrequency -ErrorAction SilentlyContinue
                    } else {
                        Set-ItemProperty -Path $key -Name SystemRestorePointCreationFrequency -Value $frequency -ErrorAction SilentlyContinue
                    }
                } catch {
                }
            }
            """;

        var result = await _shell
            .RunJsonAsync<RestorePointInfoDto>(
                script,
                timeout: TimeSpan.FromMinutes(10),
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return new RestorePointInfo(result.Created, result.Description, result.Error);
    }

    private sealed record RestorePointStatusDto(
        bool Available,
        int Count,
        string? LastCreationTime,
        string? Error);

    private sealed record RestorePointInfoDto(
        bool Created,
        string? Description,
        string? Error);
}
