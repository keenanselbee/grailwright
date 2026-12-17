$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Test-EncounterHostExecutable.ps1') -Fixture ServantState
