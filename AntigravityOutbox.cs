// Antigravity Outbox - runs an agent's commands outside Antigravity's exebox.
// Antigravity Outbox - đưa lệnh của agent ra khỏi exebox của Antigravity.
//
// Lives in the system tray on the real desktop (WinSta0\Default), outside any job.
// Chạy ở khay hệ thống, trên desktop thật (WinSta0\Default), ngoài mọi job.
//
// Receives commands from the outbox.exe client over the named pipe \\.\pipe\antigravity-outbox-<SID>
// (current user only, network access denied, AppContainer processes cannot connect), runs them with
// pwsh/cmd and streams the output back.
// Nhận lệnh từ client outbox.exe qua named pipe \\.\pipe\antigravity-outbox-<SID> (chỉ tài khoản hiện tại,
// chặn truy cập qua mạng, tiến trình trong AppContainer không vào được), chạy bằng pwsh/cmd rồi truyền đầu ra về.
//
// Build: build.cmd (csc.exe that ships with Windows). Biên dịch: build.cmd (csc có sẵn trong Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

using System.Reflection;

// File properties shown in Windows Explorer. / Thông tin tệp hiện trong File Explorer.
[assembly: AssemblyTitle("Antigravity Outbox")]
[assembly: AssemblyDescription("Runs Antigravity agent commands outside exebox / Đưa lệnh agent Antigravity ra khỏi exebox")]
[assembly: AssemblyProduct("Antigravity Outbox")]
[assembly: AssemblyCompany("Nguyễn Duy Tùng (duytung.vn)")]
[assembly: AssemblyCopyright("(©) Nguyễn Duy Tùng — duytung.vn. MIT License.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]
static class N
{
    [DllImport("kernel32", SetLastError = true)] public static extern bool GetNamedPipeClientProcessId(IntPtr pipe, out uint pid);
    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] public static extern IntPtr CreateJobObject(IntPtr attr, string name);
    [DllImport("kernel32", SetLastError = true)] public static extern bool AssignProcessToJobObject(IntPtr job, IntPtr proc);
    [DllImport("kernel32", SetLastError = true)] public static extern bool TerminateJobObject(IntPtr job, uint code);
    [DllImport("kernel32")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32")] public static extern bool IsProcessInJob(IntPtr proc, IntPtr job, out bool result);
    [DllImport("kernel32")] public static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32")] public static extern uint GetCurrentThreadId();
    [DllImport("user32")] public static extern IntPtr GetThreadDesktop(uint tid);
    [DllImport("user32")] public static extern IntPtr GetProcessWindowStation();
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern bool GetUserObjectInformation(IntPtr h, int index, StringBuilder buf, int len, out int needed);

    static string ObjName(IntPtr h)
    {
        var sb = new StringBuilder(256); int n;
        return GetUserObjectInformation(h, 2, sb, sb.Capacity * 2, out n) ? sb.ToString() : "?";
    }
    public static string Desktop() { return ObjName(GetProcessWindowStation()) + "\\" + ObjName(GetThreadDesktop(GetCurrentThreadId())); }
    public static bool InJob() { bool r; IsProcessInJob(GetCurrentProcess(), IntPtr.Zero, out r); return r; }
}

// UI language. Order: env OUTBOX_LANG (en|vi) > HKCU\Software\AntigravityOutbox\Language (auto|en|vi) > Windows display language.
// Ngôn ngữ giao diện. Thứ tự: biến OUTBOX_LANG (en|vi) > HKCU\Software\AntigravityOutbox\Language (auto|en|vi) > ngôn ngữ hiển thị của Windows.
static class L
{
    public const string Key = @"Software\AntigravityOutbox";
    public static string Choice = "auto";   // auto | en | vi

    public static void Load()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Key))
                if (k != null) { string v = Convert.ToString(k.GetValue("Language", "auto")); Choice = v == "en" || v == "vi" ? v : "auto"; }
        }
        catch { }
    }
    public static void Save()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Language", Choice);
    }
    public static bool Vi
    {
        get
        {
            string e = Environment.GetEnvironmentVariable("OUTBOX_LANG");
            if (e == "en" || e == "vi") return e == "vi";
            return Choice == "vi" || (Choice == "auto" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi");
        }
    }
    public static string T(string en, string vi) { return Vi ? vi : en; }
}

static class Proto
{
    public const string Magic = "AGOB2";
    public const byte Out = 1, Err = 2, Note = 3, Exit = 4;      // server -> client / máy chủ -> client
    public const byte StdinData = 5, StdinEof = 6;               // client -> server / client -> máy chủ

    public static bool ReadAll(Stream s, byte[] buf, int count)
    {
        int got = 0;
        while (got < count)
        {
            int n = s.Read(buf, got, count - got);
            if (n <= 0) return false;
            got += n;
        }
        return true;
    }
    public static string PipeName { get { return "antigravity-outbox-" + WindowsIdentity.GetCurrent().User.Value; } }
}

static class Outbox
{
    public const string Version = "1.0.0";
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AntigravityOutbox");
    public static readonly string JobDir = Path.Combine(Dir, "jobs");
    public static readonly string TmpDir = Path.Combine(Dir, "tmp");
    public static readonly string LogPath = Path.Combine(Dir, "outbox.log");
    public static volatile bool Paused;
    public static int Running;
    static int seq;
    static readonly object logLock = new object();

    public static void Log(string line)
    {
        lock (logLock)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var fi = new FileInfo(LogPath);
                if (fi.Exists && fi.Length > 2 * 1024 * 1024)
                {
                    string old = LogPath + ".old";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(LogPath, old);
                }
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line + Environment.NewLine, new UTF8Encoding(false));
            }
            catch { }
        }
    }

    static string Short(string s, int max)
    {
        s = (s ?? "").Replace("\r", "").Replace("\n", " ⏎ ");
        return s.Length > max ? s.Substring(0, max) + "…" : s;
    }

    // ---------- listening / lắng nghe ----------
    public static void Listen()
    {
        while (true)
        {
            NamedPipeServerStream ps = null;
            try
            {
                ps = new NamedPipeServerStream(Proto.PipeName, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 65536, 65536, Security());
                ps.WaitForConnection();
                var conn = ps;
                new Thread(() => Handle(conn)) { IsBackground = true }.Start();
            }
            catch (Exception ex)
            {
                Log(L.T("LISTEN ERROR: ", "LỖI lắng nghe: ") + ex.Message);
                if (ps != null) ps.Dispose();
                Thread.Sleep(1000);
            }
        }
    }

    static PipeSecurity Security()
    {
        var s = new PipeSecurity();
        s.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
        s.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        return s;
    }

    // ---------- one connection / một kết nối ----------
    class Conn
    {
        public NamedPipeServerStream Pipe;
        public volatile bool Done, Broken;
        readonly object wl = new object();
        public void Send(byte type, byte[] data, int count)
        {
            lock (wl)
            {
                if (Done || Broken) return;
                try
                {
                    var head = new byte[5];
                    head[0] = type;
                    BitConverter.GetBytes(count).CopyTo(head, 1);
                    Pipe.Write(head, 0, 5);
                    if (count > 0) Pipe.Write(data, 0, count);
                    Pipe.Flush();
                }
                catch { Broken = true; }
            }
        }
        public void Text(byte type, string s) { var b = Encoding.UTF8.GetBytes(s); Send(type, b, b.Length); }
        public void Finish(int code) { Send(Proto.Exit, BitConverter.GetBytes(code), 4); lock (wl) Done = true; }
    }

    static void Handle(NamedPipeServerStream pipe)
    {
        var c = new Conn { Pipe = pipe };
        int id = Interlocked.Increment(ref seq);
        try
        {
            uint cpid = 0;
            N.GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out cpid);
            var br = new BinaryReader(pipe, new UTF8Encoding(false));
            if (br.ReadString() != Proto.Magic) { Log("#" + id + L.T(" wrong protocol, ignored", " sai giao thức, bỏ qua")); return; }
            string op = br.ReadString(), cwd = br.ReadString(), shell = br.ReadString(), cmd = br.ReadString();
            // Environment of the original command (Antigravity injects ANTIGRAVITY_*, plugin CLI shims...). -1 = use the server's environment.
            // Môi trường của lệnh gốc (Antigravity bơm ANTIGRAVITY_*, shim CLI plugin...). -1 = dùng môi trường máy chủ.
            int envCount = br.ReadInt32();
            Dictionary<string, string> env = null;
            if (envCount >= 0)
            {
                env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < envCount; i++) { string k = br.ReadString(), v = br.ReadString(); env[k] = v; }
            }
            bool fwdIn = br.ReadBoolean();

            if (op == "status")
            {
                c.Text(Proto.Note, "Antigravity Outbox " + Version + L.T(" (protocol 2: forwards environment + stdin)\n", " (giao thức 2: mang theo môi trường + stdin)\n") +
                    "  server : pid " + Process.GetCurrentProcess().Id + ", desktop " + N.Desktop() + L.T(", in job: ", ", trong job: ") + (N.InJob() ? L.T("yes", "có") : L.T("no", "không")) + "\n" +
                    L.T("  install: ", "  cài đặt: ") + Application.ExecutablePath + "\n" +
                    L.T("  state  : ", "  trạng thái: ") + (Paused ? L.T("PAUSED", "TẠM DỪNG") : L.T("accepting commands", "đang nhận lệnh")) + ", " + Running + L.T(" running", " lệnh đang chạy") + "\n" +
                    L.T("  log    : ", "  nhật ký: ") + LogPath + "\n");
                c.Finish(0);
                return;
            }
            if (Paused)
            {
                c.Text(Proto.Note, L.T("outbox: Antigravity Outbox is paused (resume it from the tray icon).\n", "outbox: Antigravity Outbox đang tạm dừng (bật lại ở biểu tượng khay).\n"));
                c.Finish(125);
                Log("#" + id + L.T(" REFUSED (paused) pid ", " TỪ CHỐI (tạm dừng) pid ") + cpid + ": " + Short(cmd, 200));
                return;
            }

            if (string.IsNullOrEmpty(cwd) || !Directory.Exists(cwd))
            {
                if (!string.IsNullOrEmpty(cwd)) c.Text(Proto.Note, L.T("outbox: folder '", "outbox: thư mục '") + cwd + L.T("' does not exist, running in the user folder.\n", "' không tồn tại, chạy ở thư mục người dùng.\n"));
                cwd = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            Log("#" + id + " " + op.ToUpper() + " pid " + cpid + " [" + shell + (env == null ? L.T(", server environment", ", môi trường máy chủ") : "") + "] " + cwd + " > " + Short(cmd, 400));
            if (op == "detach") Detach(c, id, cwd, shell, cmd, env);
            else Run(c, id, cwd, shell, cmd, env, fwdIn);
        }
        catch (Exception ex)
        {
            Log("#" + id + L.T(" ERROR: ", " LỖI: ") + ex.Message);
            c.Text(Proto.Note, L.T("outbox: server error: ", "outbox: lỗi phía máy chủ: ") + ex.Message + "\n");
            c.Finish(126);
        }
        finally
        {
            try { pipe.WaitForPipeDrain(); } catch { }
            try { pipe.Dispose(); } catch { }
        }
    }

    // ---------- building the command / dựng lệnh ----------
    // Drop exebox's internal variables and PATH entries pointing into exebox tool folders: meaningless outside the box.
    // Bỏ biến nội bộ của exebox và mục PATH trỏ vào thư mục công cụ của exebox: ngoài hộp chúng vô nghĩa.
    static bool ExeboxInternal(string name)
    {
        return name.StartsWith("EXEBOX", StringComparison.OrdinalIgnoreCase) || name.StartsWith("_EXEBOX", StringComparison.OrdinalIgnoreCase);
    }

    static ProcessStartInfo MakePsi(string shell, string cmd, string cwd, Dictionary<string, string> env, out string tmpFile)
    {
        tmpFile = null;
        var psi = new ProcessStartInfo
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = cwd,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        if (env != null)
        {
            psi.EnvironmentVariables.Clear();
            foreach (var kv in env)
            {
                if (ExeboxInternal(kv.Key)) continue;
                string v = kv.Value;
                if (kv.Key.Equals("PATH", StringComparison.OrdinalIgnoreCase))
                {
                    var keep = new List<string>();
                    foreach (var part in v.Split(';')) if (part.IndexOf("exebox", StringComparison.OrdinalIgnoreCase) < 0) keep.Add(part);
                    v = string.Join(";", keep.ToArray());
                }
                psi.EnvironmentVariables[kv.Key] = v;
            }
        }
        psi.EnvironmentVariables["ANTIGRAVITY_OUTBOX"] = Version;

        if (shell == "cmd")
        {
            psi.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            psi.Arguments = "/d /s /c \"chcp 65001>nul & " + cmd + "\"";
            return psi;
        }

        string pwsh7 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"PowerShell\7\pwsh.exe");
        psi.FileName = (shell == "powershell" || !File.Exists(pwsh7))
            ? Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe")
            : pwsh7;
        string script =
            "$ProgressPreference = 'SilentlyContinue'\n" +
            "[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false\n" +
            "$OutputEncoding = [Console]::OutputEncoding\n" +
            "if ($PSStyle) { $PSStyle.OutputRendering = 'PlainText' }\n" +
            "$__outboxOk = $true\n" +
            // Push output through Out-Default right here: otherwise tables (Format-Table) are still buffered when
            // 'exit' runs and get lost. $? is captured inside the block to keep the original command's exit status.
            // Đẩy đầu ra qua Out-Default ngay tại chỗ: nếu không, bảng (Format-Table) còn nằm trong bộ đệm
            // lúc 'exit' chạy và bị mất. $? được ghi bên trong khối để giữ đúng mã thoát của lệnh gốc.
            ". {\n" + cmd + "\n$__outboxOk = $?\n} | Out-Default\n" +
            "if (-not $__outboxOk) { if ($LASTEXITCODE) { exit $LASTEXITCODE } else { exit 1 } }\n" +
            "exit 0\n";
        string common = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -OutputFormat Text ";
        if (script.Length > 6000)
        {
            Directory.CreateDirectory(TmpDir);
            tmpFile = Path.Combine(TmpDir, Guid.NewGuid().ToString("N") + ".ps1");
            File.WriteAllText(tmpFile, script, new UTF8Encoding(true));
            psi.Arguments = common + "-File \"" + tmpFile + "\"";
        }
        else
        {
            psi.Arguments = common + "-EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        }
        return psi;
    }

    static Thread Pump(Stream src, Action<byte[], int> sink)
    {
        var t = new Thread(() =>
        {
            var buf = new byte[8192];
            try { int n; while ((n = src.Read(buf, 0, buf.Length)) > 0) sink(buf, n); } catch { }
        }) { IsBackground = true };
        t.Start();
        return t;
    }

    // Run and stream the output back. If the client disconnects (killed by exebox, timeout, Ctrl+C) -> kill the whole command tree.
    // Chạy và truyền đầu ra về client. Client mất kết nối (bị exebox giết, hết giờ, Ctrl+C) -> giết cả cây lệnh.
    static void Run(Conn c, int id, string cwd, string shell, string cmd, Dictionary<string, string> env, bool fwdIn)
    {
        string tmp;
        var psi = MakePsi(shell, cmd, cwd, env, out tmp);
        var sw = Stopwatch.StartNew();
        // No KILL_ON_JOB_CLOSE: GUI apps started by the command stay alive after it finishes.
        // Không đặt KILL_ON_JOB_CLOSE: app GUI mở ra vẫn sống sau khi lệnh xong.
        IntPtr job = N.CreateJobObject(IntPtr.Zero, null);
        Process p = Process.Start(psi);
        if (job != IntPtr.Zero) N.AssignProcessToJobObject(job, p.Handle);
        Interlocked.Increment(ref Running);
        bool aborted = false;
        try
        {
            Stream stdin = p.StandardInput.BaseStream;
            if (!fwdIn) { try { stdin.Close(); } catch { } }
            var t1 = Pump(p.StandardOutput.BaseStream, (b, n) => c.Send(Proto.Out, b, n));
            var t2 = Pump(p.StandardError.BaseStream, (b, n) => c.Send(Proto.Err, b, n));

            // Read from the client: stdin data goes to the command; the client closing (killed by exebox, timeout, Ctrl+C) -> kill the tree.
            // Đọc từ client: dữ liệu stdin chuyển cho lệnh; client đóng kết nối (bị exebox giết, hết giờ, Ctrl+C) -> giết cây lệnh.
            var exited = new ManualResetEvent(false);
            new Thread(() =>
            {
                try
                {
                    var head = new byte[5];
                    while (Proto.ReadAll(c.Pipe, head, 5))
                    {
                        int len = BitConverter.ToInt32(head, 1);
                        var data = new byte[len];
                        if (len > 0 && !Proto.ReadAll(c.Pipe, data, len)) break;
                        if (head[0] == Proto.StdinData) { try { stdin.Write(data, 0, len); stdin.Flush(); } catch { } }
                        else if (head[0] == Proto.StdinEof) { try { stdin.Close(); } catch { } }
                    }
                }
                catch { }
                if (!exited.WaitOne(0))
                {
                    aborted = true;
                    if (job != IntPtr.Zero) N.TerminateJobObject(job, 1);
                    try { if (!p.HasExited) p.Kill(); } catch { }
                }
            }) { IsBackground = true }.Start();

            p.WaitForExit();
            exited.Set();
            // Child processes (e.g. GUI apps) may keep the output pipes open: wait only a little, then finish.
            // Tiến trình con (vd. app GUI) có thể giữ ống đầu ra: chỉ đợi thêm một chút rồi chốt.
            t1.Join(1500); t2.Join(500);
            int code = p.ExitCode;
            c.Finish(code);
            Log("#" + id + L.T(" DONE exit ", " XONG mã ") + code + (aborted ? L.T(" (client disconnected, command tree killed)", " (client đã ngắt, đã giết cây lệnh)") : "") + L.T(" after ", " sau ") + sw.ElapsedMilliseconds + " ms");
        }
        finally
        {
            Interlocked.Decrement(ref Running);
            if (job != IntPtr.Zero) N.CloseHandle(job);
            if (tmp != null) try { File.Delete(tmp); } catch { }
        }
    }

    // Detached run: returns at once, output goes to a log file, not killed when the client or Antigravity closes.
    // Chạy tách rời: trả về ngay, đầu ra ghi vào tệp log, không bị giết khi client hay Antigravity đóng.
    static void Detach(Conn c, int id, string cwd, string shell, string cmd, Dictionary<string, string> env)
    {
        string tmp;
        var psi = MakePsi(shell, cmd, cwd, env, out tmp);
        Directory.CreateDirectory(JobDir);
        string log = Path.Combine(JobDir, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + id + ".log");
        var fs = new FileStream(log, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        object fl = new object();
        Action<byte[], int> sink = (b, n) => { lock (fl) { try { fs.Write(b, 0, n); fs.Flush(); } catch { } } };
        Process p = Process.Start(psi);
        Interlocked.Increment(ref Running);
        try { p.StandardInput.Close(); } catch { }
        Pump(p.StandardOutput.BaseStream, sink);
        Pump(p.StandardError.BaseStream, sink);
        int pid = p.Id;
        c.Text(Proto.Out, L.T("outbox: started detached, pid ", "outbox: đã chạy tách rời, pid ") + pid + ", log " + log + "\n");
        c.Finish(0);
        Log("#" + id + L.T(" DETACHED pid ", " TÁCH RỜI pid ") + pid + " log " + log);
        new Thread(() =>
        {
            p.WaitForExit();
            Thread.Sleep(1500);
            lock (fl) { try { var e = Encoding.UTF8.GetBytes(L.T("\n[outbox] finished, exit ", "\n[outbox] kết thúc, mã ") + p.ExitCode + "\n"); fs.Write(e, 0, e.Length); fs.Flush(); } catch { } }
            Log("#" + id + L.T(" DETACHED done, exit ", " TÁCH RỜI xong, mã ") + p.ExitCode);
            Interlocked.Decrement(ref Running);
            if (tmp != null) try { File.Delete(tmp); } catch { }
        }) { IsBackground = true }.Start();
    }
}

class TrayApp : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "AntigravityOutbox";
    readonly NotifyIcon tray;
    ToolStripMenuItem active;
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 2000 };

    public TrayApp()
    {
        tray = new NotifyIcon { Icon = MakeIcon(), Visible = true };
        BuildMenu();
        tick.Tick += delegate { Refresh(); };
        tick.Start();
    }

    // (Re)build the tray menu in the current language.
    // Dựng (lại) menu khay theo ngôn ngữ hiện tại.
    void BuildMenu()
    {
        var old = tray.ContextMenuStrip;
        var menu = new ContextMenuStrip();
        var title = new ToolStripMenuItem("Antigravity Outbox " + Outbox.Version) { Enabled = false };
        menu.Items.Add(title);
        menu.Items.Add(new ToolStripSeparator());
        active = Add(menu, L.T("Accepting commands", "Đang nhận lệnh"), delegate { Outbox.Paused = !Outbox.Paused; Refresh(); });
        Add(menu, L.T("Open log", "Mở nhật ký"), delegate { Open(Outbox.LogPath); });
        Add(menu, L.T("Open detached jobs folder", "Mở thư mục lệnh chạy tách rời"), delegate { Directory.CreateDirectory(Outbox.JobDir); Open(Outbox.JobDir); });
        var startup = Add(menu, L.T("Start with Windows", "Khởi động cùng Windows"), null);
        startup.Checked = IsAutoStart();
        startup.Click += delegate { SetAutoStart(!startup.Checked); startup.Checked = IsAutoStart(); };

        // Language: always labelled in both languages so it can be found. Ngôn ngữ: luôn ghi hai thứ tiếng để dễ tìm.
        var lang = new ToolStripMenuItem("Language / Ngôn ngữ");
        foreach (var c in new[] { new { V = "auto", T = L.T("Auto (follow Windows)", "Tự động (theo Windows)") }, new { V = "en", T = "English" }, new { V = "vi", T = "Tiếng Việt" } })
        {
            string v = c.V;
            var it = new ToolStripMenuItem(c.T) { Checked = L.Choice == v };
            it.Click += delegate { L.Choice = v; L.Save(); BuildMenu(); };
            lang.DropDownItems.Add(it);
        }
        menu.Items.Add(lang);

        menu.Items.Add(new ToolStripSeparator());
        Add(menu, L.T("Exit", "Thoát"), delegate { ExitThread(); });

        tray.ContextMenuStrip = menu;
        if (old != null) old.Dispose();
        Refresh();
    }

    void Refresh()
    {
        active.Checked = !Outbox.Paused;
        string t = "Antigravity Outbox – " + (Outbox.Paused ? L.T("paused", "tạm dừng") : L.T("accepting", "đang nhận lệnh")) + ", " + Outbox.Running + L.T(" running", " lệnh đang chạy");
        tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;   // tray tooltip limit / giới hạn chú thích khay
    }

    static void Open(string path)
    {
        try { if (File.Exists(path) || Directory.Exists(path)) Process.Start(path); } catch { }
    }

    static ToolStripMenuItem Add(ContextMenuStrip m, string text, EventHandler click)
    {
        var it = new ToolStripMenuItem(text, null, click);
        m.Items.Add(it);
        return it;
    }

    static bool IsAutoStart()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(Name) != null;
    }
    public static void SetAutoStart(bool on)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            if (on) k.SetValue(Name, "\"" + Application.ExecutablePath + "\""); else k.DeleteValue(Name, false);
    }

    // Icon drawn in code: a box with an arrow leaving it.
    // Biểu tượng vẽ bằng mã: hộp vuông có mũi tên đi ra ngoài.
    static Icon MakeIcon()
    {
        var bmp = new Bitmap(32, 32);
        using (var gr = Graphics.FromImage(bmp))
        using (var box = new Pen(Color.FromArgb(66, 133, 244), 3))
        using (var arrow = new Pen(Color.FromArgb(52, 168, 83), 4))
        {
            gr.SmoothingMode = SmoothingMode.AntiAlias;
            gr.Clear(Color.Transparent);
            gr.DrawLines(box, new[] { new Point(16, 4), new Point(4, 4), new Point(4, 28), new Point(28, 28), new Point(28, 16) });
            arrow.EndCap = LineCap.ArrowAnchor;
            gr.DrawLine(arrow, 12, 20, 27, 5);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    protected override void ExitThreadCore()
    {
        tick.Stop();
        tray.Visible = false;
        Outbox.Log(L.T("EXIT (user chose Exit)", "THOÁT (người dùng chọn Thoát)"));
        base.ExitThreadCore();
    }
}

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        L.Load();
        foreach (var a in args)
        {
            if (a == "--autostart-on") { TrayApp.SetAutoStart(true); return 0; }
            if (a == "--autostart-off") { TrayApp.SetAutoStart(false); return 0; }
        }
        bool created;
        using (new Mutex(true, @"Local\AntigravityOutbox", out created))
        {
            if (!created) return 0; // already running / đã chạy rồi
            Outbox.Log(L.T("START ", "KHỞI ĐỘNG ") + Outbox.Version + " pid " + Process.GetCurrentProcess().Id + ", desktop " + N.Desktop() + L.T(", in job: ", ", trong job: ") + (N.InJob() ? L.T("yes", "có") : L.T("no", "không")));
            new Thread(Outbox.Listen) { IsBackground = true }.Start();
            Application.EnableVisualStyles();
            Application.Run(new TrayApp());
        }
        return 0;
    }
}
