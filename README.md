# Antigravity Outbox

**English** · [Tiếng Việt](#tiếng-việt)

Run the commands of Google Antigravity's AI agent **outside exebox**, on your real Windows desktop: GUI apps actually appear and stay open, COM automation (AutoCAD, Office…) can attach to running programs, and long jobs are not killed when the command ends.

```
run_command (inside exebox) ─► outbox.exe ─► \\.\pipe\antigravity-outbox-<SID> ─► AntigravityOutbox.exe (tray, WinSta0\Default) ─► pwsh / cmd
```

- One small tray app plus one command-line client. Pure C#, compiled with the `csc.exe` that ships with Windows: no runtime, no installer, no admin rights.
- Bilingual: English and Vietnamese, following the Windows display language, switchable from the tray menu.
- Version 1.0.0 · MIT License.

## Contents

- [Why](#why)
- [How it works](#how-it-works)
- [Install](#install)
- [Usage](#usage)
- [Exit codes](#exit-codes)
- [Security model](#security-model)
- [Limitations](#limitations)
- [Build from source](#build-from-source)
- [Uninstall](#uninstall)
- [Files](#files)
- [Verified](#verified)
- [License](#license)

## Why

Every `run_command` of Antigravity (App, IDE and the `agy` CLI) runs inside **exebox**: a hidden desktop `WinSta0\exebox-<id>` plus a Windows Job Object that kills all child processes when the command finishes. Exebox is **not** the Terminal Sandbox; turning the sandbox off does not remove it, and there is no setting to disable it. As a result:

| Inside exebox | Through Outbox |
|---|---|
| GUI apps start on an invisible desktop | Apps appear on your screen |
| Apps are killed when the command ends | Apps keep running |
| `GetActiveObject` fails with `MK_E_UNAVAILABLE` (no access to running AutoCAD, Excel…) | COM attaches to the running program |
| Cannot see or control your real windows | Works on the real desktop |

MCP servers are started directly by Antigravity and are not affected by exebox; Outbox is for everything that goes through the terminal: scripts, CLIs, plugin command-line tools, app launches.

## How it works

1. `AntigravityOutbox.exe` runs in the system tray on the real desktop (`WinSta0\Default`), outside any job, and listens on a named pipe that only your Windows account can open.
2. The agent runs `outbox '<command>'` inside exebox. The client sends the command together with the current folder, **all environment variables** (`ANTIGRAVITY_*`, `PATH`, plugin shims…) and stdin.
3. The server starts `pwsh` (or `cmd` / Windows PowerShell) on the real desktop, streams stdout/stderr back live and returns the exact exit code.
4. If the client disappears (Antigravity cancels the command, timeout), the server kills the whole command tree. GUI apps opened by a command that finished normally stay alive. With `--detach`, the command is fully independent and logs to a file.

Protocol: version 2 (`AGOB2`), length-prefixed frames over the pipe; environment variables starting with `EXEBOX` and `PATH` entries pointing into exebox are dropped; `ANTIGRAVITY_OUTBOX=1.0.0` is added so a script can tell it runs through Outbox.

## Install

### Easiest: let your agent do it

Tell the AI agent in Antigravity:

> Read and follow this guide to install Antigravity Outbox: https://github.com/gabeohp91/antigravity-outbox/blob/main/AGENT_GUIDE.md

The agent downloads [`AGENT_GUIDE.md`](AGENT_GUIDE.md), compiles both programs from the source embedded in it, turns on start-with-Windows, adds `outbox` to your PATH, starts the server through Task Scheduler (so it lands on the real desktop) and adds a rule block to `~/.gemini/GEMINI.md` that makes Outbox the default way to run commands. Your existing `GEMINI.md` is backed up first. Restart Antigravity afterwards so the new PATH and rules apply.

Requirement: the Terminal Sandbox must be **off** (permission preset *Request Review* or *Turbo*).

### Manual

1. Download `AntigravityOutbox.exe` and `outbox.exe` from [Releases](../../releases) (not code-signed; SmartScreen may warn), or build them yourself (see below).
2. Put both in `%LOCALAPPDATA%\Programs\AntigravityOutbox` and add that folder to your user PATH.
3. Double-click `AntigravityOutbox.exe`, then in the tray menu tick **Start with Windows**.
4. Optional: copy the rule block from `AGENT_GUIDE.md` (section *Rule block for GEMINI.md*) into `~/.gemini/GEMINI.md`.

## Usage

| Command | Effect |
|---|---|
| `outbox '<cmd>'` | Run, wait, stream output, keep the exit code |
| `@'…'@ \| outbox -` | Read a multi-line command from stdin (best for scripts with `$variables` or quotes) |
| `outbox --detach '<cmd>'` | Start detached (GUI apps, servers, long jobs); returns the PID and a log file immediately |
| `outbox --file script.ps1` | Run a script file |
| `outbox --shell cmd '<cmd>'` | Use `cmd.exe`; `--shell powershell` = Windows PowerShell 5.1 (needed for .NET Framework COM); default is PowerShell 7 if installed |
| `outbox --cwd <folder> '<cmd>'` | Run in another folder (default: current folder) |
| `outbox --timeout <seconds> '<cmd>'` | Stop and kill the whole tree when time is up |
| `outbox --clean-env '<cmd>'` | Use the server's environment instead of forwarding the caller's |
| `outbox --status` | Show both desktops, running count, install and log paths |

Examples:

```powershell
outbox --detach 'Start-Process notepad'
outbox --shell powershell '[Runtime.InteropServices.Marshal]::GetActiveObject("AutoCAD.Application").ActiveDocument.Name'
@'
$files = Get-ChildItem $HOME\Desktop -File
$files | Sort-Object Length -Descending | Select-Object -First 5 Name, Length | Format-Table
'@ | outbox -
```

Tray menu: *Accepting commands* (pause/resume), *Open log*, *Open detached jobs folder*, *Start with Windows*, *Language / Ngôn ngữ*, *Exit*.
Logs: `%LOCALAPPDATA%\AntigravityOutbox\outbox.log` (one line per command) and `%LOCALAPPDATA%\AntigravityOutbox\jobs\*.log` (output of detached commands).
Language: tray menu, or the environment variable `OUTBOX_LANG=en|vi` for the client messages.

## Exit codes

| Code | Meaning |
|---|---|
| any | The command's own exit code |
| `125` | Outbox is not running, is paused, or the Terminal Sandbox is on: the command was **not** run |
| `126` | Lost connection to the server while the command was running |
| `124` | `--timeout` reached, the command tree was killed |
| `2` | Bad arguments (usage printed) |

## Security model

Outbox intentionally gives the agent more reach. Read this before installing.

- The pipe `\\.\pipe\antigravity-outbox-<your SID>` allows only your Windows account and explicitly denies network logons. Other users on the PC and other machines cannot connect.
- Processes in an **AppContainer** (Antigravity's Terminal Sandbox) cannot open the pipe: Outbox escapes exebox, never the sandbox. If you want the agent confined, keep the sandbox on and Outbox will refuse (exit 125).
- Commands run with your normal rights (Medium integrity), never elevated.
- Commands run on your real desktop: the rule block tells the agent not to take over mouse, keyboard or foreground unless you ask, but nothing technically prevents it. Install Outbox only if you trust the agents you run.
- Every command is logged with time, caller PID, folder and the first 400 characters.

## Limitations

- No real TTY: interactive prompts, colors and progress bars are not available (output is plain text).
- PowerShell's `$input` does not receive stdin inside Outbox; use `[Console]::In`.
- Commands that need administrator rights must be run directly (Outbox will not elevate).
- About 0.3–0.6 s overhead per command.
- Windows only (10/11, .NET Framework 4.x).

## Build from source

```powershell
git clone https://github.com/gabeohp91/antigravity-outbox
cd antigravity-outbox
.\build.cmd          # -> AntigravityOutbox.exe, outbox.exe
.\make_guide.ps1     # regenerates AGENT_GUIDE.md after editing a .cs file
```

Exit the tray app before rebuilding inside the install folder.

## Uninstall

Run the *Uninstall* block in [`AGENT_GUIDE.md`](AGENT_GUIDE.md#uninstall--gỡ-cài-đặt): it stops the server, removes the start-up entry, the PATH entry, the settings key, the rule block in `GEMINI.md` and the install folder.

## Files

| File | Purpose |
|---|---|
| `AntigravityOutbox.cs` | Tray server: pipe listener, process runner, tray menu, language |
| `outbox.cs` | Command-line client |
| `build.cmd` | Builds both exes with the Windows C# compiler |
| `AGENT_GUIDE.template.md` | Source of the agent guide (`{{FILE:…}}` placeholders) |
| `make_guide.ps1` | Generates `AGENT_GUIDE.md` from the template and the current sources |
| `AGENT_GUIDE.md` | The single file an agent needs: install steps, GEMINI.md rule block, reference, uninstall, full source |

## Verified

On Windows 11 (build 26340) with Antigravity App, IDE and `agy` CLI, December 2026:
- From real Antigravity sessions the agent used Outbox by itself to open Notepad++, AutoCAD (and attach via COM, draw a polyline, draw a 9-step foundation plan), and CapCut, all visible on the real desktop.
- 15 of 15 `ANTIGRAVITY_*` variables are forwarded; Antigravity's Google plugin CLIs (e.g. `gdrive --help`) work through Outbox exactly as they do directly.
- Inside a simulated exebox (hidden desktop + kill-on-close job): the guide's install block lands the server on `WinSta0\Default`, `--timeout` kills the whole tree, an idle open stdin does not hang.

## License

[MIT](LICENSE) © Nguyễn Duy Tùng ([duytung.vn](https://duytung.vn))

---

# Tiếng Việt

[English](#antigravity-outbox) · **Tiếng Việt**

Đưa lệnh của AI Agent trong Google Antigravity **ra khỏi exebox** để chạy trên desktop Windows thật: app GUI hiện lên và không bị tắt, tự động hoá COM (AutoCAD, Office…) gắn được vào chương trình đang mở, việc chạy lâu không bị giết khi lệnh kết thúc.

```
run_command (trong exebox) ─► outbox.exe ─► \\.\pipe\antigravity-outbox-<SID> ─► AntigravityOutbox.exe (khay, WinSta0\Default) ─► pwsh / cmd
```

- Một app nhỏ ở khay hệ thống cộng một client dòng lệnh. Viết bằng C# thuần, biên dịch bằng `csc.exe` có sẵn trong Windows: không cần runtime, bộ cài hay quyền quản trị.
- Song ngữ Anh – Việt, mặc định theo ngôn ngữ hiển thị của Windows, đổi được trong menu khay.
- Phiên bản 1.0.0 · Giấy phép MIT.

## Mục lục

- [Vì sao cần](#vì-sao-cần)
- [Cách hoạt động](#cách-hoạt-động)
- [Cài đặt](#cài-đặt)
- [Cách dùng](#cách-dùng)
- [Mã thoát](#mã-thoát)
- [Mô hình bảo mật](#mô-hình-bảo-mật)
- [Giới hạn](#giới-hạn)
- [Biên dịch từ mã nguồn](#biên-dịch-từ-mã-nguồn)
- [Gỡ cài đặt](#gỡ-cài-đặt)
- [Các tệp](#các-tệp)
- [Đã kiểm chứng](#đã-kiểm-chứng)
- [Giấy phép](#giấy-phép)

## Vì sao cần

Mọi `run_command` của Antigravity (App, IDE và CLI `agy`) đều chạy trong **exebox**: một desktop ẩn `WinSta0\exebox-<id>` cộng với một Job Object của Windows, job này giết mọi tiến trình con khi lệnh xong. Exebox **không phải** Terminal Sandbox: tắt sandbox thì exebox vẫn còn, và không có cài đặt nào để tắt nó. Hệ quả:

| Trong exebox | Qua Outbox |
|---|---|
| App GUI mở trên desktop vô hình | App hiện trên màn hình của bạn |
| App bị giết khi lệnh kết thúc | App tiếp tục chạy |
| `GetActiveObject` lỗi `MK_E_UNAVAILABLE` (không gắn được vào AutoCAD, Excel… đang mở) | COM gắn được vào chương trình đang chạy |
| Không thấy, không điều khiển được cửa sổ thật | Làm việc trên desktop thật |

MCP server do Antigravity mở trực tiếp nên không bị exebox ảnh hưởng. Outbox dành cho mọi thứ đi qua terminal: script, CLI, công cụ dòng lệnh của plugin, mở ứng dụng.

## Cách hoạt động

1. `AntigravityOutbox.exe` chạy ở khay hệ thống trên desktop thật (`WinSta0\Default`), ngoài mọi job, và lắng nghe trên một named pipe mà chỉ tài khoản Windows của bạn mở được.
2. Agent chạy `outbox '<lệnh>'` trong exebox. Client gửi lệnh kèm thư mục hiện tại, **toàn bộ biến môi trường** (`ANTIGRAVITY_*`, `PATH`, shim của plugin…) và stdin.
3. Máy chủ mở `pwsh` (hoặc `cmd` / Windows PowerShell) trên desktop thật, truyền stdout/stderr về theo thời gian thực và trả đúng mã thoát.
4. Nếu client biến mất (Antigravity huỷ lệnh, hết giờ), máy chủ giết cả cây lệnh. App GUI mà một lệnh đã mở trước khi kết thúc bình thường thì vẫn sống. Với `--detach`, lệnh hoàn toàn độc lập và ghi đầu ra vào tệp log.

Giao thức: phiên bản 2 (`AGOB2`), các khung có tiền tố độ dài qua pipe. Máy chủ bỏ các biến bắt đầu bằng `EXEBOX` và các mục `PATH` trỏ vào exebox, rồi thêm `ANTIGRAVITY_OUTBOX=1.0.0` để script biết mình đang chạy qua Outbox.

## Cài đặt

### Dễ nhất: để agent tự làm

Gửi cho AI Agent trong Antigravity:

> Đọc và làm theo hướng dẫn này để cài Antigravity Outbox: https://github.com/gabeohp91/antigravity-outbox/blob/main/AGENT_GUIDE.md

Agent sẽ tự làm các việc sau:
- Tải [`AGENT_GUIDE.md`](AGENT_GUIDE.md), rồi biên dịch hai chương trình từ mã nguồn nằm sẵn trong tệp.
- Bật khởi động cùng Windows và thêm `outbox` vào PATH.
- Khởi động máy chủ qua Task Scheduler để nó chạy trên desktop thật.
- Sao lưu `~/.gemini/GEMINI.md` hiện có, rồi thêm khối quy tắc đặt Outbox làm đường chạy lệnh mặc định.

Sau khi cài, khởi động lại Antigravity để PATH và quy tắc mới có hiệu lực.

Yêu cầu: Terminal Sandbox phải **tắt** (preset quyền *Request Review* hoặc *Turbo*).

### Cài tay

1. Tải `AntigravityOutbox.exe` và `outbox.exe` ở mục [Releases](../../releases). Exe chưa ký số nên SmartScreen có thể cảnh báo. Hoặc tự biên dịch (xem bên dưới).
2. Đặt cả hai vào `%LOCALAPPDATA%\Programs\AntigravityOutbox` và thêm thư mục đó vào PATH người dùng.
3. Nhấp đúp `AntigravityOutbox.exe`, rồi trong menu khay đánh dấu **Khởi động cùng Windows**.
4. Tuỳ chọn: chép khối quy tắc trong `AGENT_GUIDE.md` (mục *Khối quy tắc đưa vào GEMINI.md*) vào `~/.gemini/GEMINI.md`.

## Cách dùng

| Lệnh | Tác dụng |
|---|---|
| `outbox '<lệnh>'` | Chạy, đợi xong, truyền đầu ra dần, giữ nguyên mã thoát |
| `@'…'@ \| outbox -` | Đọc lệnh nhiều dòng từ stdin (hợp với script có `$biến` hoặc dấu nháy) |
| `outbox --detach '<lệnh>'` | Chạy tách rời (app GUI, server, việc lâu); trả về ngay PID và tệp log |
| `outbox --file script.ps1` | Chạy một tệp script |
| `outbox --shell cmd '<lệnh>'` | Dùng `cmd.exe`; `--shell powershell` là Windows PowerShell 5.1 (cần cho COM của .NET Framework); mặc định là PowerShell 7 nếu có |
| `outbox --cwd <thư mục> '<lệnh>'` | Chạy ở thư mục khác (mặc định: thư mục hiện tại) |
| `outbox --timeout <giây> '<lệnh>'` | Ngắt và giết cả cây lệnh khi quá giờ |
| `outbox --clean-env '<lệnh>'` | Dùng môi trường của máy chủ thay vì mang theo môi trường của lệnh gốc |
| `outbox --status` | Xem desktop của hai bên, số lệnh đang chạy, đường dẫn cài đặt và nhật ký |

Ví dụ: xem phần tiếng Anh ở trên, các lệnh dùng y hệt.

- **Menu khay:** *Đang nhận lệnh* (tạm dừng / bật lại), *Mở nhật ký*, *Mở thư mục lệnh chạy tách rời*, *Khởi động cùng Windows*, *Language / Ngôn ngữ*, *Thoát*.
- **Nhật ký:**
  - `%LOCALAPPDATA%\AntigravityOutbox\outbox.log`: mỗi lệnh một dòng.
  - `%LOCALAPPDATA%\AntigravityOutbox\jobs\*.log`: đầu ra của các lệnh chạy tách rời.
- **Ngôn ngữ:** đổi trong menu khay. Riêng thông báo của client có thể đặt bằng biến môi trường `OUTBOX_LANG=en|vi`.

## Mã thoát

| Mã | Ý nghĩa |
|---|---|
| bất kỳ | Mã thoát của chính lệnh |
| `125` | Outbox chưa chạy, đang tạm dừng, hoặc Terminal Sandbox đang bật: lệnh **chưa** được chạy |
| `126` | Mất kết nối với máy chủ khi lệnh đang chạy |
| `124` | Hết thời gian `--timeout`, đã giết cả cây lệnh |
| `2` | Sai tham số (có in cách dùng) |

## Mô hình bảo mật

Outbox cố ý cho agent làm được nhiều hơn. Hãy đọc phần này trước khi cài.

- Pipe `\\.\pipe\antigravity-outbox-<SID của bạn>` chỉ cho phép tài khoản Windows của bạn và chặn rõ đăng nhập qua mạng. Người dùng khác trên máy và máy khác không kết nối được.
- Tiến trình trong **AppContainer** (Terminal Sandbox của Antigravity) không mở được pipe: Outbox chỉ thoát exebox, không bao giờ xuyên qua sandbox. Muốn giữ agent trong rào, cứ bật sandbox, Outbox sẽ từ chối với mã 125.
- Lệnh chạy bằng quyền thường của bạn (integrity Medium), không bao giờ nâng quyền.
- Lệnh chạy trên desktop thật của bạn. Khối quy tắc dặn agent không chiếm chuột, bàn phím hay tiền cảnh khi bạn không yêu cầu, nhưng về kỹ thuật không có gì ngăn việc đó. Chỉ cài Outbox khi bạn tin các agent đang chạy trên máy.
- Mỗi lệnh đều được ghi nhật ký: thời điểm, PID bên gọi, thư mục và 400 ký tự đầu của lệnh.

## Giới hạn

- Không có TTY thật: không có câu hỏi tương tác, màu hay thanh tiến trình; đầu ra là văn bản thuần.
- Biến `$input` của PowerShell không nhận stdin trong Outbox; hãy dùng `[Console]::In`.
- Lệnh cần quyền quản trị phải chạy thẳng, vì Outbox không nâng quyền.
- Mỗi lệnh chậm thêm khoảng 0,3–0,6 giây.
- Chỉ chạy trên Windows 10/11 có .NET Framework 4.x.

## Biên dịch từ mã nguồn

```powershell
git clone https://github.com/gabeohp91/antigravity-outbox
cd antigravity-outbox
.\build.cmd          # -> AntigravityOutbox.exe, outbox.exe
.\make_guide.ps1     # tạo lại AGENT_GUIDE.md sau khi sửa tệp .cs
```

Nếu biên dịch ngay trong thư mục cài, hãy thoát app ở khay trước.

## Gỡ cài đặt

Chạy khối *Gỡ cài đặt* trong [`AGENT_GUIDE.md`](AGENT_GUIDE.md#uninstall--gỡ-cài-đặt). Khối này:
- dừng máy chủ,
- xoá mục khởi động cùng Windows, mục PATH và khoá cài đặt,
- xoá khối quy tắc trong `GEMINI.md`,
- xoá thư mục cài.

## Các tệp

| Tệp | Vai trò |
|---|---|
| `AntigravityOutbox.cs` | Máy chủ ở khay: nghe pipe, chạy tiến trình, menu khay, ngôn ngữ |
| `outbox.cs` | Client dòng lệnh |
| `build.cmd` | Biên dịch hai exe bằng trình biên dịch C# của Windows |
| `AGENT_GUIDE.template.md` | Khuôn của hướng dẫn cho agent (có chỗ giữ `{{FILE:…}}`) |
| `make_guide.ps1` | Tạo `AGENT_GUIDE.md` từ khuôn và mã nguồn hiện tại |
| `AGENT_GUIDE.md` | Tệp duy nhất agent cần: các bước cài, khối quy tắc GEMINI.md, tra cứu, gỡ cài, mã nguồn đầy đủ |

## Đã kiểm chứng

Kiểm trên Windows 11 (bản dựng 26340) với Antigravity App, IDE và CLI `agy`, tháng 12/2026:
- **Trong phiên Antigravity thật:** agent tự dùng Outbox để mở các app sau, tất cả đều hiện trên desktop thật:
  - Notepad++,
  - AutoCAD: gắn qua COM, vẽ polyline, vẽ mặt bằng móng 9 bước,
  - CapCut.
- **Biến môi trường:** chuyển đủ 15/15 biến `ANTIGRAVITY_*`. CLI của các plugin Google trong Antigravity (ví dụ `gdrive --help`) chạy qua Outbox y như chạy thẳng.
- **Trong exebox giả lập** (desktop ẩn cộng job giết khi đóng):
  - khối cài đặt của hướng dẫn đưa máy chủ về đúng `WinSta0\Default`,
  - `--timeout` giết sạch cả cây lệnh,
  - stdin để mở mà không gửi gì cũng không làm treo lệnh.

## Giấy phép

[MIT](LICENSE) © Nguyễn Duy Tùng ([duytung.vn](https://duytung.vn))
