// Code Geass · C.C. Geass Covenant — Zero-Dependency Native Windows GUI Launcher
// Target: Windows 10/11 built-in .NET Framework 4.x (C# 5.0 syntax for universal csc.exe compatibility)
// Zero Node.js, zero Python, zero black console window, 100% proxy-immune loopback CDP (127.0.0.1:9335).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.WebSockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace CodexCCGeass
{
    [ComImport]
    [Guid("2e941141-7f97-4756-ba1d-9decde894a3d")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IApplicationActivationManager
    {
        void ActivateApplication(
            [In, MarshalAs(UnmanagedType.LPWStr)] string appUserModelId,
            [In, MarshalAs(UnmanagedType.LPWStr)] string arguments,
            [In] uint options,
            out uint processId);
    }

    internal static class NativeWin32
    {
        public const int SW_RESTORE = 9;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private static readonly Guid CLSID_ApplicationActivationManager = new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C");

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static string GetProcessImagePath(Process p)
        {
            if (p == null) return null;
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, p.Id);
                if (hProc != IntPtr.Zero)
                {
                    StringBuilder sb = new StringBuilder(1024);
                    int capacity = sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref capacity) && capacity > 0)
                    {
                        return sb.ToString();
                    }
                }
            }
            catch { }
            finally
            {
                if (hProc != IntPtr.Zero)
                {
                    try { CloseHandle(hProc); } catch { }
                }
            }

            try
            {
                return p.MainModule != null ? p.MainModule.FileName : null;
            }
            catch
            {
                return null;
            }
        }

        public static bool IsCodexShellPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string lower = path.ToLowerInvariant().Replace('/', '\\');
            if (lower.IndexOf("\\openai.codex", StringComparison.Ordinal) < 0)
            {
                // Non-Store Electron fallback installs under %LOCALAPPDATA%\Programs\*Codex*
                if (lower.IndexOf("\\openai\\codex\\codex.exe", StringComparison.Ordinal) >= 0 ||
                    lower.EndsWith("\\codex\\codex.exe", StringComparison.Ordinal))
                {
                    return lower.IndexOf("\\resources\\codex.exe", StringComparison.Ordinal) < 0;
                }
                return false;
            }
            if (lower.EndsWith("\\app\\resources\\codex.exe", StringComparison.Ordinal)) return false;
            return lower.EndsWith("\\app\\chatgpt.exe", StringComparison.Ordinal) ||
                   lower.EndsWith("\\app\\codex.exe", StringComparison.Ordinal);
        }

        public static bool IsCodexShellProcess(Process p)
        {
            return IsCodexShellPath(GetProcessImagePath(p));
        }

        public static List<Process> FindRunningCodexShellProcesses()
        {
            List<Process> matched = new List<Process>();
            string[] names = new string[] { "ChatGPT", "Codex" };
            for (int n = 0; n < names.Length; n++)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(names[n]);
                    for (int i = 0; i < procs.Length; i++)
                    {
                        if (IsCodexShellProcess(procs[i]))
                        {
                            matched.Add(procs[i]);
                        }
                    }
                }
                catch { }
            }
            return matched;
        }

        public static uint ActivateStoreApplication(string packageFamilyName, string arguments)
        {
            if (string.IsNullOrEmpty(packageFamilyName))
            {
                throw new InvalidOperationException("Missing PackageFamilyName for Store activation.");
            }
            Type aamType = Type.GetTypeFromCLSID(CLSID_ApplicationActivationManager);
            if (aamType == null)
            {
                throw new InvalidOperationException("ApplicationActivationManager COM type is unavailable.");
            }
            IApplicationActivationManager mgr = (IApplicationActivationManager)Activator.CreateInstance(aamType);
            uint pid;
            mgr.ActivateApplication(packageFamilyName + "!App", arguments ?? "", 0, out pid);
            return pid;
        }

        public static void BringCodexToFront()
        {
            try
            {
                List<Process> shells = FindRunningCodexShellProcesses();
                for (int i = 0; i < shells.Count; i++)
                {
                    IntPtr h = shells[i].MainWindowHandle;
                    if (h != IntPtr.Zero)
                    {
                        if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
                        SetForegroundWindow(h);
                        return;
                    }
                }

                string[] names = new string[] { "Codex", "ChatGPT" };
                for (int n = 0; n < names.Length; n++)
                {
                    Process[] procs = Process.GetProcessesByName(names[n]);
                    for (int i = 0; i < procs.Length; i++)
                    {
                        IntPtr h = procs[i].MainWindowHandle;
                        if (h != IntPtr.Zero)
                        {
                            if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
                            SetForegroundWindow(h);
                            return;
                        }
                    }
                }
            }
            catch { }
        }
    }

    internal sealed class CodexInstallInfo
    {
        public string ExePath;
        public string PackageFamilyName;
    }

    internal sealed class CdpClient : IDisposable
    {
        private readonly ClientWebSocket _ws;
        private readonly JavaScriptSerializer _json;
        private int _nextId;

        public CdpClient()
        {
            _ws = new ClientWebSocket();
            _ws.Options.Proxy = null; // Bypass Clash / v2ray / system HTTP proxy for local loopback!
            _json = new JavaScriptSerializer();
            _json.MaxJsonLength = 16 * 1024 * 1024;
            _nextId = 1;
        }

        public async Task ConnectAsync(string wsUrl, CancellationToken ct)
        {
            await _ws.ConnectAsync(new Uri(wsUrl), ct);
        }

        public async Task<Dictionary<string, object>> SendAsync(string method, Dictionary<string, object> parameters, CancellationToken ct)
        {
            int id = _nextId++;
            Dictionary<string, object> req = new Dictionary<string, object>();
            req["id"] = id;
            req["method"] = method;
            req["params"] = parameters ?? new Dictionary<string, object>();

            string payload = _json.Serialize(req);
            byte[] sendBytes = Encoding.UTF8.GetBytes(payload);
            await _ws.SendAsync(new ArraySegment<byte>(sendBytes), WebSocketMessageType.Text, true, ct);

            byte[] chunk = new byte[65536];
            while (true)
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await _ws.ReceiveAsync(new ArraySegment<byte>(chunk), ct);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            throw new IOException("CDP WebSocket closed unexpectedly.");
                        }
                        ms.Write(chunk, 0, result.Count);
                    } while (!result.EndOfMessage);

                    string msgStr = Encoding.UTF8.GetString(ms.ToArray());
                    Dictionary<string, object> msg = _json.Deserialize<Dictionary<string, object>>(msgStr);
                    if (msg != null && msg.ContainsKey("id"))
                    {
                        int msgId = Convert.ToInt32(msg["id"]);
                        if (msgId == id)
                        {
                            if (msg.ContainsKey("error") && msg["error"] != null)
                            {
                                throw new Exception("CDP error on " + method + ": " + _json.Serialize(msg["error"]));
                            }
                            if (msg.ContainsKey("result") && msg["result"] is Dictionary<string, object>)
                            {
                                return (Dictionary<string, object>)msg["result"];
                            }
                            return new Dictionary<string, object>();
                        }
                    }
                }
            }
        }

        public async Task<object> EvalValueAsync(string expression, CancellationToken ct)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["expression"] = expression;
            p["returnByValue"] = true;
            p["awaitPromise"] = true;
            Dictionary<string, object> res = await SendAsync("Runtime.evaluate", p, ct);
            if (res.ContainsKey("exceptionDetails") && res["exceptionDetails"] != null)
            {
                throw new Exception("JS exception: " + _json.Serialize(res["exceptionDetails"]));
            }
            if (res.ContainsKey("result") && res["result"] is Dictionary<string, object>)
            {
                Dictionary<string, object> r = (Dictionary<string, object>)res["result"];
                if (r.ContainsKey("value")) return r["value"];
            }
            return null;
        }

        public async Task<string> EvalObjectIdAsync(string expression, CancellationToken ct)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["expression"] = expression;
            p["returnByValue"] = false;
            Dictionary<string, object> res = await SendAsync("Runtime.evaluate", p, ct);
            if (res.ContainsKey("result") && res["result"] is Dictionary<string, object>)
            {
                Dictionary<string, object> r = (Dictionary<string, object>)res["result"];
                if (r.ContainsKey("value") && "ALREADY".Equals(r["value"])) return "ALREADY";
                if (r.ContainsKey("objectId") && r["objectId"] != null) return r["objectId"].ToString();
            }
            return null;
        }

        public void Dispose()
        {
            try
            {
                if (_ws.State == WebSocketState.Open)
                {
                    _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).Wait(300);
                }
            }
            catch { }
            try { _ws.Dispose(); } catch { }
        }
    }

    internal static class Program
    {
        private const int DefaultPort = 9335;

        [STAThread]
        private static int Main(string[] args)
        {
            bool restoreMode = false;
            bool forceIntro = false;
            bool forceBirthday = false;
            bool noIntro = false;
            bool noLaunch = false;
            bool quiet = false;
            int port = DefaultPort;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "--restore" || a == "restore") restoreMode = true;
                else if (a == "--intro") forceIntro = true;
                else if (a == "--birthday") { forceIntro = true; forceBirthday = true; }
                else if (a == "--no-intro") noIntro = true;
                else if (a == "--no-launch") noLaunch = true;
                else if (a == "--quiet") quiet = true;
                else if (a == "--port" && i + 1 < args.Length)
                {
                    int parsed;
                    if (int.TryParse(args[++i], out parsed) && parsed > 0) port = parsed;
                }
            }

            try
            {
                RunAsync(port, restoreMode, forceIntro, forceBirthday, noIntro, noLaunch).GetAwaiter().GetResult();
                return 0;
            }
            catch (Exception ex)
            {
                if (!quiet)
                {
                    string hint = (ex is FileNotFoundException)
                        ? "\n\n请确认电脑已安装 OpenAI Codex 桌面客户端。"
                        : "\n\n如果 Codex 正在后台更新或刚启动，请稍候几秒再试一次。";
                    MessageBox.Show(
                        "启动 Codex · C.C. 时遇到一点小状况：\n\n" + ex.Message + hint,
                        "Code Geass · C.C. Covenant",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                }
                return 1;
            }
        }

        private static HttpClient CreateLoopbackHttpClient()
        {
            HttpClientHandler handler = new HttpClientHandler();
            handler.UseProxy = false;
            handler.Proxy = null;
            HttpClient client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(3);
            return client;
        }

        private static string ReadEmbeddedText(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null) throw new FileNotFoundException("Missing embedded resource: " + resourceName);
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        private static string ReadEmbeddedBase64(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null) throw new FileNotFoundException("Missing embedded resource: " + resourceName);
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        private static string BuildAssetsCss()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(":root {");
            sb.Append("  --codedrobe-image-daylight: url(\"data:image/webp;base64,");
            sb.Append(ReadEmbeddedBase64("cc-daylight-ivory-fast.webp"));
            sb.AppendLine("\");");
            sb.Append("  --codedrobe-image-night: url(\"data:image/webp;base64,");
            sb.Append(ReadEmbeddedBase64("cc-night-chessboard-fast.webp"));
            sb.AppendLine("\");");
            sb.Append("  --codedrobe-image-geass-gold: url(\"data:image/png;base64,");
            sb.Append(ReadEmbeddedBase64("geass-sigil-gold.png"));
            sb.AppendLine("\");");
            sb.Append("  --codedrobe-image-geass-crimson: url(\"data:image/png;base64,");
            sb.Append(ReadEmbeddedBase64("geass-sigil-crimson.png"));
            sb.AppendLine("\");");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string PickCodexExeInPackageRoot(string loc)
        {
            if (string.IsNullOrEmpty(loc)) return null;

            // Codex v26.1201+ (Owl Shell) runs app\ChatGPT.exe; app\Codex.exe is a ~20 KB updater trampoline!
            string chatGptExe = Path.Combine(loc, "app", "ChatGPT.exe");
            if (File.Exists(chatGptExe)) return chatGptExe;

            string appCodexExe = Path.Combine(loc, "app", "Codex.exe");
            if (File.Exists(appCodexExe))
            {
                try
                {
                    if (new FileInfo(appCodexExe).Length > 200 * 1024) return appCodexExe;
                }
                catch { }
            }

            string rootCodexExe = Path.Combine(loc, "Codex.exe");
            if (File.Exists(rootCodexExe))
            {
                try
                {
                    if (new FileInfo(rootCodexExe).Length > 200 * 1024) return rootCodexExe;
                }
                catch { }
            }

            return null;
        }

        private static CodexInstallInfo ResolveCodexInstall()
        {
            CodexInstallInfo info = new CodexInstallInfo();

            // Method 1: Ask Windows AppX package manager for the latest OpenAI.Codex package
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"$p = Get-AppxPackage OpenAI.Codex | Sort-Object Version -Descending | Select-Object -First 1; if ($p) { Write-Output ($p.InstallLocation + '|' + $p.PackageFamilyName) }\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string raw = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);
                    if (!string.IsNullOrEmpty(raw))
                    {
                        string[] parts = raw.Split('|');
                        string loc = parts.Length > 0 ? parts[0].Trim() : "";
                        string pfn = parts.Length > 1 ? parts[1].Trim() : "";
                        if (!string.IsNullOrEmpty(pfn)) info.PackageFamilyName = pfn;
                        string found = PickCodexExeInPackageRoot(loc);
                        if (!string.IsNullOrEmpty(found))
                        {
                            info.ExePath = found;
                            return info;
                        }
                    }
                }
            }
            catch { }

            // Method 2: Check running OpenAI.Codex shell process path (ChatGPT.exe / Codex.exe)
            try
            {
                List<Process> running = NativeWin32.FindRunningCodexShellProcesses();
                for (int i = 0; i < running.Count; i++)
                {
                    string fn = NativeWin32.GetProcessImagePath(running[i]);
                    if (!string.IsNullOrEmpty(fn) && File.Exists(fn))
                    {
                        info.ExePath = fn;
                        return info;
                    }
                }
            }
            catch { }

            // Method 3: Check non-Store standalone install paths
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string[] fallbacks = new string[]
                {
                    Path.Combine(localApp, "Programs", "OpenAI", "Codex", "Codex.exe"),
                    Path.Combine(localApp, "Programs", "Codex", "Codex.exe")
                };
                for (int i = 0; i < fallbacks.Length; i++)
                {
                    if (File.Exists(fallbacks[i]))
                    {
                        info.ExePath = fallbacks[i];
                        return info;
                    }
                }
            }
            catch { }

            throw new FileNotFoundException("未找到已安装的 OpenAI Codex 桌面客户端（OpenAI.Codex）。");
        }

        private static async Task<List<Dictionary<string, object>>> ListPageTargetsAsync(HttpClient http, int port)
        {
            List<Dictionary<string, object>> primary = new List<Dictionary<string, object>>();
            List<Dictionary<string, object>> secondary = new List<Dictionary<string, object>>();
            try
            {
                string raw = await http.GetStringAsync("http://127.0.0.1:" + port + "/json/list");
                JavaScriptSerializer ser = new JavaScriptSerializer();
                object[] items = ser.Deserialize<object[]>(raw);
                if (items != null)
                {
                    for (int i = 0; i < items.Length; i++)
                    {
                        Dictionary<string, object> d = items[i] as Dictionary<string, object>;
                        if (d == null || !"page".Equals(d.ContainsKey("type") ? d["type"] : null)) continue;
                        if (!d.ContainsKey("webSocketDebuggerUrl") || d["webSocketDebuggerUrl"] == null) continue;

                        string url = (d.ContainsKey("url") && d["url"] != null) ? d["url"].ToString() : "";
                        string lowerUrl = url.ToLowerInvariant();
                        // Exclude hidden auxiliary surfaces (avatar overlay & devtools)
                        if (lowerUrl.IndexOf("avatar-overlay", StringComparison.Ordinal) >= 0) continue;
                        if (lowerUrl.StartsWith("devtools://", StringComparison.Ordinal)) continue;

                        if (lowerUrl.StartsWith("app://", StringComparison.Ordinal))
                        {
                            primary.Add(d);
                        }
                        else
                        {
                            secondary.Add(d);
                        }
                    }
                }
            }
            catch { }

            for (int i = 0; i < secondary.Count; i++) primary.Add(secondary[i]);
            return primary;
        }

        private static List<int> QueryRunningCdpPorts()
        {
            List<int> ports = new List<int>();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -like '*OpenAI.Codex*\\app\\*' -and ($_.Name -eq 'ChatGPT.exe' -or $_.Name -eq 'Codex.exe') -and $_.CommandLine -match '--remote-debugging-port=(\\d+)' } | ForEach-Object { $Matches[1] }\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string outStr = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3500);
                    string[] lines = outStr.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        int parsed;
                        if (int.TryParse(lines[i].Trim(), out parsed) && parsed > 0 && !ports.Contains(parsed))
                        {
                            ports.Add(parsed);
                        }
                    }
                }
            }
            catch { }
            return ports;
        }

        private static void KillCodexShellViaPowershell()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Get-CimInstance Win32_Process | Where-Object { ($_.Name -eq 'ChatGPT.exe' -or $_.Name -eq 'Codex.exe') -and ($_.ExecutablePath -like '*OpenAI.Codex*\\app\\ChatGPT.exe' -or $_.ExecutablePath -like '*OpenAI.Codex*\\app\\Codex.exe') } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(3000);
                }
            }
            catch { }
        }

        private static void CloseNonCdpCodex()
        {
            try
            {
                List<Process> shells = NativeWin32.FindRunningCodexShellProcesses();
                if (shells.Count > 0)
                {
                    for (int i = 0; i < shells.Count; i++)
                    {
                        try
                        {
                            if (shells[i].MainWindowHandle != IntPtr.Zero)
                            {
                                shells[i].CloseMainWindow();
                            }
                        }
                        catch { }
                    }

                    DateTime graceDeadline = DateTime.UtcNow.AddMilliseconds(1100);
                    while (DateTime.UtcNow < graceDeadline)
                    {
                        if (NativeWin32.FindRunningCodexShellProcesses().Count == 0)
                        {
                            Thread.Sleep(250);
                            return;
                        }
                        Thread.Sleep(120);
                    }

                    shells = NativeWin32.FindRunningCodexShellProcesses();
                    for (int i = 0; i < shells.Count; i++)
                    {
                        try
                        {
                            if (!shells[i].HasExited) shells[i].Kill();
                        }
                        catch { }
                    }
                }
                else
                {
                    // Fallback in case process query was blocked on a hardened configuration
                    KillCodexShellViaPowershell();
                }

                DateTime waitDead = DateTime.UtcNow.AddMilliseconds(3500);
                while (DateTime.UtcNow < waitDead)
                {
                    if (NativeWin32.FindRunningCodexShellProcesses().Count == 0) break;
                    Thread.Sleep(120);
                }
                Thread.Sleep(260);
            }
            catch { }
        }

        private static async Task WaitForDocumentReadyAsync(CdpClient cdp, CancellationToken ct)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(12);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    object ready = await cdp.EvalValueAsync("Boolean(document && document.documentElement && document.body)", ct);
                    if (ready is bool && (bool)ready) return;
                }
                catch { }
                await Task.Delay(140, ct);
            }
        }

        private static async Task ExposeAppSettingsBridgeAsync(CdpClient cdp, CancellationToken ct)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(2500);
            const string findQueryFnJs =
                "(() => {" +
                "  if (window.__ccAppSettings && typeof window.__ccAppSettings.write === 'function') return 'ALREADY';" +
                "  const root = window.__codexRoot && window.__codexRoot._internalRoot && window.__codexRoot._internalRoot.current;" +
                "  if (!root) return null;" +
                "  const seen = new Set();" +
                "  const queue = [root];" +
                "  while (queue.length) {" +
                "    const f = queue.shift();" +
                "    if (!f || seen.has(f)) continue;" +
                "    seen.add(f);" +
                "    const v = f.memoizedProps && f.memoizedProps.value;" +
                "    if (v && typeof v.getQueryCache === 'function') {" +
                "      const q = v.getQueryCache().find({ queryKey: ['vscode', 'get-settings'] });" +
                "      if (q && q.options && q.options.queryFn) return q.options.queryFn;" +
                "    }" +
                "    if (f.child) queue.push(f.child);" +
                "    if (f.sibling) queue.push(f.sibling);" +
                "  }" +
                "  return null;" +
                "})()";

            const string bindFnDecl =
                "function() {" +
                "  try {" +
                "    const st = this && this.appServices && this.appServices.settings;" +
                "    if (!st || typeof st.write !== 'function') return false;" +
                "    window.__ccAppSettings = st;" +
                "    return true;" +
                "  } catch (e) { return false; }" +
                "}";

            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    string fnId = await cdp.EvalObjectIdAsync(findQueryFnJs, ct);
                    if (fnId == "ALREADY") return;
                    if (!string.IsNullOrEmpty(fnId))
                    {
                        Dictionary<string, object> p1 = new Dictionary<string, object>();
                        p1["objectId"] = fnId;
                        p1["ownProperties"] = false;
                        Dictionary<string, object> props = await cdp.SendAsync("Runtime.getProperties", p1, ct);
                        object[] internalProps = props.ContainsKey("internalProperties") ? props["internalProperties"] as object[] : null;
                        string scopesObjId = null;
                        if (internalProps != null)
                        {
                            for (int i = 0; i < internalProps.Length; i++)
                            {
                                Dictionary<string, object> ip = internalProps[i] as Dictionary<string, object>;
                                if (ip != null && "[[Scopes]]".Equals(ip["name"]))
                                {
                                    Dictionary<string, object> val = ip["value"] as Dictionary<string, object>;
                                    if (val != null && val.ContainsKey("objectId")) scopesObjId = val["objectId"].ToString();
                                }
                            }
                        }
                        if (!string.IsNullOrEmpty(scopesObjId))
                        {
                            Dictionary<string, object> p2 = new Dictionary<string, object>();
                            p2["objectId"] = scopesObjId;
                            Dictionary<string, object> scopesRes = await cdp.SendAsync("Runtime.getProperties", p2, ct);
                            object[] scopes = scopesRes.ContainsKey("result") ? scopesRes["result"] as object[] : null;
                            if (scopes != null)
                            {
                                for (int sIdx = 0; sIdx < scopes.Length; sIdx++)
                                {
                                    Dictionary<string, object> sc = scopes[sIdx] as Dictionary<string, object>;
                                    Dictionary<string, object> scVal = sc != null ? sc["value"] as Dictionary<string, object> : null;
                                    if (scVal == null || !scVal.ContainsKey("objectId")) continue;

                                    Dictionary<string, object> p3 = new Dictionary<string, object>();
                                    p3["objectId"] = scVal["objectId"].ToString();
                                    Dictionary<string, object> scPropsRes = await cdp.SendAsync("Runtime.getProperties", p3, ct);
                                    object[] scProps = scPropsRes.ContainsKey("result") ? scPropsRes["result"] as object[] : null;
                                    if (scProps == null) continue;

                                    for (int pIdx = 0; pIdx < scProps.Length; pIdx++)
                                    {
                                        Dictionary<string, object> prop = scProps[pIdx] as Dictionary<string, object>;
                                        Dictionary<string, object> pVal = prop != null ? prop["value"] as Dictionary<string, object> : null;
                                        if (pVal == null || !pVal.ContainsKey("objectId")) continue;

                                        Dictionary<string, object> pCall = new Dictionary<string, object>();
                                        pCall["objectId"] = pVal["objectId"].ToString();
                                        pCall["functionDeclaration"] = bindFnDecl;
                                        pCall["returnByValue"] = true;
                                        Dictionary<string, object> callRes = await cdp.SendAsync("Runtime.callFunctionOn", pCall, ct);
                                        Dictionary<string, object> rObj = callRes.ContainsKey("result") ? callRes["result"] as Dictionary<string, object> : null;
                                        if (rObj != null && rObj.ContainsKey("value") && rObj["value"] is bool && (bool)rObj["value"])
                                        {
                                            return;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
                await Task.Delay(150, ct);
            }
        }

        private static async Task RunAsync(int port, bool restoreMode, bool forceIntro, bool forceBirthday, bool noIntro, bool noLaunch)
        {
            using (HttpClient http = CreateLoopbackHttpClient())
            using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(50)))
            {
                List<Dictionary<string, object>> targets = await ListPageTargetsAsync(http, port);
                bool freshlyLaunched = false;

                // If Codex is already running on a custom CDP port (e.g. via Codex Proxy Launch Deck), reuse it!
                if (targets.Count == 0 && NativeWin32.FindRunningCodexShellProcesses().Count > 0)
                {
                    List<int> activePorts = QueryRunningCdpPorts();
                    for (int i = 0; i < activePorts.Count; i++)
                    {
                        List<Dictionary<string, object>> alt = await ListPageTargetsAsync(http, activePorts[i]);
                        if (alt.Count > 0)
                        {
                            port = activePorts[i];
                            targets = alt;
                            break;
                        }
                    }
                }

                if (restoreMode)
                {
                    string payloadJs = ReadEmbeddedText("payload.js");
                    for (int i = 0; i < targets.Count; i++)
                    {
                        string wsUrl = targets[i]["webSocketDebuggerUrl"].ToString();
                        using (CdpClient cdp = new CdpClient())
                        {
                            await cdp.ConnectAsync(wsUrl, cts.Token);
                            await cdp.EvalValueAsync(payloadJs + "; window.__ccRestoreCovenant();", cts.Token);
                        }
                    }
                    return;
                }

                if (targets.Count == 0)
                {
                    if (noLaunch) throw new Exception("未检测到正在运行的 Codex 调试端口（127.0.0.1:" + port + "）。");

                    CodexInstallInfo install = ResolveCodexInstall();
                    // If Codex was opened earlier without CDP port, close only its shell process cleanly first
                    CloseNonCdpCodex();

                    string launchArgs = "--remote-debugging-port=" + port + " --remote-debugging-address=127.0.0.1";
                    bool started = false;
                    Exception directErr = null;
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = install.ExePath;
                        psi.Arguments = launchArgs;
                        psi.WorkingDirectory = Path.GetDirectoryName(install.ExePath);
                        psi.UseShellExecute = true;
                        Process.Start(psi);
                        started = true;
                    }
                    catch (Exception ex)
                    {
                        directErr = ex;
                    }

                    if (!started && !string.IsNullOrEmpty(install.PackageFamilyName))
                    {
                        try
                        {
                            NativeWin32.ActivateStoreApplication(install.PackageFamilyName, launchArgs);
                            started = true;
                        }
                        catch (Exception aamErr)
                        {
                            throw new Exception(
                                "无法拉起 Codex 桌面客户端（直接启动与 Store COM 激活均失败）：" +
                                (directErr != null ? directErr.Message : "") + " / " + aamErr.Message);
                        }
                    }
                    else if (!started && directErr != null)
                    {
                        throw directErr;
                    }

                    DateTime deadline = DateTime.UtcNow.AddSeconds(28);
                    while (DateTime.UtcNow < deadline)
                    {
                        await Task.Delay(180, cts.Token);
                        targets = await ListPageTargetsAsync(http, port);
                        if (targets.Count > 0)
                        {
                            await Task.Delay(320, cts.Token);
                            freshlyLaunched = true;
                            break;
                        }
                    }
                    if (targets.Count == 0)
                    {
                        throw new TimeoutException(
                            "等待 Codex 调试端口响应超时（127.0.0.1:" + port + "）。目标程序：" + Path.GetFileName(install.ExePath));
                    }
                }

                string assetsCss = BuildAssetsCss();
                string skinCss = ReadEmbeddedText("codex.css");
                string payloadSrc = ReadEmbeddedText("payload.js");

                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = 16 * 1024 * 1024;
                string assetsJson = ser.Serialize(assetsCss);
                string skinJson = ser.Serialize(skinCss);

                bool shouldPlayIntro = !noIntro && (forceIntro || freshlyLaunched);
                NativeWin32.BringCodexToFront();

                for (int i = 0; i < targets.Count; i++)
                {
                    string wsUrl = targets[i]["webSocketDebuggerUrl"].ToString();
                    bool playOnThis = (i == 0 && shouldPlayIntro);
                    bool bdayOnThis = (i == 0 && forceBirthday);

                    using (CdpClient cdp = new CdpClient())
                    {
                        await cdp.ConnectAsync(wsUrl, cts.Token);
                        await cdp.SendAsync("Page.enable", null, cts.Token);
                        await WaitForDocumentReadyAsync(cdp, cts.Token);

                        // Bind native Codex appearance settings bridge so top-right titlebar icons stay crisp
                        await ExposeAppSettingsBridgeAsync(cdp, cts.Token);

                        // Install payload and apply skin + relics (+ intro/birthday ceremony on first target)
                        string applyExpr =
                            payloadSrc +
                            "\nwindow.__ccApplyCovenant(" + assetsJson + ", " + skinJson + ", { playIntro: " +
                            (playOnThis ? "true" : "false") + ", forceBirthday: " + (bdayOnThis ? "true" : "false") + " });";

                        await cdp.EvalValueAsync(applyExpr, cts.Token);

                        // Persist across in-app reloads without replaying intro
                        string reloadSrc =
                            "window.addEventListener('DOMContentLoaded', () => { " +
                            payloadSrc +
                            "\nwindow.__ccApplyCovenant(" + assetsJson + ", " + skinJson + ", { playIntro: false, forceBirthday: false }); });";
                        Dictionary<string, object> addScriptParams = new Dictionary<string, object>();
                        addScriptParams["source"] = reloadSrc;
                        await cdp.SendAsync("Page.addScriptToEvaluateOnNewDocument", addScriptParams, cts.Token);
                    }
                }

                NativeWin32.BringCodexToFront();
            }
        }
    }
}
