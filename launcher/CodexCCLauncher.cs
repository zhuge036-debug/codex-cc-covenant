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
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace CodexCCGeass
{
    internal static class NativeWin32
    {
        public const int SW_RESTORE = 9;

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        public static void BringCodexToFront()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("Codex");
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
            catch { }
        }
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
                    MessageBox.Show(
                        "启动 Codex · C.C. 契约版时遇到一点小状况：\n\n" + ex.Message + "\n\n请确认电脑已安装 OpenAI Codex 桌面客户端。",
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

        private static string ResolveCodexExe()
        {
            // Method 1: Ask Windows AppX package manager for the latest OpenAI.Codex package
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"(Get-AppxPackage OpenAI.Codex | Sort-Object Version -Descending | Select-Object -First 1).InstallLocation\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string loc = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);
                    if (!string.IsNullOrEmpty(loc))
                    {
                        string c1 = Path.Combine(loc, "app", "Codex.exe");
                        if (File.Exists(c1)) return c1;
                        string c2 = Path.Combine(loc, "Codex.exe");
                        if (File.Exists(c2)) return c2;
                    }
                }
            }
            catch { }

            // Method 2: Check running Codex process path if available
            try
            {
                Process[] procs = Process.GetProcessesByName("Codex");
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        string fn = procs[i].MainModule.FileName;
                        if (!string.IsNullOrEmpty(fn) && File.Exists(fn)) return fn;
                    }
                    catch { }
                }
            }
            catch { }

            throw new FileNotFoundException("未找到已安装的 OpenAI Codex 桌面客户端（OpenAI.Codex）。");
        }

        private static async Task<List<Dictionary<string, object>>> ListPageTargetsAsync(HttpClient http, int port)
        {
            List<Dictionary<string, object>> pages = new List<Dictionary<string, object>>();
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
                        if (d != null && d.ContainsKey("type") && "page".Equals(d["type"]) &&
                            d.ContainsKey("webSocketDebuggerUrl") && d["webSocketDebuggerUrl"] != null)
                        {
                            pages.Add(d);
                        }
                    }
                }
            }
            catch { }
            return pages;
        }

        private static void CloseNonCdpCodex()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("Codex");
                if (procs.Length == 0) return;
                for (int i = 0; i < procs.Length; i++)
                {
                    try { procs[i].CloseMainWindow(); } catch { }
                }
                Thread.Sleep(450);
                procs = Process.GetProcessesByName("Codex");
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        if (!procs[i].HasExited) procs[i].Kill();
                    }
                    catch { }
                }
                Thread.Sleep(550);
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
            using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(45)))
            {
                List<Dictionary<string, object>> targets = await ListPageTargetsAsync(http, port);
                bool freshlyLaunched = false;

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

                    string exePath = ResolveCodexExe();
                    // If Codex was opened earlier without CDP port, restart cleanly with local loopback CDP
                    CloseNonCdpCodex();

                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = exePath;
                    psi.Arguments = "--remote-debugging-port=" + port + " --remote-debugging-address=127.0.0.1";
                    psi.UseShellExecute = true;
                    Process.Start(psi);

                    DateTime deadline = DateTime.UtcNow.AddSeconds(25);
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
                        throw new TimeoutException("等待 Codex 窗口启动超时，请重试一次。");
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
