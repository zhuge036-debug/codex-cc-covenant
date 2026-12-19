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

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    internal struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(2)] public ushort wReserved1;
        [FieldOffset(4)] public ushort wReserved2;
        [FieldOffset(6)] public ushort wReserved3;
        [FieldOffset(8)] public IntPtr ptrVal;
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint cProps);
        [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT pv);
        [PreserveSig] int Commit();
    }

    internal static class NativeWin32
    {
        public const int SW_RESTORE = 9;
        public const string TaskbarAppId = "CodexCCGeass.Covenant.Desktop";
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint IMAGE_ICON = 1;
        private const uint LR_LOADFROMFILE = 0x0010;
        private const uint WM_GETICON = 0x007F;
        private const uint WM_SETICON = 0x0080;
        private const uint SMTO_ABORTIFHUNG = 0x0002;
        private const uint GW_OWNER = 4;
        private const ushort VT_LPWSTR = 31;
        private static readonly Guid CLSID_ApplicationActivationManager = new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C");
        private static readonly Guid IID_IPropertyStore = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
        private static readonly Guid FMTID_AppUserModel = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadImageW(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("shell32.dll")]
        private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore ppv);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr hProcess, int processInformationClass, IntPtr processInformation, int processInformationLength, out int returnLength);

        private const int ProcessCommandLineInformation = 60;

        // Command line of another process (Windows 8.1+), or null when it cannot be read.
        public static string GetProcessCommandLine(int pid)
        {
            IntPtr hProc = IntPtr.Zero;
            IntPtr buffer = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero) return null;
                int needed;
                NtQueryInformationProcess(hProc, ProcessCommandLineInformation, IntPtr.Zero, 0, out needed);
                if (needed <= 0 || needed > 1 << 20) return null;
                buffer = Marshal.AllocHGlobal(needed);
                if (NtQueryInformationProcess(hProc, ProcessCommandLineInformation, buffer, needed, out needed) != 0) return null;
                // UNICODE_STRING { USHORT Length; USHORT MaximumLength; PWSTR Buffer; }
                int byteLength = (ushort)Marshal.ReadInt16(buffer);
                IntPtr text = Marshal.ReadIntPtr(buffer, IntPtr.Size);
                if (text == IntPtr.Zero || byteLength == 0) return "";
                return Marshal.PtrToStringUni(text, byteLength / 2);
            }
            catch
            {
                return null;
            }
            finally
            {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
                if (hProc != IntPtr.Zero)
                {
                    try { CloseHandle(hProc); } catch { }
                }
            }
        }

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

        public static void LoadIconPair(string icoPath, out IntPtr hIconBig, out IntPtr hIconSmall)
        {
            hIconBig = IntPtr.Zero;
            hIconSmall = IntPtr.Zero;
            if (string.IsNullOrEmpty(icoPath) || !File.Exists(icoPath)) return;
            try
            {
                hIconBig = LoadImageW(IntPtr.Zero, icoPath, IMAGE_ICON, 64, 64, LR_LOADFROMFILE);
                if (hIconBig == IntPtr.Zero) hIconBig = LoadImageW(IntPtr.Zero, icoPath, IMAGE_ICON, 48, 48, LR_LOADFROMFILE);
                hIconSmall = LoadImageW(IntPtr.Zero, icoPath, IMAGE_ICON, 32, 32, LR_LOADFROMFILE);
                if (hIconSmall == IntPtr.Zero) hIconSmall = LoadImageW(IntPtr.Zero, icoPath, IMAGE_ICON, 16, 16, LR_LOADFROMFILE);
            }
            catch { }
        }

        private static void SetWindowStringProp(IPropertyStore store, uint pid, string value)
        {
            PROPERTYKEY key = new PROPERTYKEY();
            key.fmtid = FMTID_AppUserModel;
            key.pid = pid;
            PROPVARIANT pv = new PROPVARIANT();
            pv.vt = VT_LPWSTR;
            pv.ptrVal = Marshal.StringToCoTaskMemUni(value ?? "");
            try
            {
                store.SetValue(ref key, ref pv);
            }
            finally
            {
                PropVariantClear(ref pv);
            }
        }

        public static List<IntPtr> FindTopLevelWindowsForPids(HashSet<int> pidSet)
        {
            List<IntPtr> hwnds = new List<IntPtr>();
            if (pidSet == null || pidSet.Count == 0) return hwnds;
            try
            {
                EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
                {
                    if (!IsWindowVisible(hwnd)) return true;
                    if (GetWindow(hwnd, GW_OWNER) != IntPtr.Zero) return true;
                    uint winPid;
                    GetWindowThreadProcessId(hwnd, out winPid);
                    if (pidSet.Contains((int)winPid))
                    {
                        hwnds.Add(hwnd);
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
            return hwnds;
        }

        public static void ApplyTaskbarBrandingToWindow(IntPtr hwnd, IntPtr hIconBig, IntPtr hIconSmall, string icoPath, string launcherExePath, bool setPropertyStore)
        {
            if (hwnd == IntPtr.Zero) return;

            if (setPropertyStore)
            {
                IPropertyStore store = null;
                try
                {
                    Guid iid = IID_IPropertyStore;
                    int hr = SHGetPropertyStoreForWindow(hwnd, ref iid, out store);
                    if (hr == 0 && store != null)
                    {
                        SetWindowStringProp(store, 5, TaskbarAppId);
                        if (!string.IsNullOrEmpty(launcherExePath))
                        {
                            SetWindowStringProp(store, 2, "\"" + launcherExePath + "\"");
                        }
                        if (!string.IsNullOrEmpty(icoPath))
                        {
                            SetWindowStringProp(store, 3, icoPath + ",0");
                        }
                        SetWindowStringProp(store, 4, "Codex \u00B7 C.C.");
                        store.Commit();
                    }
                }
                catch { }
                finally
                {
                    if (store != null)
                    {
                        try { Marshal.FinalReleaseComObject(store); } catch { }
                    }
                }
            }

            try
            {
                IntPtr res;
                if (hIconBig != IntPtr.Zero)
                {
                    SendMessageTimeout(hwnd, WM_SETICON, new IntPtr(1), hIconBig, SMTO_ABORTIFHUNG, 500, out res);
                }
                if (hIconSmall != IntPtr.Zero)
                {
                    SendMessageTimeout(hwnd, WM_SETICON, new IntPtr(0), hIconSmall, SMTO_ABORTIFHUNG, 500, out res);
                }
            }
            catch { }
        }

        public static bool NeedsIconReassert(IntPtr hwnd, IntPtr expectedBigIcon, IntPtr expectedSmallIcon)
        {
            if (hwnd == IntPtr.Zero) return false;
            try
            {
                if (expectedBigIcon != IntPtr.Zero)
                {
                    IntPtr currentBig = IntPtr.Zero;
                    IntPtr okBig = SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(1), IntPtr.Zero, SMTO_ABORTIFHUNG, 250, out currentBig);
                    if (okBig != IntPtr.Zero && currentBig != expectedBigIcon) return true;
                }
                if (expectedSmallIcon != IntPtr.Zero)
                {
                    IntPtr currentSmall = IntPtr.Zero;
                    IntPtr okSmall = SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(0), IntPtr.Zero, SMTO_ABORTIFHUNG, 250, out currentSmall);
                    if (okSmall != IntPtr.Zero && currentSmall != expectedSmallIcon) return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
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
        private const string IconGuardMutexName = "Local\\CodexCCGeassIconGuardMutex_v1";
        private const string IconGuardStopEventName = "Local\\CodexCCGeassIconGuardStop_v1";

        [STAThread]
        private static int Main(string[] args)
        {
            bool restoreMode = false;
            bool forceIntro = false;
            bool forceBirthday = false;
            bool noIntro = false;
            bool noLaunch = false;
            bool quiet = false;
            bool noAutoTheme = false;
            string forcedMode = null;
            int iconGuardPid = 0;
            int port = DefaultPort;
            string updateAttemptId = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "--restore" || a == "restore") restoreMode = true;
                else if (a == "--intro") forceIntro = true;
                else if (a == "--birthday") { forceIntro = true; forceBirthday = true; }
                else if (a == "--no-intro") noIntro = true;
                else if (a == "--no-launch") noLaunch = true;
                else if (a == "--quiet") quiet = true;
                else if (a == "--light") forcedMode = "light";
                else if (a == "--dark") forcedMode = "dark";
                else if (a == "--auto-theme") forcedMode = "auto";
                else if (a == "--no-auto-theme") noAutoTheme = true;
                else if (a == "--mode" && i + 1 < args.Length)
                {
                    string modeArg = args[++i].ToLowerInvariant();
                    if (modeArg == "auto" || modeArg == "light" || modeArg == "dark") forcedMode = modeArg;
                }
                else if (a == "--icon-guard" && i + 1 < args.Length)
                {
                    int parsedPid;
                    if (int.TryParse(args[++i], out parsedPid) && parsedPid > 0) iconGuardPid = parsedPid;
                }
                else if (a == "--port" && i + 1 < args.Length)
                {
                    int parsed;
                    if (int.TryParse(args[++i], out parsed) && parsed > 0) port = parsed;
                }
                else if (a == "--update-attempt" && i + 1 < args.Length)
                {
                    string attemptId = args[++i];
                    if (Regex.IsMatch(attemptId, "^[0-9A-Za-z-]{8,64}$")) updateAttemptId = attemptId;
                }
            }

            if (iconGuardPid > 0)
            {
                RunIconGuardLoop(iconGuardPid);
                return 0;
            }

            try
            {
                RunAsync(port, restoreMode, forceIntro, forceBirthday, noIntro, noLaunch, forcedMode, noAutoTheme, updateAttemptId).GetAwaiter().GetResult();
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

        private static bool TryParseHourMinute(string hhmm, out int hour, out int minute)
        {
            hour = 0;
            minute = 0;
            if (string.IsNullOrEmpty(hhmm)) return false;
            string[] parts = hhmm.Trim().Split(':');
            if (parts.Length != 2) return false;
            int h;
            int m;
            if (!int.TryParse(parts[0], out h) || !int.TryParse(parts[1], out m)) return false;
            if (h < 0 || h > 23 || m < 0 || m > 59) return false;
            hour = h;
            minute = m;
            return true;
        }

        private static string ResolveScheduledTheme(bool ignoreDisabledFlag)
        {
            bool autoOnLaunch = true;
            int dayH = 7, dayM = 0;
            int nightH = 18, nightM = 0;

            try
            {
                string cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "theme-schedule.json");
                if (File.Exists(cfgPath))
                {
                    string raw = File.ReadAllText(cfgPath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> cfg = ser.Deserialize<Dictionary<string, object>>(raw);
                    if (cfg != null)
                    {
                        if (cfg.ContainsKey("autoOnLaunch") && cfg["autoOnLaunch"] is bool)
                        {
                            autoOnLaunch = (bool)cfg["autoOnLaunch"];
                        }
                        if (cfg.ContainsKey("dayTime") && cfg["dayTime"] != null)
                        {
                            int h, m;
                            if (TryParseHourMinute(cfg["dayTime"].ToString(), out h, out m)) { dayH = h; dayM = m; }
                        }
                        if (cfg.ContainsKey("nightTime") && cfg["nightTime"] != null)
                        {
                            int h, m;
                            if (TryParseHourMinute(cfg["nightTime"].ToString(), out h, out m)) { nightH = h; nightM = m; }
                        }
                    }
                }
            }
            catch { }

            if (!ignoreDisabledFlag && !autoOnLaunch) return null;

            DateTime now = DateTime.Now;
            int nowMin = now.Hour * 60 + now.Minute;
            int dayMin = dayH * 60 + dayM;
            int nightMin = nightH * 60 + nightM;

            if (dayMin < nightMin)
            {
                return (nowMin >= dayMin && nowMin < nightMin) ? "light" : "dark";
            }
            return (nowMin >= nightMin && nowMin < dayMin) ? "dark" : "light";
        }

        private static void SyncCodexConfigAppearanceTheme(string targetMode)
        {
            if (targetMode != "light" && targetMode != "dark") return;
            try
            {
                string codexHome = Environment.GetEnvironmentVariable("CODEX_HOME");
                if (string.IsNullOrEmpty(codexHome))
                {
                    codexHome = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
                }
                string cfgPath = Path.Combine(codexHome, "config.toml");
                if (!File.Exists(cfgPath)) return;

                string raw = File.ReadAllText(cfgPath, Encoding.UTF8);
                string nl = raw.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
                bool endsWithNl = raw.EndsWith("\n", StringComparison.Ordinal);

                List<string> lines = new List<string>(raw.Replace("\r\n", "\n").Split('\n'));
                if (endsWithNl && lines.Count > 0 && lines[lines.Count - 1].Length == 0)
                {
                    lines.RemoveAt(lines.Count - 1);
                }

                Regex secRe = new Regex(@"^\s*\[([^\]]+)\]\s*(?:#.*)?$");
                Regex keyRe = new Regex(@"^\s*appearanceTheme\s*=");

                int desktopStart = -1;
                int desktopEnd = lines.Count;
                for (int i = 0; i < lines.Count; i++)
                {
                    string ln = lines[i];
                    Match m = secRe.Match(ln);
                    bool isArrayTable = ln.TrimStart().StartsWith("[[", StringComparison.Ordinal);
                    if (desktopStart < 0)
                    {
                        if (m.Success && !isArrayTable && m.Groups[1].Value.Trim() == "desktop")
                        {
                            desktopStart = i;
                        }
                    }
                    else
                    {
                        if (m.Success || isArrayTable)
                        {
                            desktopEnd = i;
                            break;
                        }
                    }
                }

                string desiredLine = "appearanceTheme = \"" + targetMode + "\"";
                if (desktopStart >= 0)
                {
                    int replacedCount = 0;
                    for (int i = desktopStart + 1; i < desktopEnd; i++)
                    {
                        if (keyRe.IsMatch(lines[i]))
                        {
                            if (replacedCount == 0)
                            {
                                lines[i] = desiredLine;
                                replacedCount++;
                            }
                            else
                            {
                                lines.RemoveAt(i);
                                i--;
                                desktopEnd--;
                            }
                        }
                    }
                    if (replacedCount == 0)
                    {
                        int insertIdx = desktopEnd;
                        while (insertIdx > desktopStart + 1 && string.IsNullOrWhiteSpace(lines[insertIdx - 1]))
                        {
                            insertIdx--;
                        }
                        lines.Insert(insertIdx, desiredLine);
                    }
                }
                else
                {
                    if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[lines.Count - 1]))
                    {
                        lines.Add("");
                    }
                    lines.Add("[desktop]");
                    lines.Add(desiredLine);
                    endsWithNl = true;
                }

                string updated = string.Join(nl, lines.ToArray()) + (endsWithNl ? nl : "");
                if (updated != raw)
                {
                    string tmpPath = Path.Combine(codexHome, "config.toml.cc-tmp");
                    File.WriteAllText(tmpPath, updated, new UTF8Encoding(false));
                    File.Copy(tmpPath, cfgPath, true);
                    try { File.Delete(tmpPath); } catch { }
                }
            }
            catch { }
        }

        private static async Task RunAsync(int port, bool restoreMode, bool forceIntro, bool forceBirthday, bool noIntro, bool noLaunch, string forcedMode, bool noAutoTheme, string updateAttemptId)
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
                    SignalExistingIconGuardsStop();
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

                string startupTheme = null;
                if (forcedMode == "light" || forcedMode == "dark")
                {
                    startupTheme = forcedMode;
                }
                else if (forcedMode == "auto")
                {
                    startupTheme = ResolveScheduledTheme(true);
                }
                else if (!noAutoTheme)
                {
                    startupTheme = ResolveScheduledTheme(false);
                }

                if (targets.Count == 0)
                {
                    if (noLaunch) throw new Exception("未检测到正在运行的 Codex 调试端口（127.0.0.1:" + port + "）。");

                    CodexInstallInfo install = ResolveCodexInstall();
                    // If Codex was opened earlier without CDP port, close only its shell process cleanly first
                    CloseNonCdpCodex();

                    if (startupTheme == "light" || startupTheme == "dark")
                    {
                        SyncCodexConfigAppearanceTheme(startupTheme);
                    }

                    string launchArgs = "--remote-debugging-port=" + port + " --remote-debugging-address=127.0.0.1";
                    // Reopened by the icon guard after Codex's own update restart: hand Codex its update
                    // attempt id back, so it still records that update the way it would have.
                    if (!string.IsNullOrEmpty(updateAttemptId)) launchArgs += " --codex-update-attempt=" + updateAttemptId;
                    // Start Codex through package activation first. Started from its exe path, Codex has no
                    // package identity, so its built-in updater fails ("no package identity") and a staged
                    // update is never applied. Activation also always opens the newest registered version.
                    bool started = false;
                    Exception activateErr = null;
                    if (!string.IsNullOrEmpty(install.PackageFamilyName))
                    {
                        try
                        {
                            NativeWin32.ActivateStoreApplication(install.PackageFamilyName, launchArgs);
                            started = true;
                        }
                        catch (Exception aamErr)
                        {
                            activateErr = aamErr;
                        }
                    }

                    if (!started)
                    {
                        if (string.IsNullOrEmpty(install.ExePath))
                        {
                            throw activateErr ?? new Exception("找不到 Codex 桌面客户端。");
                        }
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
                        catch (Exception directErr)
                        {
                            throw new Exception(
                                "无法拉起 Codex 桌面客户端（应用激活与直接启动均失败）：" +
                                (activateErr != null ? activateErr.Message : "") + " / " + directErr.Message);
                        }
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
                string initialTheme = null;
                if (forcedMode == "light" || forcedMode == "dark")
                {
                    initialTheme = forcedMode;
                }
                else if (forcedMode == "auto")
                {
                    initialTheme = ResolveScheduledTheme(true);
                }
                else if (!noAutoTheme && freshlyLaunched)
                {
                    initialTheme = ResolveScheduledTheme(false);
                }
                string initialThemeJson = (initialTheme == "light" || initialTheme == "dark") ? ("\"" + initialTheme + "\"") : "null";

                NativeWin32.BringCodexToFront();
                StartIconGuardForCodex();

                for (int i = 0; i < targets.Count; i++)
                {
                    string wsUrl = targets[i]["webSocketDebuggerUrl"].ToString();
                    bool playOnThis = (i == 0 && shouldPlayIntro);
                    bool bdayOnThis = (i == 0 && forceBirthday);
                    string targetThemeJson = (i == 0) ? initialThemeJson : "null";

                    using (CdpClient cdp = new CdpClient())
                    {
                        await cdp.ConnectAsync(wsUrl, cts.Token);
                        await cdp.SendAsync("Page.enable", null, cts.Token);
                        await WaitForDocumentReadyAsync(cdp, cts.Token);

                        if (i == 0)
                        {
                            // Bind native Codex appearance settings bridge on primary app:// UI target
                            await ExposeAppSettingsBridgeAsync(cdp, cts.Token);
                        }

                        // Install payload and apply skin + relics (+ intro/birthday ceremony on first target)
                        string applyExpr =
                            payloadSrc +
                            "\nwindow.__ccApplyCovenant(" + assetsJson + ", " + skinJson + ", { playIntro: " +
                            (playOnThis ? "true" : "false") + ", forceBirthday: " + (bdayOnThis ? "true" : "false") +
                            ", initialTheme: " + targetThemeJson + " });";

                        await cdp.EvalValueAsync(applyExpr, cts.Token);

                        // Persist across in-app reloads without replaying intro or overriding manual theme toggles
                        string reloadSrc =
                            "window.addEventListener('DOMContentLoaded', () => { " +
                            payloadSrc +
                            "\nwindow.__ccApplyCovenant(" + assetsJson + ", " + skinJson + ", { playIntro: false, forceBirthday: false, initialTheme: null }); });";
                        Dictionary<string, object> addScriptParams = new Dictionary<string, object>();
                        addScriptParams["source"] = reloadSrc;
                        await cdp.SendAsync("Page.addScriptToEvaluateOnNewDocument", addScriptParams, cts.Token);
                    }
                }

                NativeWin32.BringCodexToFront();
            }
        }

        private static string EnsureIconFilePath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string diskIco = Path.Combine(exeDir, "cc-geass-app-icon.ico");
            if (File.Exists(diskIco)) return diskIco;

            try
            {
                string localDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CodexCCGeass");
                Directory.CreateDirectory(localDir);
                string fallbackIco = Path.Combine(localDir, "cc-geass-app-icon.ico");
                if (File.Exists(fallbackIco)) return fallbackIco;

                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("cc-geass-app-icon.ico"))
                {
                    if (s != null)
                    {
                        using (FileStream fs = new FileStream(fallbackIco, FileMode.Create, FileAccess.Write, FileShare.Read))
                        {
                            s.CopyTo(fs);
                        }
                        return fallbackIco;
                    }
                }
            }
            catch { }
            return null;
        }

        private static void SignalExistingIconGuardsStop()
        {
            try
            {
                EventWaitHandle existingStop;
                if (EventWaitHandle.TryOpenExisting(IconGuardStopEventName, out existingStop))
                {
                    using (existingStop)
                    {
                        existingStop.Set();
                    }
                    Thread.Sleep(240);
                }
            }
            catch { }
        }

        // Other Codex Desktop themes built on this launcher ship their own taskbar-icon guard. If two
        // run at once they keep re-stamping the Codex window with their own icon and the taskbar icon
        // flickers. Every guard also listens on this shared, theme-neutral event; a new guard pulses it
        // once so any other theme's guard leaves cleanly (nothing is killed). Restore mode does not.
        private const string IconGuardHandoffEventName = "Local\\CodexDesktopThemeIconGuardHandoff_v1";

        private static void TakeOverFromOtherThemeIconGuards()
        {
            try
            {
                using (EventWaitHandle handoff = new EventWaitHandle(false, EventResetMode.ManualReset, IconGuardHandoffEventName))
                {
                    handoff.Set();
                    Thread.Sleep(400);
                    handoff.Reset();
                }
            }
            catch { }
        }

        private static void StartIconGuardForCodex()
        {
            try
            {
                List<Process> shells = NativeWin32.FindRunningCodexShellProcesses();
                int primaryPid = 0;
                for (int i = 0; i < shells.Count; i++)
                {
                    if (shells[i].MainWindowHandle != IntPtr.Zero)
                    {
                        primaryPid = shells[i].Id;
                        break;
                    }
                }
                if (primaryPid == 0 && shells.Count > 0) primaryPid = shells[0].Id;
                if (primaryPid <= 0) return;

                string selfExe = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe)) return;

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = selfExe;
                psi.Arguments = "--icon-guard " + primaryPid;
                psi.WorkingDirectory = Path.GetDirectoryName(selfExe);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
                Thread.Sleep(40);
            }
            catch { }
        }

        // A Codex update can take the theme away in two ways:
        //  - Store updates: Windows restarts Codex with only "--codex-update-attempt=<id>" on its
        //    command line. No debugging port, so no theme until Codex is reopened from our icon.
        //  - Updates Codex installs itself: it relaunches with its old arguments plus that flag. The
        //    port survives but the new window has no theme, and a helper process bridges the restart,
        //    so Codex never looks fully closed.
        // The guard therefore watches for a Codex main process it has not seen before whose command
        // line carries that flag, and puts the theme back through this launcher (no intro). After
        // Codex closes it keeps watching for a few minutes, and the first Codex to come back decides:
        // any other start (Start menu, our icon) is left alone. A new launcher run, or --restore, ends
        // the watch through the usual stop event.
        private static readonly Regex UpdateAttemptArg = new Regex("--codex-update-attempt=([0-9A-Za-z-]{8,64})(?![0-9A-Za-z-])");
        private static readonly Regex DebugPortArg = new Regex("--remote-debugging-port=(\\d{2,5})(?!\\d)");

        // Command line of a Codex main process (not a "--type=" child) that the guard has not seen yet,
        // or null. known collects every pid looked at; with baseline set, the pids running now are only
        // recorded, so the Codex the guard was started for never counts as new.
        private static string FindNewCodexMain(List<Process> shells, HashSet<int> known, bool baseline)
        {
            string found = null;
            for (int i = 0; i < shells.Count; i++)
            {
                int pid;
                try { pid = shells[i].Id; }
                catch { continue; }
                if (known.Contains(pid)) continue;
                if (baseline)
                {
                    known.Add(pid);
                    continue;
                }
                string cmd = NativeWin32.GetProcessCommandLine(pid);
                if (cmd == null) continue; // not readable yet: look again next round
                known.Add(pid);
                if (found == null && cmd.IndexOf("--type=", StringComparison.OrdinalIgnoreCase) < 0) found = cmd;
            }
            return found;
        }

        // Codex has closed: watch a few minutes for its update restart.
        private static string WaitForUpdateRestart(WaitHandle[] stopSignals, HashSet<int> known)
        {
            DateTime deadline = DateTime.UtcNow.AddMinutes(4);
            while (DateTime.UtcNow < deadline)
            {
                if (WaitHandle.WaitAny(stopSignals, 400) != WaitHandle.WaitTimeout) return null;
                string cmd = FindNewCodexMain(NativeWin32.FindRunningCodexShellProcesses(), known, false);
                if (cmd != null) return UpdateAttemptArg.IsMatch(cmd) ? cmd : null;
            }
            return null;
        }

        private static void ReapplyThemeAfterUpdateRestart(string mainCommandLine, WaitHandle[] stopSignals, string selfExe)
        {
            Match attempt = UpdateAttemptArg.Match(mainCommandLine);
            if (!attempt.Success || string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe)) return;

            string launcherArgs;
            Match portArg = DebugPortArg.Match(mainCommandLine);
            if (portArg.Success)
            {
                // Codex relaunched itself and kept our flags: the port is there, only the theme is gone.
                int port = int.Parse(portArg.Groups[1].Value);
                if (!WaitForCdpTargets(port, stopSignals, 30)) return;
                launcherArgs = "--no-launch --no-intro --quiet --port " + port;
            }
            else
            {
                // Windows restarted Codex without our flags: reopen it through the launcher, handing the
                // update attempt id back so Codex still knows which update it came from.
                launcherArgs = "--no-intro --update-attempt " + attempt.Groups[1].Value;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = selfExe;
                psi.Arguments = launcherArgs;
                psi.WorkingDirectory = Path.GetDirectoryName(selfExe);
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }

        private static bool WaitForCdpTargets(int port, WaitHandle[] stopSignals, int seconds)
        {
            using (HttpClient http = CreateLoopbackHttpClient())
            {
                DateTime deadline = DateTime.UtcNow.AddSeconds(seconds);
                while (DateTime.UtcNow < deadline)
                {
                    try
                    {
                        if (ListPageTargetsAsync(http, port).GetAwaiter().GetResult().Count > 0) return true;
                    }
                    catch { }
                    if (WaitHandle.WaitAny(stopSignals, 500) != WaitHandle.WaitTimeout) return false;
                }
            }
            return false;
        }

        private static void RunIconGuardLoop(int initialPid)
        {
            SignalExistingIconGuardsStop();
            TakeOverFromOtherThemeIconGuards();

            bool createdNew;
            using (Mutex mutex = new Mutex(true, IconGuardMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        if (!mutex.WaitOne(2000)) return;
                    }
                    catch (AbandonedMutexException) { }
                }

                using (EventWaitHandle stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, IconGuardStopEventName))
                {
                    try { stopEvent.Reset(); } catch { }
                    EventWaitHandle handoffEvent = null;
                    try { handoffEvent = new EventWaitHandle(false, EventResetMode.ManualReset, IconGuardHandoffEventName); } catch { }
                    WaitHandle[] stopSignals = handoffEvent != null ? new WaitHandle[] { stopEvent, handoffEvent } : new WaitHandle[] { stopEvent };

                    string icoPath = EnsureIconFilePath();
                    string selfExe = Assembly.GetExecutingAssembly().Location;
                    IntPtr hIconBig;
                    IntPtr hIconSmall;
                    NativeWin32.LoadIconPair(icoPath, out hIconBig, out hIconSmall);
                    if (hIconBig == IntPtr.Zero && hIconSmall == IntPtr.Zero) return;

                    HashSet<IntPtr> brandedPropsHwnds = new HashSet<IntPtr>();
                    HashSet<int> seenShellPids = new HashSet<int>();
                    bool firstRound = true;
                    bool codexClosed = false;
                    string updateRestart = null;
                    try
                    {
                        while (true)
                        {
                            HashSet<int> pidSet = new HashSet<int>();
                            bool targetAlive = false;
                            try
                            {
                                Process p = Process.GetProcessById(initialPid);
                                if (!p.HasExited)
                                {
                                    pidSet.Add(initialPid);
                                    targetAlive = true;
                                }
                            }
                            catch { }

                            List<Process> shells = NativeWin32.FindRunningCodexShellProcesses();
                            for (int i = 0; i < shells.Count; i++)
                            {
                                try
                                {
                                    if (!shells[i].HasExited)
                                    {
                                        pidSet.Add(shells[i].Id);
                                        targetAlive = true;
                                    }
                                }
                                catch { }
                            }

                            string newMain = FindNewCodexMain(shells, seenShellPids, firstRound);
                            firstRound = false;
                            if (newMain != null && UpdateAttemptArg.IsMatch(newMain))
                            {
                                updateRestart = newMain;
                                break;
                            }

                            if (!targetAlive && pidSet.Count == 0)
                            {
                                codexClosed = true;
                                break;
                            }

                            List<IntPtr> hwnds = NativeWin32.FindTopLevelWindowsForPids(pidSet);
                            for (int i = 0; i < hwnds.Count; i++)
                            {
                                IntPtr hwnd = hwnds[i];
                                bool firstTime = !brandedPropsHwnds.Contains(hwnd);
                                if (firstTime || NativeWin32.NeedsIconReassert(hwnd, hIconBig, hIconSmall))
                                {
                                    NativeWin32.ApplyTaskbarBrandingToWindow(hwnd, hIconBig, hIconSmall, icoPath, selfExe, true);
                                    brandedPropsHwnds.Add(hwnd);
                                }
                            }

                            if (WaitHandle.WaitAny(stopSignals, 1500) != WaitHandle.WaitTimeout) break;
                        }

                        if (codexClosed) updateRestart = WaitForUpdateRestart(stopSignals, seenShellPids);
                        if (updateRestart != null) ReapplyThemeAfterUpdateRestart(updateRestart, stopSignals, selfExe);
                    }
                    finally
                    {
                        if (hIconBig != IntPtr.Zero) NativeWin32.DestroyIcon(hIconBig);
                        if (hIconSmall != IntPtr.Zero) NativeWin32.DestroyIcon(hIconSmall);
                        try { mutex.ReleaseMutex(); } catch { }
                    }
                }
            }
        }
    }
}
