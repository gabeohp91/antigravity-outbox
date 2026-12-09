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

Every `run_command` of Antigravity (App, IDE and the `agy` CLI) runs inside **exebox**: a Job Object that kills child processes when the command ends, and in many versions also a hidden desktop `WinSta0\exebox-*` (`agy` 1.5.27 uses the real desktop but still kills child processes). Exebox is not the Terminal Sandbox: turning the sandbox off does not remove exebox. Consequences (the last two and the first one only on the hidden desktop):
- GUI apps started by a command never appear on screen.
- Apps are killed when the command ends.
- COM `GetActiveObject` fails with `MK_E_UNAVAILABLE`.
- Commands cannot see the user's real windows.

Mọi lệnh `run_command` của Antigravity (App, IDE và CLI `agy`) đều chạy trong **exebox**: một Job Object giết tiến trình con khi lệnh kết thúc, và ở nhiều phiên bản còn thêm một desktop ẩn `WinSta0\exebox-*` (`agy` 1.5.27 chạy trên desktop thật nhưng vẫn giết tiến trình con). Exebox khác với Terminal Sandbox: tắt sandbox thì exebox vẫn còn. Hệ quả (ý đầu và hai ý cuối chỉ xảy ra trên desktop ẩn):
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
3. turns on start-with-Windows and automatic reopening (task `AntigravityOutbox-Watchdog`), creates a Start menu shortcut and adds the folder to the user PATH,
4. starts the server through Task Scheduler (started directly from inside exebox, the server would be trapped in exebox).

Thay `<FULL PATH OF THIS FILE>` bằng đường dẫn của chính tệp md này, rồi chạy khối lệnh dưới đây trong **một** lần `run_command` (PowerShell). Khối lệnh:
1. tách mã nguồn ở cuối tệp ra,
2. biên dịch vào `%LOCALAPPDATA%\Programs\AntigravityOutbox`,
3. bật khởi động cùng Windows và tự mở lại khi bị tắt (tác vụ `AntigravityOutbox-Watchdog`), tạo lối tắt trong Start và thêm thư mục cài vào PATH người dùng,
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
Unregister-ScheduledTask -TaskName 'AntigravityOutbox-Watchdog' -Confirm:$false -ErrorAction SilentlyContinue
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
$w = Start-Process -FilePath "$dir\AntigravityOutbox.exe" -ArgumentList '--watchdog-on' -Wait -PassThru
if ($w.ExitCode) { throw 'Creating the AntigravityOutbox-Watchdog task failed' }
Start-ScheduledTask -TaskName 'AntigravityOutbox-Watchdog'
$lnk = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'Antigravity Outbox.lnk'))
$lnk.TargetPath = "$dir\AntigravityOutbox.exe"; $lnk.Save()
Start-Sleep 3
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
- Start-with-Windows and automatic reopening are on. Click the tray icon, or search "Antigravity Outbox" in Start, to open the window with the switches.
- The default rule was added to `~/.gemini/GEMINI.md`, with the backup location.
- The rule only applies to **new conversations**.

Báo bốn việc:
- Đã cài ở `%LOCALAPPDATA%\Programs\AntigravityOutbox`.
- Đã bật khởi động cùng Windows và tự mở lại khi bị tắt. Bấm biểu tượng ở khay, hoặc tìm "Antigravity Outbox" trong Start, để mở cửa sổ có các công tắc.
- Quy tắc mặc định đã được thêm vào `~/.gemini/GEMINI.md`, kèm vị trí bản sao lưu.
- Quy tắc chỉ áp dụng cho **hội thoại mới**.

## Rule block for GEMINI.md / Khối quy tắc đưa vào GEMINI.md

<!-- RULE: GEMINI.md -->
````markdown
<!-- antigravity-outbox:start -->
## Antigravity Outbox: run commands outside exebox (default) / chạy lệnh ngoài exebox (mặc định)

- Antigravity's `run_command` runs inside exebox: a job that kills child processes when the command ends, and in many versions also a hidden desktop `WinSta0\exebox-*` (still there with the Terminal Sandbox off). So GUI apps do not survive into the next command; on the hidden desktop they never show and COM `GetActiveObject` fails with `MK_E_UNAVAILABLE`.
  `run_command` của Antigravity chạy trong exebox: job giết tiến trình con khi lệnh kết thúc, và ở nhiều phiên bản còn thêm desktop ẩn `WinSta0\exebox-*` (tắt Terminal Sandbox vẫn còn). Vì vậy app GUI không sống sang lệnh sau; trên desktop ẩn thì app không hiện và COM `GetActiveObject` lỗi `MK_E_UNAVAILABLE`.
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
Unregister-ScheduledTask -TaskName 'AntigravityOutbox-Watchdog' -Confirm:$false -ErrorAction SilentlyContinue
Get-Process AntigravityOutbox -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name AntigravityOutbox -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\AntigravityOutbox' -Recurse -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Antigravity Outbox.lnk') -ErrorAction SilentlyContinue
$dir = Join-Path $env:LOCALAPPDATA 'Programs\AntigravityOutbox'
[Environment]::SetEnvironmentVariable('Path', ((([Environment]::GetEnvironmentVariable('Path', 'User')) -split ';' | Where-Object { $_ -and $_ -ne $dir }) -join ';'), 'User')
$g = Join-Path $HOME '.gemini\GEMINI.md'
if (Test-Path $g) { $t = [IO.File]::ReadAllText($g); [IO.File]::WriteAllText($g, [regex]::Replace($t, '(?s)\r?\n?<!-- antigravity-outbox:start -->.*?<!-- antigravity-outbox:end -->\r?\n?', "`n"), (New-Object Text.UTF8Encoding $false)) }
Remove-Item $dir -Recurse -Force
```

## Source code (step 1 extracts this automatically) / Mã nguồn (bước 1 tự tách phần này ra)

<!-- FILE: AntigravityOutbox.cs -->
```csharp
{{FILE:AntigravityOutbox.cs}}
```

<!-- FILE: outbox.cs -->
```csharp
{{FILE:outbox.cs}}
```
