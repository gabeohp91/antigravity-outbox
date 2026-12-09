# Antigravity Outbox

**English** · [Tiếng Việt](#tiếng-việt) · [Changelog](CHANGELOG.md) · [Download](../../releases/latest)

Lets the AI agent in Google Antigravity open apps on your Windows PC **and keep them open**.

<img src="images/window-en.png" width="470" alt="Outbox window: three switches and the status of Antigravity">

## Why you need it

Antigravity runs each agent command inside a box called exebox. When the command ends, every app it opened is closed. Some versions also hide those apps from your screen.

Outbox runs the command outside that box, so apps such as AutoCAD, Excel or CapCut appear, stay open, and can be controlled by the agent.

## Install

1. In Antigravity, turn the **Terminal Sandbox off**.
2. Send this to the agent:

   > Read and follow this guide to install Antigravity Outbox: https://github.com/gabeohp91/antigravity-outbox/blob/main/AGENT_GUIDE.md

3. Restart Antigravity.

The agent builds Outbox from source, installs it and adds a rule to `GEMINI.md` (your file is backed up first). From then on, agents use Outbox by themselves. To update, send the same message again.

Needs Windows 10 or 11. No administrator rights.

## The window

Click the tray icon, or search for "Antigravity Outbox" in Start.

| Switch | What it does |
|---|---|
| **Accept commands from Antigravity** | Turn off to pause Outbox |
| **Start with Windows** | Opens in the tray when you sign in |
| **Reopen if it gets closed** | Brings Outbox back within about a minute |

Closing the window leaves Outbox running. **Exit** really closes it.

The lower half shows how your version of Antigravity runs commands, and warns you if something stops agents from reaching Outbox.

## Is it safe?

- Only your Windows account can send commands to Outbox. Other computers cannot.
- Commands run with your normal rights, never as administrator.
- It does not bypass the Terminal Sandbox. With the sandbox on, commands cannot reach Outbox.
- The start of every command is saved in a log on your PC.

**Agents can do more on your real desktop with Outbox, so install it only if you trust the agents you run.**

## Commands

Agents normally write these for you.

| Command | Use |
|---|---|
| `outbox '<command>'` | Run and wait for the result |
| `outbox --detach '<command>'` | Open an app or start a long job |
| `outbox --status` | Check that Outbox is working |

If you see exit code `125`, the command was not run: Outbox is closed or paused, or the sandbox is on. All options, the rule text and the **uninstall** steps are in [AGENT_GUIDE.md](AGENT_GUIDE.md).

To build it yourself, run `build.cmd`. The files in [Releases](../../releases/latest) are not code-signed, so Windows may show a warning.

[MIT License](LICENSE) © Nguyễn Duy Tùng ([duytung.vn](https://duytung.vn))

---

# Tiếng Việt

[English](#antigravity-outbox) · **Tiếng Việt** · [Nhật ký thay đổi](CHANGELOG.md) · [Tải về](../../releases/latest)

Giúp AI Agent trong Google Antigravity mở ứng dụng trên máy Windows của bạn **và giữ ứng dụng không bị tắt**.

<img src="images/window-vi.png" width="470" alt="Cửa sổ Outbox: ba công tắc và tình trạng của Antigravity">

## Vì sao cần

Antigravity chạy mỗi lệnh của agent trong một chiếc hộp tên là exebox. Lệnh xong thì mọi ứng dụng nó vừa mở đều bị đóng. Có phiên bản còn không cho ứng dụng hiện lên màn hình.

Outbox chạy lệnh ở ngoài chiếc hộp đó. Nhờ vậy AutoCAD, Excel, CapCut… hiện lên, không bị tắt, và agent điều khiển được.

## Cài đặt

1. Trong Antigravity, **tắt Terminal Sandbox**.
2. Gửi câu này cho agent:

   > Đọc và làm theo hướng dẫn này để cài Antigravity Outbox: https://github.com/gabeohp91/antigravity-outbox/blob/main/AGENT_GUIDE.md

3. Khởi động lại Antigravity.

Agent tự dựng Outbox từ mã nguồn, cài đặt và thêm một quy tắc vào `GEMINI.md` (có sao lưu tệp của bạn trước). Từ đó agent tự dùng Outbox. Muốn cập nhật, gửi lại đúng câu trên.

Cần Windows 10 hoặc 11. Không cần quyền quản trị.

## Cửa sổ điều khiển

Bấm vào biểu tượng ở khay hệ thống, hoặc tìm "Antigravity Outbox" trong Start.

| Công tắc | Tác dụng |
|---|---|
| **Nhận lệnh từ Antigravity** | Tắt để tạm dừng Outbox |
| **Khởi động cùng Windows** | Tự mở ở khay khi bạn đăng nhập |
| **Tự mở lại khi bị tắt** | Mở lại Outbox trong khoảng một phút |

Đóng cửa sổ thì Outbox vẫn chạy. Bấm **Thoát** mới tắt hẳn.

Nửa dưới cho biết phiên bản Antigravity của bạn đang chạy lệnh kiểu gì, và cảnh báo khi có thứ khiến agent không tới được Outbox.

## Có an toàn không?

- Chỉ tài khoản Windows của bạn gửi được lệnh cho Outbox. Máy khác thì không.
- Lệnh chạy bằng quyền thường của bạn, không bao giờ bằng quyền quản trị.
- Outbox không vượt qua Terminal Sandbox. Khi sandbox bật, lệnh không tới được Outbox.
- Phần đầu của mỗi lệnh được ghi vào nhật ký trên máy bạn.

**Có Outbox, agent làm được nhiều việc hơn trên màn hình thật của bạn, nên chỉ cài khi bạn tin agent mình đang dùng.**

## Các lệnh

Thường thì agent tự viết những lệnh này.

| Lệnh | Dùng khi |
|---|---|
| `outbox '<lệnh>'` | Chạy và đợi kết quả |
| `outbox --detach '<lệnh>'` | Mở ứng dụng hoặc chạy việc lâu |
| `outbox --status` | Kiểm tra Outbox có hoạt động không |

Nếu gặp mã thoát `125` thì lệnh chưa được chạy: Outbox đang tắt hoặc tạm dừng, hoặc sandbox đang bật. Mọi tuỳ chọn, nội dung quy tắc và cách **gỡ cài đặt** nằm trong [AGENT_GUIDE.md](AGENT_GUIDE.md).

Muốn tự biên dịch, chạy `build.cmd`. Tệp ở mục [Releases](../../releases/latest) chưa ký số nên Windows có thể cảnh báo.

[Giấy phép MIT](LICENSE) © Nguyễn Duy Tùng ([duytung.vn](https://duytung.vn))
