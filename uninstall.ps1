<#
.SYNOPSIS
  Cleanly uninstall Codex - C.C. Geass Covenant shortcuts, native launcher, and scheduled tasks.
  Never touches OpenAI Codex official binaries.
#>
param(
    [string]$CustomInstallDir = ""
)

$ErrorActionPreference = "SilentlyContinue"

$installDir = if ($CustomInstallDir) { $CustomInstallDir } else { Join-Path $env:LOCALAPPDATA "CodexCCGeass" }
$exePath = Join-Path $installDir "Codex-CC-Covenant.exe"

# 1. If Codex is currently running with CDP skin active, strip injected styles cleanly
if (Test-Path $exePath) {
    Start-Process -FilePath $exePath -ArgumentList "--restore --quiet" -Wait
}

Get-Process -Name "Codex-CC-Covenant" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 250

# 2. Remove scheduled tasks
foreach ($task in @("CodexCCTheme-Daylight", "CodexCCTheme-Night", "CodexCCTheme-AtLogon")) {
    Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
}

# 3. Remove Desktop & Start Menu shortcuts (both current and legacy names)
$desktopDir = [Environment]::GetFolderPath("Desktop")
$shortcutNames = @(
    ("Codex " + [char]0x00B7 + " C.C."),
    ("Codex " + [char]0x00B7 + " C.C. " + [char]0x5951 + [char]0x7EA6 + [char]0x7248)
)
foreach ($name in $shortcutNames) {
    $desktopLnk = Join-Path $desktopDir ($name + ".lnk")
    if (Test-Path $desktopLnk) { Remove-Item $desktopLnk -Force }
}

$startMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "Codex C.C. Covenant"
if (Test-Path $startMenuDir) { Remove-Item $startMenuDir -Recurse -Force }

# 4. Remove local launcher folder (best effort; if run from inside folder, delete remaining files)
if (Test-Path $installDir) {
    Get-ChildItem $installDir -Force | Where-Object { $_.Name -ne "uninstall.ps1" } | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item $installDir -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Output "UNINSTALL_OK"
