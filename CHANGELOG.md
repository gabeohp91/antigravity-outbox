# Changelog / Nhật ký thay đổi

## 1.1.0 (2026-12-09)

### English

**New**
- A control window with three switches: accept commands, start with Windows, reopen if closed.
- Outbox reopens by itself within about a minute if something closes it. Choosing Exit still closes it.
- If Outbox is closed when an agent sends a command, it opens and runs that command instead of failing.
- Outbox checks how each Antigravity version runs commands, and shows the result in the window.
- A warning when the `GEMINI.md` rule is missing, the Terminal Sandbox is on, or `outbox` is not on PATH. A lost rule can be restored with one button.

**Changed**
- Pause is remembered after Outbox restarts.
- Crashes and Windows sign-outs are written to the log.
- The install guide also sets up automatic reopening and a Start menu shortcut.

**Antigravity compatibility**
- `agy` 1.5.26 runs commands on a hidden desktop. `agy` 1.5.27 uses the real desktop but still closes child apps when a command ends, so Outbox is still needed.

### Tiếng Việt

**Mới**
- Cửa sổ điều khiển với ba công tắc: nhận lệnh, khởi động cùng Windows, tự mở lại khi bị tắt.
- Outbox tự mở lại trong khoảng một phút nếu bị tắt. Bấm Thoát thì vẫn tắt hẳn.
- Nếu Outbox đang tắt mà agent gửi lệnh, nó tự mở và chạy lệnh đó thay vì báo lỗi.
- Outbox tự đo cách từng phiên bản Antigravity chạy lệnh và hiện kết quả trong cửa sổ.
- Cảnh báo khi mất quy tắc trong `GEMINI.md`, khi Terminal Sandbox bật, hoặc khi `outbox` không có trong PATH. Quy tắc bị mất có thể khôi phục bằng một nút.

**Thay đổi**
- Trạng thái tạm dừng được nhớ sau khi Outbox mở lại.
- Nhật ký ghi lại lỗi sập và lúc Windows đăng xuất.
- Hướng dẫn cài đặt bật luôn phần tự mở lại và tạo lối tắt trong Start.

**Tương thích với Antigravity**
- `agy` 1.5.26 chạy lệnh trên desktop ẩn. `agy` 1.5.27 chạy trên desktop thật nhưng vẫn đóng app con khi lệnh xong, nên vẫn cần Outbox.

## 1.0.0 (2026-12-05)

- First public release: tray app, `outbox` command, English and Vietnamese.
- Bản công khai đầu tiên: app ở khay, lệnh `outbox`, tiếng Anh và tiếng Việt.
