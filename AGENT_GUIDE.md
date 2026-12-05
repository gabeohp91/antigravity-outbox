# Antigravity Outbox: install and usage guide for AI agents
# Antigravity Outbox: hướng dẫn cài đặt và sử dụng cho AI Agent

> **To the AI agent reading this file:** the user wants you to install Antigravity Outbox on this Windows PC and make it the **default** way to run every terminal command, script and exe. Do the 4 steps below in order, run the code blocks verbatim, and report the result of each step. The full source code is at the end of this file, so nothing else needs to be downloaded.
>
> **Gửi AI Agent đang đọc tệp này:** người dùng muốn bạn cài Antigravity Outbox trên máy Windows này, rồi đặt nó làm đường chạy **mặc định** cho mọi lệnh terminal, script và exe. Hãy làm đủ 4 bước dưới đây theo đúng thứ tự, chạy nguyên văn các khối lệnh, và báo kết quả của từng bước. Mã nguồn đầy đủ nằm ở cuối tệp này, nên không cần tải thêm gì.

> If the user gave you a **GitHub link** instead of a local file, download the raw file first and use that path in step 1:
>
> Nếu người dùng đưa **link GitHub** thay vì tệp trên máy, hãy tải bản thô về trước rồi dùng đường dẫn đó ở bước 1:
>
> ```powershell
> Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/gabeohp91/antigravity-outbox/main/AGENT_GUIDE.md' -OutFile "$env:TEMP\AGENT_GUIDE.md"
> ```

## What Outbox solves / Outbox giải quyết vấn đề gì

Every `run_command` of Antigravity (App, IDE and the `agy` CLI) runs inside **exebox**: a hidden desktop `WinSta0\exebox-*` plus a Job Object that kills child processes when the command ends. Exebox is not the Terminal Sandbox: turning the sandbox off does not remove exebox. Consequences:
- GUI apps started by a command never appear on screen.
- Apps are killed when the command ends.
- COM `GetActiveObject` fails with `MK_E_UNAVAILABLE`.
- Commands cannot see the user's real windows.

Mọi lệnh `run_command` của Antigravity (App, IDE và CLI `agy`) đều chạy trong **exebox**: một desktop ẩn `WinSta0\exebox-*` kèm một Job Object giết tiến trình con khi lệnh kết thúc. Exebox khác với Terminal Sandbox: tắt sandbox thì exebox vẫn còn. Hệ quả:
- App GUI mở ra không hiện lên màn hình.
- App bị giết khi lệnh kết thúc.
- COM `GetActiveObject` báo lỗi `MK_E_UNAVAILABLE`.
- Lệnh không thấy cửa sổ thật của người dùng.

Outbox has two parts. `AntigravityOutbox.exe` lives in the system tray on the real desktop. `outbox.exe` is the client: it takes a command from inside exebox, hands it over a named pipe to the server, which runs it on the real desktop and streams back the output and exit code exactly as if it had run locally. The client forwards the current folder, all environment variables (`ANTIGRAVITY_*`, PATH) and stdin.

Outbox gồm hai phần. `AntigravityOutbox.exe` chạy ở khay hệ thống trên desktop thật. `outbox.exe` là client: nó nhận lệnh từ trong exebox, chuyển qua named pipe sang máy chủ để chạy trên desktop thật, rồi trả đầu ra và mã thoát về y như chạy tại chỗ. Client mang theo thư mục hiện tại, toàn bộ biến môi trường (`ANTIGRAVITY_*`, PATH) và stdin.

Security / Bảo mật:
- The pipe is open to the current user only and denies network access. / Pipe chỉ mở cho tài khoản hiện tại và chặn truy cập qua mạng.
- While the Terminal Sandbox (AppContainer) is on, sandboxed commands cannot reach the pipe: Outbox only escapes exebox, never the sandbox. / Khi Terminal Sandbox (AppContainer) đang bật, lệnh trong sandbox không vào được pipe: Outbox chỉ thoát exebox, không xuyên qua sandbox.
- Commands run with normal rights (Medium integrity). / Lệnh chạy ở quyền thường (integrity Medium).

## Requirements / Yêu cầu

- Windows 10 or 11 with .NET Framework 4.x. Every such PC already has the `csc.exe` compiler; nothing to install.
- The Terminal Sandbox must be **off** (permission preset Request Review or Turbo). If it is on, step 1 cannot write files and Outbox would later refuse commands: tell the user and stop.

- Windows 10 hoặc 11 có .NET Framework 4.x. Máy nào cũng có sẵn trình biên dịch `csc.exe`, không cần cài thêm gì.
- Terminal Sandbox phải **tắt** (preset quyền Request Review hoặc Turbo). Nếu sandbox đang bật, bước 1 sẽ không ghi được tệp và về sau Outbox sẽ từ chối lệnh: hãy báo người dùng và dừng lại.

## Step 1. Install / Bước 1. Cài đặt

Replace `<FULL PATH OF THIS FILE>` with the path of this md file, then run the block below in **one** `run_command` (PowerShell). It:
1. extracts the source code at the end of this file,
2. compiles it into `%LOCALAPPDATA%\Programs\AntigravityOutbox`,
3. turns on start-with-Windows and adds the folder to the user PATH,
4. starts the server through Task Scheduler (started directly from inside exebox, the server would be trapped in exebox).

Thay `<FULL PATH OF THIS FILE>` bằng đường dẫn của chính tệp md này, rồi chạy khối lệnh dưới đây trong **một** lần `run_command` (PowerShell). Khối lệnh:
1. tách mã nguồn ở cuối tệp ra,
2. biên dịch vào `%LOCALAPPDATA%\Programs\AntigravityOutbox`,
3. bật khởi động cùng Windows và thêm thư mục cài vào PATH người dùng,
4. khởi động máy chủ qua Task Scheduler (chạy thẳng từ trong exebox thì máy chủ sẽ bị nhốt lại trong exebox).

```powershell
$md = '<FULL PATH OF THIS FILE>'
$ErrorActionPreference = 'Stop'
$dir = Join-Path $env:LOCALAPPDATA 'Programs\AntigravityOutbox'
New-Item -ItemType Directory -Force $dir | Out-Null
$lines = Get-Content -LiteralPath $md -Encoding UTF8
$fence = ([string][char]96) * 3
foreach ($name in 'AntigravityOutbox.cs', 'outbox.cs') {
    $i = [array]::IndexOf($lines, "<!-- FILE: $name -->")
    if ($i -lt 0) { throw "Source $name not found in $md" }
    $s = $i + 2; $e = $s
    while ($lines[$e] -ne $fence) { $e++ }
    [IO.File]::WriteAllLines((Join-Path $dir $name), [string[]]$lines[$s..($e - 1)], (New-Object Text.UTF8Encoding $true))
}
Get-Process AntigravityOutbox -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep 1
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
& $csc /nologo /target:winexe /optimize+ "/out:$dir\AntigravityOutbox.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "$dir\AntigravityOutbox.cs"
if ($LASTEXITCODE) { throw 'Compiling AntigravityOutbox.exe failed' }
& $csc /nologo /target:exe /optimize+ "/out:$dir\outbox.exe" /r:System.Core.dll "$dir\outbox.cs"
if ($LASTEXITCODE) { throw 'Compiling outbox.exe failed' }
Start-Process -FilePath "$dir\AntigravityOutbox.exe" -ArgumentList '--autostart-on' -Wait
$p = [Environment]::GetEnvironmentVariable('Path', 'User'); if (-not $p) { $p = '' }
if (($p -split ';') -notcontains $dir) { [Environment]::SetEnvironmentVariable('Path', (($p.TrimEnd(';') + ';' + $dir).TrimStart(';')), 'User') }
$tn = 'AntigravityOutbox-Start'
$act = New-ScheduledTaskAction -Execute "$dir\AntigravityOutbox.exe"
$set = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
$pri = New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
Register-ScheduledTask -TaskName $tn -Action $act -Settings $set -Principal $pri -Force | Out-Null
Start-ScheduledTask -TaskName $tn
Start-Sleep 3
Unregister-ScheduledTask -TaskName $tn -Confirm:$false
& "$dir\outbox.exe" --status
```

Success: the `server` line says `desktop WinSta0\Default`, and the `client` line says `exebox-…` (when run inside Antigravity). If the `server` line is not `WinSta0\Default`, ask the user to double-click `%LOCALAPPDATA%\Programs\AntigravityOutbox\AntigravityOutbox.exe` themselves.

Đạt khi dòng `server` ghi `desktop WinSta0\Default`, còn dòng `client` ghi `exebox-…` (nếu đang chạy trong Antigravity). Nếu dòng `server` không phải `WinSta0\Default`, hãy nhờ người dùng tự nhấp đúp `%LOCALAPPDATA%\Programs\AntigravityOutbox\AntigravityOutbox.exe`.

## Step 2. Make Outbox the default in GEMINI.md / Bước 2. Đặt Outbox làm mặc định trong GEMINI.md

`~/.gemini/GEMINI.md` holds the global rules read by Antigravity App, IDE and CLI. The block below:
- backs up the current file as `GEMINI.md.bak-outbox-<time>`,
- removes an older Outbox block if present (it sits between `<!-- antigravity-outbox:start/end -->`, so running it again is safe),
- appends the rule block from the section "Rule block for GEMINI.md" below (creates `GEMINI.md` if missing).

`~/.gemini/GEMINI.md` là quy tắc toàn cục mà Antigravity App, IDE và CLI cùng đọc. Khối lệnh dưới đây:
- sao lưu tệp hiện có thành `GEMINI.md.bak-outbox-<thời gian>`,
- xoá khối Outbox cũ nếu đã có (khối nằm giữa `<!-- antigravity-outbox:start/end -->`, nên chạy lại nhiều lần vẫn an toàn),
- thêm khối quy tắc ở mục "Rule block for GEMINI.md" phía dưới (chưa có `GEMINI.md` thì tạo mới).

```powershell
$md = '<FULL PATH OF THIS FILE>'
$lines = Get-Content -LiteralPath $md -Encoding UTF8
$f4 = ([string][char]96) * 4
$i = [array]::IndexOf($lines, '<!-- RULE: GEMINI.md -->'); if ($i -lt 0) { throw 'Rule block not found' }
$s = $i + 2; $e = $s
while ($lines[$e] -ne $f4) { $e++ }
$block = $lines[$s..($e - 1)] -join "`n"
$g = Join-Path $HOME '.gemini\GEMINI.md'
if (Test-Path $g) { Copy-Item $g ($g + '.bak-outbox-' + (Get-Date -Format 'yyyyMMdd-HHmmss')); $t = [IO.File]::ReadAllText($g) }
else { New-Item -ItemType Directory -Force (Split-Path $g) | Out-Null; $t = '' }
$t = [regex]::Replace($t, '(?s)\r?\n?<!-- antigravity-outbox:start -->.*?<!-- antigravity-outbox:end -->\r?\n?', "`n")
$t = ($t.TrimEnd() + "`n`n" + $block + "`n").TrimStart()
[IO.File]::WriteAllText($g, $t, (New-Object Text.UTF8Encoding $false))
Select-String -Path $g -Pattern 'antigravity-outbox:(start|end)'
```

## Step 3. Test / Bước 3. Kiểm tra

Run the two commands below. The first opens Notepad on the real screen; the second, a separate command, checks that Notepad is still alive. Close Notepad afterwards.

Chạy hai lệnh dưới đây. Lệnh đầu mở Notepad trên màn hình thật; lệnh sau, chạy riêng, kiểm tra Notepad vẫn còn sống. Sau đó đóng Notepad.

```powershell
outbox --detach 'Start-Process notepad'
```

```powershell
outbox 'Get-Process notepad | Select-Object Id, MainWindowTitle'
```

If `outbox` is not found, PATH is not active yet because Antigravity was opened before the install. Use `& "$env:LOCALAPPDATA\Programs\AntigravityOutbox\outbox.exe"` for now and suggest restarting Antigravity.

Nếu báo không tìm thấy `outbox`, nghĩa là PATH chưa có hiệu lực vì Antigravity đã mở từ trước khi cài. Tạm thời dùng `& "$env:LOCALAPPDATA\Programs\AntigravityOutbox\outbox.exe"`, rồi đề nghị người dùng khởi động lại Antigravity.

## Step 4. Report to the user / Bước 4. Báo cho người dùng

Report four things:
- Installed in `%LOCALAPPDATA%\Programs\AntigravityOutbox`.
- Start-with-Windows is on. The tray icon offers: pause, log, language (English / Tiếng Việt), exit.
- The default rule was added to `~/.gemini/GEMINI.md`, with the backup location.
- The rule only applies to **new conversations**.

Báo bốn việc:
- Đã cài ở `%LOCALAPPDATA%\Programs\AntigravityOutbox`.
- Đã bật khởi động cùng Windows. Biểu tượng ở khay có: tạm dừng nhận lệnh, nhật ký, ngôn ngữ (English / Tiếng Việt), thoát.
- Quy tắc mặc định đã được thêm vào `~/.gemini/GEMINI.md`, kèm vị trí bản sao lưu.
- Quy tắc chỉ áp dụng cho **hội thoại mới**.

## Rule block for GEMINI.md / Khối quy tắc đưa vào GEMINI.md

<!-- RULE: GEMINI.md -->
````markdown
<!-- antigravity-outbox:start -->
## Antigravity Outbox: run commands outside exebox (default) / chạy lệnh ngoài exebox (mặc định)

- Antigravity's `run_command` always runs inside exebox: hidden desktop `WinSta0\exebox-*` plus a job that kills child processes when the command ends (still there with the Terminal Sandbox off). So GUI apps never show, do not survive into the next command, and COM `GetActiveObject` fails with `MK_E_UNAVAILABLE`.
  `run_command` của Antigravity luôn chạy trong exebox: desktop ẩn `WinSta0\exebox-*` kèm job giết tiến trình con khi lệnh kết thúc (tắt Terminal Sandbox vẫn còn). Vì vậy app GUI không hiện, không sống sang lệnh sau, COM `GetActiveObject` lỗi `MK_E_UNAVAILABLE`.
- **Default: every terminal command, script and exe goes through Outbox** (`outbox.exe`, on PATH). / **Mặc định: mọi lệnh terminal, script và exe đều chạy qua Outbox**:
  - One line / Một dòng: `outbox '<PowerShell command>'` (single quotes outside; a single quote inside becomes `''` / nháy đơn ở ngoài; nháy đơn bên trong viết thành `''`).
  - Multi-line, with `$variables` or double quotes: pipe a single-quoted here-string / Nhiều dòng, có `$biến` hoặc nháy kép: truyền qua stdin bằng here-string nháy đơn:
    ```
    @'
    <command / lệnh>
    '@ | outbox -
    ```
  - GUI apps, long jobs, servers / App GUI, việc lâu, server: `outbox --detach '<command>'` returns the PID and a log file at once; read the log with `read_file`. / trả về ngay PID và tệp log; đọc log bằng `read_file`.
  - Script: `outbox --file <path.ps1>`. cmd: add `--shell cmd`. .NET Framework COM (`[Runtime.InteropServices.Marshal]::GetActiveObject`): add `--shell powershell`. Time limit / Giới hạn giờ: `--timeout <seconds/giây>`.
- Outbox forwards the current folder, all environment variables (`ANTIGRAVITY_*`, PATH) and stdin, and returns output and exit code unchanged. Commands run on the user's real desktop: never take over the mouse, keyboard or foreground unless the user asks.
  Outbox mang theo thư mục hiện tại, toàn bộ biến môi trường (`ANTIGRAVITY_*`, PATH) và stdin, trả nguyên đầu ra và mã thoát. Lệnh chạy trên desktop thật của người dùng: không chiếm chuột, bàn phím hay tiền cảnh khi người dùng không yêu cầu.
- Exceptions, run directly without Outbox / Ngoại lệ, chạy thẳng không qua Outbox:
  - Commands that need administrator rights (Outbox runs with normal rights). / Lệnh cần quyền quản trị (Outbox chạy ở quyền thường).
  - Interactive commands that need a real TTY. / Lệnh tương tác cần TTY thật.
  - Commands reading stdin through PowerShell's `$input`; inside Outbox use `[Console]::In` instead. / Lệnh đọc stdin bằng `$input` của PowerShell; trong Outbox dùng `[Console]::In`.
- Outbox exit codes / Mã thoát riêng của Outbox:
  - `125`: Outbox not running, paused, or the Terminal Sandbox is on. Commands that do not need the real desktop: run directly. Commands that do: ask the user to start `%LOCALAPPDATA%\Programs\AntigravityOutbox\AntigravityOutbox.exe`. / Outbox chưa chạy, đang tạm dừng hoặc Terminal Sandbox đang bật. Lệnh không cần desktop thật thì chạy thẳng; lệnh cần thì báo người dùng mở `AntigravityOutbox.exe`.
  - `126`: lost connection to the server. / mất kết nối với máy chủ.
  - `124`: `--timeout` reached. / hết thời gian `--timeout`.
- If `outbox` is not found / Nếu không tìm thấy `outbox`: use / dùng `& "$env:LOCALAPPDATA\Programs\AntigravityOutbox\outbox.exe"` (a new PATH only applies after restarting Antigravity / PATH mới chỉ có hiệu lực sau khi khởi động lại Antigravity).
<!-- antigravity-outbox:end -->
````

## Quick reference / Tra cứu nhanh

| Call / Cách gọi | Effect / Tác dụng |
|---|---|
| `outbox '<cmd>'` | Run, wait, stream output, keep the exit code / Chạy, đợi xong, truyền đầu ra dần, giữ nguyên mã thoát |
| `@'…'@ \| outbox -` | Read a multi-line command from stdin / Đọc lệnh nhiều dòng từ stdin |
| `outbox --detach '<cmd>'` | Detached: apps live on independently; output in `%LOCALAPPDATA%\AntigravityOutbox\jobs\*.log` / Chạy tách rời: app sống độc lập; đầu ra ghi vào `jobs\*.log` |
| `outbox --file x.ps1` | Run a script / Chạy một script |
| `outbox --shell cmd\|powershell '<cmd>'` | Change shell; default pwsh 7 if present, else Windows PowerShell / Đổi shell; mặc định pwsh 7 nếu có |
| `outbox --cwd <folder> '<cmd>'` | Change working folder / Đổi thư mục làm việc |
| `outbox --timeout <sec> '<cmd>'` | Stop and kill the whole tree when time is up / Ngắt và giết cả cây lệnh khi quá giờ |
| `outbox --clean-env '<cmd>'` | Use the server's environment instead / Dùng môi trường của máy chủ |
| `outbox --status` | Desktops of client and server, running count, log path / Desktop của hai bên, số lệnh đang chạy, đường dẫn nhật ký |

- Per-command log: `%LOCALAPPDATA%\AntigravityOutbox\outbox.log`. / Nhật ký từng lệnh: `%LOCALAPPDATA%\AntigravityOutbox\outbox.log`.
- When the client is cut off (Antigravity stops the command, timeout), Outbox kills the whole command tree; GUI apps opened by a command that finished normally stay alive. / Khi client bị ngắt (Antigravity dừng lệnh, hết giờ), Outbox giết cả cây lệnh; app GUI mà lệnh đã mở trước khi kết thúc bình thường thì vẫn sống.
- Message language: tray menu "Language / Ngôn ngữ", or env `OUTBOX_LANG=en|vi`. / Ngôn ngữ thông báo: menu khay "Language / Ngôn ngữ", hoặc biến `OUTBOX_LANG=en|vi`.

## Uninstall / Gỡ cài đặt

```powershell
Get-Process AntigravityOutbox -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name AntigravityOutbox -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\AntigravityOutbox' -Recurse -ErrorAction SilentlyContinue
$dir = Join-Path $env:LOCALAPPDATA 'Programs\AntigravityOutbox'
[Environment]::SetEnvironmentVariable('Path', ((([Environment]::GetEnvironmentVariable('Path', 'User')) -split ';' | Where-Object { $_ -and $_ -ne $dir }) -join ';'), 'User')
$g = Join-Path $HOME '.gemini\GEMINI.md'
if (Test-Path $g) { $t = [IO.File]::ReadAllText($g); [IO.File]::WriteAllText($g, [regex]::Replace($t, '(?s)\r?\n?<!-- antigravity-outbox:start -->.*?<!-- antigravity-outbox:end -->\r?\n?', "`n"), (New-Object Text.UTF8Encoding $false)) }
Remove-Item $dir -Recurse -Force
```

## Source code (step 1 extracts this automatically) / Mã nguồn (bước 1 tự tách phần này ra)

<!-- FILE: AntigravityOutbox.cs -->
```csharp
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
```

<!-- FILE: outbox.cs -->
```csharp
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
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]
static class Client
{
    const string Magic = "AGOB2";
    const byte Out = 1, Err = 2, Note = 3, Exit = 4, StdinData = 5, StdinEof = 6;

    [DllImport("kernel32")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32")] static extern bool IsProcessInJob(IntPtr proc, IntPtr job, out bool result);
    [DllImport("user32")] static extern IntPtr GetThreadDesktop(uint tid);
    [DllImport("user32")] static extern IntPtr GetProcessWindowStation();
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h, int index, StringBuilder buf, int len, out int needed);

    static string ObjName(IntPtr h)
    {
        var sb = new StringBuilder(256); int n;
        return GetUserObjectInformation(h, 2, sb, sb.Capacity * 2, out n) ? sb.ToString() : "?";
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
            Say(T("outbox: cannot connect to Antigravity Outbox (", "outbox: không kết nối được Antigravity Outbox (") + ex.Message.Trim() + ").\n" +
                T("        Start AntigravityOutbox.exe on this PC (icon in the system tray). The command was NOT run.\n",
                  "        Hãy mở AntigravityOutbox.exe trên máy (biểu tượng ở khay hệ thống). Lệnh CHƯA được chạy.\n"));
            return 125;
        }

        var bw = new BinaryWriter(pipe, new UTF8Encoding(false));
        bw.Write(Magic); bw.Write(op); bw.Write(cwd); bw.Write(shell); bw.Write(cmd);
        if (cleanEnv) bw.Write(-1);
        else
        {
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
```
