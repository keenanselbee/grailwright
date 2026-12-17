[CmdletBinding()]
param(
    [switch]$ValidateOnly,
    [switch]$PrepareOnly,
    [string]$SteamExecutable = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$taskName = 'Grailwright Launch Tainted Grail'
$gameExecutable = 'G:\Steam\steamapps\common\Tainted Grail FoA\Fall of Avalon.exe'
if (-not (Test-Path -LiteralPath $gameExecutable -PathType Leaf)) {
    throw "The Tainted Grail executable does not exist: $gameExecutable"
}
if ([string]::IsNullOrWhiteSpace($SteamExecutable)) {
    $SteamExecutable = [string](Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamExe
}
if ([string]::IsNullOrWhiteSpace($SteamExecutable) -or
    -not (Test-Path -LiteralPath $SteamExecutable -PathType Leaf)) {
    throw 'The Steam executable could not be found. Install Steam or pass -SteamExecutable with its full path.'
}
$SteamExecutable = [IO.Path]::GetFullPath($SteamExecutable)
$steamDirectory = Split-Path -Parent $SteamExecutable
$identityName = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
# Task Scheduler does not inherit Vortex's Steam App ID environment. Let Steam
# establish the game context while the task retains normal Windows privileges.
$action = New-ScheduledTaskAction -Execute $SteamExecutable -Argument '-applaunch 1466060' -WorkingDirectory $steamDirectory
$principal = New-ScheduledTaskPrincipal -UserId $identityName -LogonType Interactive -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
$taskDefinition = New-ScheduledTask -Action $action -Principal $principal -Settings $settings

if ($ValidateOnly) {
    [pscustomobject]@{
        GameExecutable = $gameExecutable
        SteamExecutable = [string]$action.Execute
        Arguments = [string]$action.Arguments
        WorkingDirectory = [string]$action.WorkingDirectory
        TaskName = $taskName
        TaskUser = $identityName
        RunLevel = [string]$principal.RunLevel
        Ready = $true
    }
    return
}

Register-ScheduledTask -TaskName $taskName -InputObject $taskDefinition -Force | Out-Null
if ($PrepareOnly) {
    Get-ScheduledTask -TaskName $taskName
    return
}

Start-ScheduledTask -TaskName $taskName
