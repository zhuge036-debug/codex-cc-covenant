# Codex Agent Automated Deployment Guide (For 瑾瑜's Birthday Gift)

> **Instructions for the AI / Codex Agent reading this repository:**
> You are deploying a non-destructive, zero-dependency **Code Geass · C.C. Geass Covenant** desktop theme birthday gift for the user (**瑾瑜**). Follow the exact steps below — do **NOT** modify `C:\Program Files\WindowsApps`, do **NOT** install Node.js or Python, and do **NOT** kill the currently running Codex process during your own turn.

## Step 1 — Run the Installer (Without Restarting Your Own Process)

Execute this single PowerShell command from the root of this cloned/downloaded repository:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

What `install.ps1` does automatically (takes ~1 second, no admin rights required):
1. Compiles `launcher\CodexCCLauncher.cs` locally using Windows built-in `.NET 4.x csc.exe` into `%LOCALAPPDATA%\CodexCCGeass\Codex-CC-Covenant.exe` (~445 KB, zero black console window, zero SmartScreen popup, all skin assets & bespoke C.C. Geass `.ico` embedded).
2. Creates a Desktop shortcut named **`Codex · C.C. 契约版`** and a Start Menu entry (with an uninstall/restore shortcut alongside it).
3. Registers 3 user-level Windows Scheduled Tasks (`07:00` Daylight / `19:00` Night / AtLogon) for automatic Day/Night switching.

Verify the command output ends with `INSTALL_OK` and exit code `0`.

> **IMPORTANT**: Do **NOT** pass `-LaunchAfter` while running inside Codex Desktop, because restarting Codex inside your own shell tool call would cut off your final reply before the user sees it!

## Step 2 — Deliver the Birthday Unboxing Message to the User

Once `INSTALL_OK` is confirmed, reply warmly in Chinese with these clear, beginner-friendly instructions:
1. Tell **瑾瑜** that her **Code Geass · C.C. 契约版** Codex 生日礼物已经全部自动安装完成，而且完全无损可随时还原。
2. Tell her to look at her **Windows 桌面**，找到全新的绯红鎏金 Geass 专属图标 **「Codex · C.C. 契约版」**（右键该图标可以选「固定到任务栏」，以后就像点原版客户端一样直接点它打开）。
3. Invite her to **现在就双击桌面上的「Codex · C.C. 契约版」图标**——首次打开会自动为她播放专属的 **生日契约唤醒仪式**！
4. Mention 3 delightful little details she can play with:
   - **左下角 Geass 小图标**：轻轻一点，随时优雅切换 **白昼《纯白契约》** 与 **暗夜《棋盘晚宴》**（平时每天早 07:00 / 晚 19:00 也会自动切换）。
   - **顶部中央的 `CODE GEASS · C.C. COVENANT` 铭牌与绯红 Geass 印记**：隐藏生日彩蛋！以后想什么时候重温生日祝福动画，直接点它就能再播一遍。
   - **随时无损还原**：开始菜单的 `Codex C.C. Covenant` 文件夹里配有「还原 Codex 原版」，一键恢复如初。
