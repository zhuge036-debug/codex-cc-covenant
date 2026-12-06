<#
.SYNOPSIS
  Switch Windows App Dark/Light theme and broadcast WM_SETTINGCHANGE so OpenAI Codex Desktop
  (set to Appearance -> System) switches seamlessly between C.C. Daylight Ivory & Night Chessboard.

.EXAMPLE
  .\switch-mode.ps1 -Mode auto
  .\switch-mode.ps1 -Mode light
  .\switch-mode.ps1 -Mode dark -IncludeTaskbar
#>
param(
    [ValidateSet("auto", "light", "dark")]
    [string]$Mode = "auto",

    [int]$DayHour = 7,
    [int]$DayMinute = 0,
    [int]$NightHour = 19,
    [int]$NightMinute = 0,

    [switch]$IncludeTaskbar,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

function Resolve-TargetMode {
    param([string]$Requested)
    if ($Requested -ne "auto") {
        return $Requested
    }
    $now = Get-Date
    $nowMin = $now.Hour * 60 + $now.Minute
    $dayMin = $DayHour * 60 + $DayMinute
    $nightMin = $NightHour * 60 + $NightMinute

    if ($dayMin -lt $nightMin) {
        if ($nowMin -ge $dayMin -and $nowMin -lt $nightMin) { return "light" }
        return "dark"
    } else {
        if ($nowMin -ge $nightMin -and $nowMin -lt $dayMin) { return "dark" }
        return "light"
    }
}

$target = Resolve-TargetMode -Requested $Mode
$value = if ($target -eq "light") { 1 } else { 0 }
$label = if ($target -eq "light") { "DAYLIGHT (Light - C.C. Daylight Ivory)" } else { "NIGHT (Dark - C.C. Night Chessboard)" }

if ($DryRun) {
    Write-Output ("[DryRun] Target mode: " + $label + " (AppsUseLightTheme=" + $value + ")")
    exit 0
}

$regPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"
if (-not (Test-Path $regPath)) {
    New-Item -Path $regPath -Force | Out-Null
}

Set-ItemProperty -Path $regPath -Name "AppsUseLightTheme" -Value $value -Type DWord
if ($IncludeTaskbar) {
    Set-ItemProperty -Path $regPath -Name "SystemUsesLightTheme" -Value $value -Type DWord
}

# Broadcast WM_SETTINGCHANGE ("ImmersiveColorSet") so Electron/Chromium apps (Codex Desktop) update live
$sig = @'
using System;
using System.Runtime.InteropServices;
public static class ThemeBroadcast {
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr SendMessageTimeout(
        IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam,
        uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);
}
'@

if (-not ("ThemeBroadcast" -as [type])) {
    Add-Type -TypeDefinition $sig -ErrorAction Stop
}

$HWND_BROADCAST = [IntPtr]0xffff
$WM_SETTINGCHANGE = 0x001A
$SMTO_ABORTIFHUNG = 0x0002
$result = [UIntPtr]::Zero

[void][ThemeBroadcast]::SendMessageTimeout(
    $HWND_BROADCAST,
    $WM_SETTINGCHANGE,
    [UIntPtr]::Zero,
    "ImmersiveColorSet",
    $SMTO_ABORTIFHUNG,
    3000,
    [ref]$result
)

Write-Output ("[OK] Switched Windows theme to: " + $label)
