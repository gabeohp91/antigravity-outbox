// outbox - client of Antigravity Outbox. Call it from run_command (inside exebox) to run a command on the real desktop.
// outbox - client của Antigravity Outbox. Gọi từ run_command (bên trong exebox) để lệnh chạy trên desktop thật.
//
//   outbox "<PowerShell command>"          run, wait, return output + exit code / chạy, đợi xong, trả đầu ra + mã thoát
//   outbox --detach "<command>"            detached run (GUI apps, long jobs), returns pid + log file at once
//                                          / chạy tách rời (app GUI, việc lâu), trả về pid + tệp log ngay
//   outbox --file C:\path\script.ps1       run a script / chạy một script
//   "<command>" | outbox -                 read the command from stdin (multi-line) / đọc lệnh từ stdin (lệnh nhiều dòng)
//   outbox --shell cmd "<cmd command>"     use cmd.exe (default pwsh 7; --shell powershell = Windows PowerShell 5.1)
//                                          / dùng cmd.exe (mặc định pwsh 7; --shell powershell = Windows PowerShell 5.1)
//   outbox --cwd D:\folder "<command>"     working folder (default: current folder) / thư mục làm việc (mặc định: thư mục hiện tại)
//   outbox --timeout 600 "<command>"       stop after N seconds (kills the whole tree) / tự ngắt sau N giây (giết cả cây lệnh)
//   outbox --status                        check the server and both desktops / kiểm tra máy chủ và desktop của hai bên
//   outbox --clean-env "<command>"         use the server's environment instead of forwarding this one
//                                          / dùng môi trường của máy chủ thay vì mang theo môi trường của lệnh gốc
// Forwarded by default: current folder, all environment variables (ANTIGRAVITY_*, PATH...) and stdin.
// Mặc định mang theo: thư mục hiện tại, toàn bộ biến môi trường (ANTIGRAVITY_*, PATH...) và stdin.
// Message language: env OUTBOX_LANG (en|vi) > HKCU\Software\AntigravityOutbox\Language > Windows display language.
// Ngôn ngữ thông báo: biến OUTBOX_LANG (en|vi) > HKCU\Software\AntigravityOutbox\Language > ngôn ngữ hiển thị của Windows.
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using Microsoft.Win32;

using System.Reflection;

// File properties shown in Windows Explorer. / Thông tin tệp hiện trong File Explorer.
[assembly: AssemblyTitle("Antigravity Outbox client")]
[assembly: AssemblyDescription("Client of Antigravity Outbox / Client của Antigravity Outbox")]
[assembly: AssemblyProduct("Antigravity Outbox client")]
[assembly: AssemblyCompany("Nguyễn Duy Tùng (duytung.vn)")]
[assembly: AssemblyCopyright("(©) Nguyễn Duy Tùng — duytung.vn. MIT License.")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: AssemblyInformationalVersion("1.1.0")]
static class Client
{
    const string Magic = "AGOB2";
    const byte Out = 1, Err = 2, Note = 3, Exit = 4, StdinData = 5, StdinEof = 6;

    [DllImport("kernel32")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32")] static extern bool IsProcessInJob(IntPtr proc, IntPtr job, out bool result);
    [DllImport("kernel32")] static extern bool QueryInformationJobObject(IntPtr job, int cls, byte[] info, int len, IntPtr ret);
    [DllImport("user32")] static extern IntPtr GetThreadDesktop(uint tid);
    [DllImport("user32")] static extern IntPtr GetProcessWindowStation();
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h, int index, StringBuilder buf, int len, out int needed);

    static string ObjName(IntPtr h)
    {
        var sb = new StringBuilder(256); int n;
        return GetUserObjectInformation(h, 2, sb, sb.Capacity * 2, out n) ? sb.ToString() : "?";
    }

    // Does this command's job kill its children when it ends? (JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE)
    // Job của lệnh này có giết tiến trình con khi kết thúc không?
    static bool JobKills()
    {
        var b = new byte[IntPtr.Size == 8 ? 144 : 112];
        return QueryInformationJobObject(IntPtr.Zero, 9, b, b.Length, IntPtr.Zero) && (BitConverter.ToUInt32(b, 16) & 0x2000) != 0;
    }

    // Server closed, but not by the user: ask Task Scheduler to open it and wait, instead of failing the command.
    // Máy chủ tắt mà không phải do người dùng: nhờ Task Scheduler mở lại rồi đợi, thay vì báo hỏng lệnh.
    static bool Wake(NamedPipeClientStream pipe)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\AntigravityOutbox")) if (k != null && k.GetValue("StoppedByUser") != null) return false;
            var psi = new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), "/run /tn AntigravityOutbox-Watchdog")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
            using (var p = System.Diagnostics.Process.Start(psi)) if (!p.WaitForExit(5000) || p.ExitCode != 0) return false;
            pipe.Connect(8000);
            return true;
        }
        catch { return false; }
    }

    static bool? vi;
    static string T(string en, string vn)
    {
        if (vi == null)
        {
            string e = Environment.GetEnvironmentVariable("OUTBOX_LANG"), c = "auto";
            if (e == "en" || e == "vi") c = e;
            else
                try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\AntigravityOutbox")) if (k != null) c = Convert.ToString(k.GetValue("Language", "auto")); }
                catch { }
            vi = c == "vi" || (c != "en" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi");
        }
        return vi.Value ? vn : en;
    }

    static Stream stdout, stderr;
    static void Say(string s) { var b = Encoding.UTF8.GetBytes(s); stderr.Write(b, 0, b.Length); stderr.Flush(); }

    static int Usage()
    {
        Say(T("Usage: outbox [--detach] [--shell pwsh|powershell|cmd] [--cwd DIR] [--timeout SECONDS] [--clean-env] \"<command>\"\n" +
              "       outbox [--detach] --file script.ps1 | outbox - (read the command from stdin) | outbox --status\n",
              "Cách dùng: outbox [--detach] [--shell pwsh|powershell|cmd] [--cwd THƯ_MỤC] [--timeout GIÂY] [--clean-env] \"<lệnh>\"\n" +
              "           outbox [--detach] --file script.ps1 | outbox - (đọc lệnh từ stdin) | outbox --status\n"));
        return 2;
    }

    static int Main(string[] args)
    {
        stdout = Console.OpenStandardOutput();
        stderr = Console.OpenStandardError();
        string op = "run", shell = "pwsh", cwd = Environment.CurrentDirectory, file = null;
        bool fromStdin = false, cleanEnv = false;
        int timeout = 0;
        var rest = new StringBuilder();
        bool opts = true;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            if (opts && a == "--") { opts = false; continue; }
            if (opts && (a == "--detach" || a == "-d")) { op = "detach"; continue; }
            if (opts && a == "--status") { op = "status"; continue; }
            if (opts && a == "--clean-env") { cleanEnv = true; continue; }
            if (opts && (a == "--help" || a == "-h" || a == "/?")) return Usage();
            if (opts && a == "-") { fromStdin = true; continue; }
            if (opts && (a == "--shell" || a == "--cwd" || a == "--file" || a == "--timeout"))
            {
                if (i + 1 >= args.Length) return Usage();
                string v = args[++i];
                if (a == "--shell") shell = v.ToLowerInvariant();
                else if (a == "--cwd") cwd = Path.GetFullPath(v);
                else if (a == "--file") file = Path.GetFullPath(v);
                else if (!int.TryParse(v, out timeout)) return Usage();
                continue;
            }
            opts = false;
            if (rest.Length > 0) rest.Append(' ');
            rest.Append(a);
        }
        if (shell != "pwsh" && shell != "powershell" && shell != "cmd") return Usage();

        string cmd = rest.ToString();
        if (file != null)
            cmd = shell == "cmd" ? "\"" + file + "\"" : "& '" + file.Replace("'", "''") + "'" + (cmd.Length > 0 ? " " + cmd : "");
        else if (fromStdin)
            cmd = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)).ReadToEnd();
        if (op != "status" && cmd.Trim().Length == 0) return Usage();

        // Asynchronous: the stdin thread writes to the pipe while the main thread reads.
        // Bất đồng bộ: luồng stdin ghi vào ống trong khi luồng chính đang đọc.
        var pipe = new NamedPipeClientStream(".", "antigravity-outbox-" + WindowsIdentity.GetCurrent().User.Value, PipeDirection.InOut, PipeOptions.Asynchronous);
        try { pipe.Connect(2000); }
        catch (Exception ex)
        {
            if (!(ex is TimeoutException) || !Wake(pipe))
            {
                Say(T("outbox: cannot connect to Antigravity Outbox (", "outbox: không kết nối được Antigravity Outbox (") + ex.Message.Trim() + ").\n" +
                    T("        Start AntigravityOutbox.exe on this PC (icon in the system tray). The command was NOT run.\n",
                      "        Hãy mở AntigravityOutbox.exe trên máy (biểu tượng ở khay hệ thống). Lệnh CHƯA được chạy.\n"));
                return 125;
            }
        }

        var bw = new BinaryWriter(pipe, new UTF8Encoding(false));
        bw.Write(Magic); bw.Write(op); bw.Write(cwd); bw.Write(shell); bw.Write(cmd);
        if (cleanEnv) bw.Write(-1);
        else
        {
            // Let the server see how Antigravity runs commands now. / Cho máy chủ biết Antigravity đang chạy lệnh kiểu gì.
            Environment.SetEnvironmentVariable("OUTBOX_CLIENT_DESKTOP", ObjName(GetProcessWindowStation()) + "\\" + ObjName(GetThreadDesktop(GetCurrentThreadId())));
            Environment.SetEnvironmentVariable("OUTBOX_CLIENT_JOBKILL", JobKills() ? "1" : "0");
            var env = Environment.GetEnvironmentVariables();
            bw.Write(env.Count);
            foreach (DictionaryEntry kv in env) { bw.Write((string)kv.Key); bw.Write((string)kv.Value ?? ""); }
        }
        bool fwdIn = op == "run" && !fromStdin;
        bw.Write(fwdIn);
        bw.Flush();

        if (fwdIn)
        {
            object wl = new object();
            new Thread(() =>
            {
                var buf = new byte[8192];
                try
                {
                    var src = Console.OpenStandardInput();
                    int n;
                    while ((n = src.Read(buf, 0, buf.Length)) > 0)
                        lock (wl) { pipe.Write(new byte[] { StdinData }, 0, 1); pipe.Write(BitConverter.GetBytes(n), 0, 4); pipe.Write(buf, 0, n); pipe.Flush(); }
                }
                catch { }
                try { lock (wl) { pipe.Write(new byte[] { StdinEof, 0, 0, 0, 0 }, 0, 5); pipe.Flush(); } } catch { }
            }) { IsBackground = true }.Start();
        }

        if (op == "status")
        {
            bool inJob; IsProcessInJob(GetCurrentProcess(), IntPtr.Zero, out inJob);
            Say("  client : pid " + System.Diagnostics.Process.GetCurrentProcess().Id + ", desktop " +
                ObjName(GetProcessWindowStation()) + "\\" + ObjName(GetThreadDesktop(GetCurrentThreadId())) +
                T(", in job: ", ", trong job: ") + (inJob ? T("yes", "có") : T("no", "không")) + "\n");
        }

        if (timeout > 0)
            new Thread(() =>
            {
                Thread.Sleep(timeout * 1000);
                Say(T("\noutbox: ", "\noutbox: hết ") + timeout + T(" seconds elapsed, command stopped.\n", " giây, đã ngắt lệnh.\n"));
                Environment.Exit(124);
            }) { IsBackground = true }.Start();

        var head = new byte[5];
        while (true)
        {
            if (!ReadAll(pipe, head, 5)) { Say(T("\noutbox: lost connection to Antigravity Outbox before the command finished.\n", "\noutbox: mất kết nối với Antigravity Outbox trước khi lệnh kết thúc.\n")); return 126; }
            int len = BitConverter.ToInt32(head, 1);
            var data = new byte[len];
            if (len > 0 && !ReadAll(pipe, data, len)) { Say(T("\noutbox: connection lost midway.\n", "\noutbox: mất kết nối giữa chừng.\n")); return 126; }
            switch (head[0])
            {
                case Out: stdout.Write(data, 0, len); stdout.Flush(); break;
                case Err: case Note: stderr.Write(data, 0, len); stderr.Flush(); break;
                case Exit: return BitConverter.ToInt32(data, 0);
            }
        }
    }

    static bool ReadAll(Stream s, byte[] buf, int count)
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
}
