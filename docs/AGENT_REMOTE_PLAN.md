# AIO Agent — Remote Management Plan / Kế hoạch quản trị từ xa

> Status: **Phase 1 prototype on branch only — do not merge/deploy to user machines yet.**
> Trạng thái: **prototype Phase 1 trên nhánh — chưa merge/chưa triển khai máy user.**

## English

### Goal
Install a small agent on a user PC (with consent), see inventory/license/health in an admin page like the screenshot (LAN/VPN), remotely customize policy, uninstall apps, and uninstall the agent itself — without creating an unauthenticated remote-code-execution hole.

### Non-negotiable security design
1. **Consent first**: installer shows exactly what is collected/controlled, requires local admin + explicit checkbox/flag, writes a local consent record; user can pause/uninstall locally at any time. No silent install.
2. **Outbound only**: agent polls the server over HTTPS (LAN/VPN, e.g. Tailscale/WireGuard). No listening port on the user PC, nothing exposed to the internet.
3. **Enrollment**: admin creates a one-time, short-lived (15 min) enrollment code per machine/group; agent exchanges it once for a per-device token. Server stores only a SHA-256 hash of the token; token is revocable per device.
4. **Admin auth**: admin page requires login + strong password (later MFA/SSO); admin token never stored in plain `sessionStorage` long-term — HttpOnly cookie / short session. Every action is audit-logged (who, machine, command, result).
5. **Allowlisted commands only — never arbitrary shell/PowerShell**: `inventory_now`, `list_apps`, `license_status`, `disk_health` (power-on hours/wear), `set_policy` (allowlisted keys only), `uninstall_app` (exact catalog app id), `update_agent` (signed package), `uninstall_agent`. Server rejects anything else; agent re-validates.
6. **Command safety**: each command has id, expiry, nonce; agent ignores expired/replayed ids. Destructive actions (`uninstall_app`, `uninstall_agent`) need admin confirm + reason, and Phase 1 is **dry-run only** (reports what would happen).
7. **Policy customize**: allowlisted keys only (`block_install`, `inventory_interval_min`, `collect_license`, `collect_disk_health`) with typed ranges; unknown keys rejected.
8. **Data minimization**: hostname, user, OS, RAM, apps, license status, disk health. No files, no screenshots, no keystrokes, no browser data. Serials masked.
9. **Updates**: signed packages only, hash verified, rollback kept. Kill switch: revoke device token / disable group on server; agent stops polling when revoked.

### Phases
- **Phase 1 (this branch)**: plan + isolated prototype (`agent/`): enrollment/token hash, allowlist + policy validation, dry-run uninstall, audit log, consent-gated install/uninstall PowerShell scripts, unit tests. No app UI change, no real remote execution.
- **Phase 2**: real Windows agent service (C#), HTTPS server + admin UI (machine list, tabs Overview/Software/License/Send command/History/Log like screenshot), signed installer, DPAPI token storage.
- **Phase 3**: real `uninstall_app` via catalog uninstallers with confirm + restore-point prompt, policy enforcement (block install), agent self-update, MFA/SSO, alerting.
- **Phase 4**: fleet reports, groups/tags, scheduled inventory, export; optional AiSOC correlation.

### Disk health in inventory
`disk_health` reports per drive: model, bus/media, power-on hours, power cycles, SSD wear used %, temperature, spare %, media errors — from NVMe Health Log / ATA SMART / Windows reliability counters, **honest `N/A` + reason** when the bus/bridge does not expose it. HDD wear is `N/A (not applicable)`.

## Tiếng Việt

### Mục tiêu
Cài agent nhỏ lên máy user (có đồng ý), xem inventory/license/sức khỏe trên trang admin như ảnh chụp (LAN/VPN), tùy chỉnh policy từ xa, gỡ app, và gỡ chính agent — mà không tạo lỗ hổng chạy code từ xa không xác thực.

### Thiết kế bảo mật bắt buộc
1. **Đồng ý trước**: installer hiện rõ thu thập/điều khiển gì, cần admin local + xác nhận rõ ràng, ghi hồ sơ đồng ý tại máy; user tạm dừng/gỡ local bất cứ lúc nào. Không cài lén.
2. **Chỉ kết nối ra**: agent poll server qua HTTPS (LAN/VPN như Tailscale/WireGuard). Không mở port nghe trên máy user, không phơi ra internet.
3. **Enrollment**: admin tạo mã một lần, ngắn hạn (15 phút) cho từng máy/nhóm; agent đổi mã lấy token riêng từng máy. Server chỉ lưu hash SHA-256 của token; thu hồi được từng máy.
4. **Xác thực admin**: trang admin cần đăng nhập + mật khẩu mạnh (sau này MFA/SSO); không lưu admin token dài hạn dạng plain trong `sessionStorage` — cookie HttpOnly/session ngắn. Mọi thao tác ghi audit (ai, máy, lệnh, kết quả).
5. **Chỉ lệnh allowlist — không bao giờ shell/PowerShell tùy ý**: `inventory_now`, `list_apps`, `license_status`, `disk_health` (giờ bật nguồn/hao mòn), `set_policy` (chỉ key cho phép), `uninstall_app` (đúng app id trong catalog), `update_agent` (gói có chữ ký), `uninstall_agent`. Server từ chối lệnh khác; agent kiểm tra lại.
6. **An toàn lệnh**: mỗi lệnh có id, hạn, nonce; agent bỏ qua lệnh hết hạn/trùng. Hành động phá hủy (`uninstall_app`, `uninstall_agent`) cần admin xác nhận + lý do, Phase 1 chỉ **dry-run** (báo sẽ làm gì).
7. **Tùy chỉnh policy**: chỉ key cho phép (`block_install`, `inventory_interval_min`, `collect_license`, `collect_disk_health`) với kiểu/khoảng hợp lệ; key lạ bị từ chối.
8. **Tối thiểu dữ liệu**: hostname, user, OS, RAM, app, license, sức khỏe đĩa. Không file, không chụp màn hình, không phím, không dữ liệu trình duyệt. Serial che.
9. **Cập nhật**: chỉ gói có chữ ký, kiểm hash, giữ rollback. Kill switch: thu hồi token máy/tắt nhóm trên server; agent ngừng poll khi bị thu hồi.

### Các phase
- **Phase 1 (nhánh này)**: kế hoạch + prototype tách riêng (`agent/`): enrollment/hash token, allowlist + kiểm policy, gỡ app dry-run, audit log, script cài/gỡ PowerShell có cổng đồng ý, unit test. Không đổi UI app, không thực thi từ xa thật.
- **Phase 2**: agent service Windows thật (C#), server HTTPS + admin UI (danh sách máy, tab Tổng quan/Phần mềm/License/Gửi lệnh/Lịch sử/Nhật ký như ảnh), installer có chữ ký, lưu token DPAPI.
- **Phase 3**: `uninstall_app` thật qua uninstaller catalog + xác nhận + nhắc restore point, thực thi policy (cấm cài app), tự cập nhật agent, MFA/SSO, cảnh báo.
- **Phase 4**: báo cáo fleet, nhóm/tag, inventory định kỳ, export; tùy chọn tương quan AiSOC.

### Sức khỏe đĩa trong inventory
`disk_health` báo từng ổ: model, bus/media, giờ bật nguồn, số lần cấp điện, % hao mòn SSD, nhiệt độ, % block dự phòng, lỗi media — từ NVMe Health Log / ATA SMART / Windows reliability counters, **`N/A` trung thực + lý do** khi bus/bridge không công khai. HDD wear là `N/A (không áp dụng)`.
