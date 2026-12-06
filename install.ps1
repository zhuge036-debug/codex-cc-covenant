<#
.SYNOPSIS
  Zero-dependency Windows installer for Code Geass - C.C. Geass Covenant (Birthday Gift Edition for Jinyu).
  Compiles the native single-file GUI launcher locally via built-in .NET csc.exe (zero SmartScreen warning,
  zero Node.js/Python required), creates Desktop & Start Menu shortcuts with the bespoke C.C. Geass icon,
  and installs 07:00 Daylight / 19:00 Night automatic Windows theme scheduled tasks.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
  powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -LaunchAfter
  powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -SkipAutoSwitch
#>
param(
    [string]$DayTime = "07:00",
    [string]$NightTime = "19:00",
    [switch]$SkipAutoSwitch,
    [switch]$LaunchAfter,
    [switch]$TestInstallDirOnly,
    [string]$CustomInstallDir = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = if ($CustomInstallDir) { $CustomInstallDir } else { Join-Path $env:LOCALAPPDATA "CodexCCGeass" }
New-Item -ItemType Directory -Force -Path $installDir | Out-Null

# Locate built-in .NET Framework 4.x C# compiler (present on every Windows 10/11 PC)
$cscCandidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw "Built-in .NET Framework 4.x compiler (csc.exe) was not found on this PC."
}

# Verify OpenAI Codex Desktop is installed (warning only if not found yet)
$codexPkg = Get-AppxPackage OpenAI.Codex -ErrorAction SilentlyContinue | Sort-Object Version -Descending | Select-Object -First 1
if ($codexPkg) {
    Write-Output ("[OK] Found OpenAI Codex Desktop v" + $codexPkg.Version)
} else {
    Write-Output "[WARN] OpenAI.Codex AppX package not detected yet; launcher will still be installed."
}

$exePath = Join-Path $installDir "Codex-CC-Covenant.exe"
$iconTarget = Join-Path $installDir "cc-geass-app-icon.ico"
$switchTarget = Join-Path $installDir "switch-mode.ps1"
$uninstallTarget = Join-Path $installDir "uninstall.ps1"

# Stop any running launcher/taskbar-guard instance so exe/ico overwrite never fails
Get-Process -Name "Codex-CC-Covenant" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 250

Copy-Item (Join-Path $repoRoot "assets\cc-geass-app-icon.ico") $iconTarget -Force
Copy-Item (Join-Path $repoRoot "auto-switch\switch-mode.ps1") $switchTarget -Force
Copy-Item (Join-Path $repoRoot "uninstall.ps1") $uninstallTarget -Force

if ($DayTime -notmatch '^\d{1,2}:\d{2}$' -or $NightTime -notmatch '^\d{1,2}:\d{2}$') {
    throw "DayTime and NightTime must be HH:mm (e.g. 07:00 and 19:00)."
}
$scheduleTarget = Join-Path $installDir "theme-schedule.json"
$scheduleJson = '{"autoOnLaunch":true,"dayTime":"' + $DayTime + '","nightTime":"' + $NightTime + '"}' + "`n"
[System.IO.File]::WriteAllText($scheduleTarget, $scheduleJson, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("[OK] Wrote launch auto-theme schedule : " + $scheduleTarget + " (" + $DayTime + " Daylight / " + $NightTime + " Night)")

# Compile standalone zero-dependency WinExe launcher locally on this PC
$compileArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/utf8output",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Net.Http.dll",
    "/r:System.Web.Extensions.dll",
    "/r:System.Windows.Forms.dll",
    ("/win32icon:" + $iconTarget),
    ("/resource:" + (Join-Path $repoRoot "skin\codex.css") + ",codex.css"),
    ("/resource:" + (Join-Path $repoRoot "launcher\payload.js") + ",payload.js"),
    ("/resource:" + (Join-Path $repoRoot "assets\cc-daylight-ivory-fast.webp") + ",cc-daylight-ivory-fast.webp"),
    ("/resource:" + (Join-Path $repoRoot "assets\cc-night-chessboard-fast.webp") + ",cc-night-chessboard-fast.webp"),
    ("/resource:" + (Join-Path $repoRoot "assets\geass-sigil-gold.png") + ",geass-sigil-gold.png"),
    ("/resource:" + (Join-Path $repoRoot "assets\geass-sigil-crimson.png") + ",geass-sigil-crimson.png"),
    ("/resource:" + $iconTarget + ",cc-geass-app-icon.ico"),
    ("/out:" + $exePath),
    (Join-Path $repoRoot "launcher\CodexCCLauncher.cs")
)

$compileOut = & $csc @compileArgs 2>&1
if ($LASTEXITCODE -ne 0) {
    throw ("Failed to compile Codex-CC-Covenant.exe: " + ($compileOut -join "`n"))
}
$sizeKb = [math]::Round((Get-Item $exePath).Length / 1KB, 1)
Write-Output ("[OK] Built native launcher: " + $exePath + " (" + $sizeKb + " KB)")

if (-not $TestInstallDirOnly) {
    # Pure-ASCII constructed shortcut display name: "Codex · C.C."
    $shortcutBase = "Codex " + [char]0x00B7 + " C.C."
    $legacyBase = "Codex " + [char]0x00B7 + " C.C. " + [char]0x5951 + [char]0x7EA6 + [char]0x7248
    $shortcutDesc = "Code Geass - C.C. Geass Covenant Edition for OpenAI Codex Desktop"

    $desktopDir = [Environment]::GetFolderPath("Desktop")
    $startMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "Codex C.C. Covenant"
    New-Item -ItemType Directory -Force -Path $startMenuDir | Out-Null

    # Clean up legacy shortcut name if present from an earlier install
    foreach ($oldLnk in @((Join-Path $desktopDir ($legacyBase + ".lnk")), (Join-Path $startMenuDir ($legacyBase + ".lnk")))) {
        if (Test-Path $oldLnk) { Remove-Item $oldLnk -Force -ErrorAction SilentlyContinue }
    }

    $wsh = New-Object -ComObject WScript.Shell

    $desktopLnk = Join-Path $desktopDir ($shortcutBase + ".lnk")
    $sc1 = $wsh.CreateShortcut($desktopLnk)
    $sc1.TargetPath = $exePath
    $sc1.WorkingDirectory = $installDir
    $sc1.IconLocation = $iconTarget + ",0"
    $sc1.Description = $shortcutDesc
    $sc1.Save()

    $startLnk = Join-Path $startMenuDir ($shortcutBase + ".lnk")
    $sc2 = $wsh.CreateShortcut($startLnk)
    $sc2.TargetPath = $exePath
    $sc2.WorkingDirectory = $installDir
    $sc2.IconLocation = $iconTarget + ",0"
    $sc2.Description = $shortcutDesc
    $sc2.Save()

    foreach ($comObj in @($sc1, $sc2)) {
        if ($null -ne $comObj) {
            try { [void][System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($comObj) } catch {}
        }
    }

    if (-not ("CodexShortcutAumid" -as [type])) {
        Add-Type -Language CSharp -TypeDefinition @"
using System;
using System.Runtime.InteropServices;

public static class CodexShortcutAumid
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(2)] public ushort wReserved1;
        [FieldOffset(4)] public ushort wReserved2;
        [FieldOffset(6)] public ushort wReserved3;
        [FieldOffset(8)] public IntPtr ptrVal;
    }

    [ComImport]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPersistFile
    {
        [PreserveSig] int GetClassID(out Guid pClassID);
        [PreserveSig] int IsDirty();
        [PreserveSig] int Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        [PreserveSig] int Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
        [PreserveSig] int SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
        [PreserveSig] int GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint cProps);
        [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT pv);
        [PreserveSig] int Commit();
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PROPVARIANT pvar);

    public static void Stamp(string lnkPath, string appId)
    {
        Type shellLinkType = Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"));
        object shellLink = Activator.CreateInstance(shellLinkType);
        PROPVARIANT pv = new PROPVARIANT();
        try
        {
            IPersistFile pf = (IPersistFile)shellLink;
            Marshal.ThrowExceptionForHR(pf.Load(lnkPath, 2));
            IPropertyStore store = (IPropertyStore)shellLink;
            PROPERTYKEY key = new PROPERTYKEY();
            key.fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
            key.pid = 5;
            pv.vt = 31;
            pv.ptrVal = Marshal.StringToCoTaskMemUni(appId);
            Marshal.ThrowExceptionForHR(store.SetValue(ref key, ref pv));
            Marshal.ThrowExceptionForHR(store.Commit());
            Marshal.ThrowExceptionForHR(pf.Save(lnkPath, true));
        }
        finally
        {
            PropVariantClear(ref pv);
            if (shellLink != null) Marshal.FinalReleaseComObject(shellLink);
        }
    }
}
"@
    }
    [CodexShortcutAumid]::Stamp($desktopLnk, "CodexCCGeass.Covenant.Desktop")
    [CodexShortcutAumid]::Stamp($startLnk, "CodexCCGeass.Covenant.Desktop")

    # Also add an uninstall shortcut inside the Start Menu folder: "还原 Codex 原版"
    $uninstBase = [string]([char]0x8FD8) + [char]0x539F + " Codex " + [char]0x539F + [char]0x7248
    $uninstLnk = Join-Path $startMenuDir ($uninstBase + ".lnk")
    $sc3 = $wsh.CreateShortcut($uninstLnk)
    $sc3.TargetPath = "powershell.exe"
    $sc3.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$uninstallTarget`""
    $sc3.WorkingDirectory = $installDir
    $sc3.Description = "Uninstall C.C. Geass Covenant shortcuts and scheduled tasks"
    $sc3.Save()
    foreach ($comObj in @($sc3, $wsh)) {
        if ($null -ne $comObj) {
            try { [void][System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($comObj) } catch {}
        }
    }

    Write-Output ("[OK] Created Desktop shortcut   : " + $desktopLnk)
    Write-Output ("[OK] Created Start Menu shortcut: " + $startLnk)

    if (-not $SkipAutoSwitch) {
        if ($DayTime -notmatch '^\d{1,2}:\d{2}$' -or $NightTime -notmatch '^\d{1,2}:\d{2}$') {
            throw "DayTime and NightTime must be HH:mm (e.g. 07:00 and 19:00)."
        }
        $dayParts = $DayTime.Split(':')
        $nightParts = $NightTime.Split(':')
        $dayH = [int]$dayParts[0]; $dayM = [int]$dayParts[1]
        $nightH = [int]$nightParts[0]; $nightM = [int]$nightParts[1]

        $commonSettings = New-ScheduledTaskSettingsSet `
            -AllowStartIfOnBatteries `
            -DontStopIfGoingOnBatteries `
            -StartWhenAvailable `
            -ExecutionTimeLimit (New-TimeSpan -Minutes 2)

        $baseArgs = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$switchTarget`""
        $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Limited

        Register-ScheduledTask -TaskName "CodexCCTheme-Daylight" `
            -Action (New-ScheduledTaskAction -Execute "powershell.exe" -Argument "$baseArgs -Mode light") `
            -Trigger (New-ScheduledTaskTrigger -Daily -At $DayTime) `
            -Settings $commonSettings -Principal $principal `
            -Description "Switch Codex C.C. theme to Daylight Mode at $DayTime" -Force | Out-Null

        Register-ScheduledTask -TaskName "CodexCCTheme-Night" `
            -Action (New-ScheduledTaskAction -Execute "powershell.exe" -Argument "$baseArgs -Mode dark") `
            -Trigger (New-ScheduledTaskTrigger -Daily -At $NightTime) `
            -Settings $commonSettings -Principal $principal `
            -Description "Switch Codex C.C. theme to Night Mode at $NightTime" -Force | Out-Null

        Register-ScheduledTask -TaskName "CodexCCTheme-AtLogon" `
            -Action (New-ScheduledTaskAction -Execute "powershell.exe" -Argument "$baseArgs -Mode auto -DayHour $dayH -DayMinute $dayM -NightHour $nightH -NightMinute $nightM") `
            -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME) `
            -Settings $commonSettings -Principal $principal `
            -Description "Sync Codex C.C. Day/Night theme on Windows logon" -Force | Out-Null

        & $switchTarget -Mode auto -DayHour $dayH -DayMinute $dayM -NightHour $nightH -NightMinute $nightM | Out-Null
        Write-Output ("[OK] Installed auto Day/Night schedule (" + $DayTime + " Daylight / " + $NightTime + " Night)")
    }
}

if ($LaunchAfter) {
    Start-Process -FilePath $exePath -ArgumentList "--birthday"
    Write-Output "[OK] Launched Codex C.C. Covenant Birthday Ceremony!"
}

Write-Output "INSTALL_OK"
