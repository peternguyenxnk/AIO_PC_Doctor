# Kiểm kê giao diện AIO_PC_Doctor

**154 mục nghiệp vụ trong 12 mục điều hướng** · gồm Nâng cao và phần chuẩn bị Cloud cục bộ. Ba trang Ctrl+K được ghi riêng.

Mỗi dòng tính một màn hình nghiệp vụ hoặc một kịch bản có quy trình riêng. Các nút, tiêu chí CIS, lệnh, mã lỗi và tùy chọn trong màn hình được liệt kê bên dưới. Các lối tắt dùng chung được ghi riêng. Tên rút gọn trong demo có thể khác nhãn gốc. Phạm vi là mã nguồn, chưa kiểm tra runtime Windows.

## Tổng quan · 1

### 001 ·  Sức khỏe hệ thống

[AIO_PC_Doctor/Controls/OverviewPanel.cs](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L350)

- Quick Cleanup · [363](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L363)
- Làm mới · [368](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L368)
- Pause · [372](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L372)
- Xử lý sự cố · [379](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L379)
- Điểm khôi phục · [380](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L380)
- Bảo mật · [381](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L381)
- Mở Chẩn đoán · [400](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L400)
- Mở Máy quét YARA · [401](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L401)
- Mở Danh sách CIS · [402](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L402)
- Mở Khôi phục & Hoàn tác · [403](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L403)
- Mở Mạng > Giám sát · [404](../AIO_PC_Doctor/Controls/OverviewPanel.cs#L404)

### Ctrl+K ·  Công cụ IT nhanh

[AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L96)

- Xuất ZIP (dịch / gom thủ công)
- Sửa kẹt máy in (dịch / gom thủ công)
- Làm mới DNS (dịch / gom thủ công)
- Kiểm tra Domain & GPO (dịch / gom thủ công)
- Dọn cache Teams (dịch / gom thủ công)

### Ctrl+K ·  Hồ sơ máy

[AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L150)

- 1. Xuất Hồ sơ Máy (.json) · [166](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L166)
- 2. Nạp & Xem trước Dry-Run · [167](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L167)
- 3. Áp dụng Thay đổi (An toàn) · [168](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L168)

### Ctrl+K ·  So sánh baseline

[AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L190)

- Lưu Trạng thái Làm Baseline · [215](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L215)
- So sánh Lệch chuẩn ngay · [216](../AIO_PC_Doctor/Forms/HelpdeskQuickToolsForm.cs#L216)

## Kịch bản IT · 18

### 002 · Playbook Mất internet

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L155)

- Kiểm tra cơ bản
- Chạy chẩn đoán mạng
- Xóa cache DNS, rồi xin lại IP
- Reset Winsock/TCP-IP (cuối cùng)
- Kiểm chứng
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 003 · Playbook Máy in ngoại tuyến

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L291)

- Kiểm tra máy in và hàng đợi (chỉ đọc)
- Kiểm tra kết nối (chỉ đọc)
- Chỉ xóa lệnh in bị kẹt (xác nhận)
- Khởi động lại Print Spooler (xác nhận, cuối cùng)
- Kiểm chứng
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 004 · Playbook Hồ sơ Outlook

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L328)

- Kiểm tra tài khoản ngoài Outlook (chỉ đọc)
- Ghi lại hồ sơ hiện tại (chỉ đọc)
- Tạo hồ sơ MỚI (xác nhận)
- Kiểm chứng gửi/nhận
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 005 · Playbook Bộ nhớ đệm Teams

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L360)

- Kiểm tra dịch vụ và Teams web (chỉ đọc)
- Thoát hẳn Teams (xác nhận)
- Đổi tên thư mục cache, không xóa (xác nhận)
- Đăng nhập và kiểm chứng
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 006 · Playbook Máy chậm

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L191)

- Đo và liệt kê mục khởi động
- Tắt, đừng xóa
- Kiểm tra đĩa và sức khỏe máy
- Kiểm chứng bằng khởi động lại
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 007 · Playbook Ổ đĩa đầy / sắp hết dung lượng

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L118)

- Đo trước khi xóa
- Dọn rác an toàn
- Tìm tệp cá nhân lớn
- Rà soát phần mềm cũ
- Kiểm chứng
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 008 · Playbook Windows Update bị kẹt

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L223)

- Đọc đúng mã lỗi
- Giải phóng dung lượng, khởi động lại
- Chạy trình khắc phục Windows Update
- Kiểm tra tệp hệ thống
- Thử lại và kiểm chứng
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 009 · Playbook Cổng đăng nhập Wi-Fi

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L393)

- Xác minh mạng (chỉ đọc)
- Kích hoạt trang cổng (chỉ đọc)
- Quên mạng và kết nối lại (xác nhận)
- Kiểm chứng
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 010 · Playbook Tin cậy miền (Domain Trust)

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L425)

- Kiểm tra cơ bản trước (chỉ đọc)
- Đọc trạng thái tin cậy (chỉ đọc)
- Sửa kênh bảo mật (xác nhận, quản trị)
- Khởi động lại và kiểm chứng đăng nhập
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 011 · Playbook Bằng chứng màn hình xanh (BSOD)

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L457)

- Ghi mã dừng (chỉ đọc)
- Kiểm tra lịch sử sự cố (chỉ đọc)
- Bảo toàn minidump (chỉ đọc)
- Ghi thay đổi gần đây (chỉ đọc)
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 012 · Playbook Nghi nhiễm mã độc

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L488)

- Ghi triệu chứng, không động vào (chỉ đọc)
- Cách ly khỏi mạng (xác nhận)
- Quét bằng Defender và YARA (quét chỉ đọc)
- Kiểm tra điểm duy trì (chỉ đọc)
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 013 · Playbook Thiết lập nhân viên mới

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L520)

- Xác nhận danh tính và tài sản (chỉ đọc)
- Cập nhật Windows và driver (xác nhận)
- Cài ứng dụng tiêu chuẩn (xác nhận)
- Kiểm tra chuẩn bảo mật (chỉ đọc)
- Kiểm tra đăng nhập của người dùng (xác nhận)
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 014 · Playbook Lỗi VPN / Remote Desktop (RDP)

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L558)

- Kiểm tra mạng nền & DNS trước (chỉ đọc)
- Kiểm tra đồng bộ giờ hệ thống (chỉ đọc)
- Làm mới DNS & kiểm tra cổng đích (xác nhận)
- Kiểm tra VPN adapter & tệp Hosts (chỉ đọc)
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 015 · Playbook CPU / RAM tăng cao bất thường (100%)

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L590)

- Ghi nhận thông số trực tiếp trước (chỉ đọc)
- Kiểm tra tiến trình chiếm I/O ổ đĩa (chỉ đọc)
- Loại trừ tiến trình đáng ngờ (chỉ đọc)
- Tắt ứng dụng khởi động thừa (xác nhận)
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 016 · Playbook Lỗi driver / thiết bị

[AIO_PC_Doctor/PlaybookHelper.cs](../AIO_PC_Doctor/PlaybookHelper.cs#L259)

- Xác định thiết bị
- Sao lưu driver hiện tại
- Chỉ cài driver chính thức
- Kiểm chứng thiết bị
- Thu thập bằng chứng
- Bắt đầu cẩm nang (kiểm tra chỉ đọc trước) · [78](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L78)
- Mở công cụ liên kết · [80](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L80)
- Đánh dấu bước xong · [82](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L82)
- Bỏ qua bước · [84](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L84)
- Xác minh kết quả · [86](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L86)
- Hướng dẫn quay lại · [88](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L88)
- Hoàn thành cẩm nang · [90](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L90)
- Bằng chứng / Báo cáo · [92](../AIO_PC_Doctor/Controls/PlaybooksPanel.cs#L92)

### 017 · Khắc phục Máy in

[AIO_PC_Doctor/Controls/TroubleshootersForm.cs](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L130)

- Chạy kiểm tra (chỉ đọc) · [134](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L134)
- Xóa hàng đợi in · [142](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L142)
- Khởi động lại spooler · [144](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L144)
- In trang thử · [146](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L146)

### 018 · Khắc phục Windows Update

[AIO_PC_Doctor/Controls/TroubleshootersForm.cs](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L217)

- Chạy kiểm tra (chỉ đọc) · [221](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L221)
- Đặt lại bộ nhớ đệm cập nhật · [229](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L229)
- Kiểm tra cập nhật ngay · [231](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L231)

### 019 · Khắc phục Crash dumps (BSOD)

[AIO_PC_Doctor/Controls/TroubleshootersForm.cs](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L282)

- Liệt kê crash dump · [286](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L286)
- Sao chép đường dẫn dump · [288](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L288)
- Mở thư mục dump · [290](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L290)
- Xuất tóm tắt... · [292](../AIO_PC_Doctor/Controls/TroubleshootersForm.cs#L292)

## Tinh chỉnh Windows · 9

### 020 ·  Tinh chỉnh chung

[AIO_PC_Doctor/ToggleCatalog.cs](../AIO_PC_Doctor/ToggleCatalog.cs#L1)

- ID quảng cáo · [56](../AIO_PC_Doctor/ToggleCatalog.cs#L56)
- Consumer Features (ứng dụng gợi ý) · [59](../AIO_PC_Doctor/ToggleCatalog.cs#L59)
- Ảnh chụp Windows Recall · [62](../AIO_PC_Doctor/ToggleCatalog.cs#L62)
- Copilot · [65](../AIO_PC_Doctor/ToggleCatalog.cs#L65)
- Search Highlights · [67](../AIO_PC_Doctor/ToggleCatalog.cs#L67)
- Tìm kiếm web trong Search taskbar · [70](../AIO_PC_Doctor/ToggleCatalog.cs#L70)
- Gợi ý trong Start Menu · [73](../AIO_PC_Doctor/ToggleCatalog.cs#L73)
- Widgets / Tin tức · [76](../AIO_PC_Doctor/ToggleCatalog.cs#L76)
- Mẹo Windows (Tips) · [78](../AIO_PC_Doctor/ToggleCatalog.cs#L78)
- Nội dung gợi ý trong Settings · [81](../AIO_PC_Doctor/ToggleCatalog.cs#L81)
- Thông báo Windows (toast) · [84](../AIO_PC_Doctor/ToggleCatalog.cs#L84)
- Ứng dụng khởi động · [89](../AIO_PC_Doctor/ToggleCatalog.cs#L89)
- Hiệu ứng trong suốt · [92](../AIO_PC_Doctor/ToggleCatalog.cs#L92)
- Hiệu ứng hình ảnh (preset giao diện) · [95](../AIO_PC_Doctor/ToggleCatalog.cs#L95)
- Lập lịch GPU phần cứng (HAGS) · [98](../AIO_PC_Doctor/ToggleCatalog.cs#L98)
- Kế hoạch nguồn High Performance · [101](../AIO_PC_Doctor/ToggleCatalog.cs#L101)
- Kế hoạch nguồn Ultimate Performance · [104](../AIO_PC_Doctor/ToggleCatalog.cs#L104)
- Ứng dụng chạy nền (toàn cục) · [107](../AIO_PC_Doctor/ToggleCatalog.cs#L107)
- Game Mode · [110](../AIO_PC_Doctor/ToggleCatalog.cs#L110)
- Xbox Game Bar · [112](../AIO_PC_Doctor/ToggleCatalog.cs#L112)
- Game DVR / ghi hình nền · [114](../AIO_PC_Doctor/ToggleCatalog.cs#L114)
- Khởi động nhanh (Fast Startup) · [117](../AIO_PC_Doctor/ToggleCatalog.cs#L117)
- Hiện phần mở rộng file · [122](../AIO_PC_Doctor/ToggleCatalog.cs#L122)
- Hiện file ẩn · [125](../AIO_PC_Doctor/ToggleCatalog.cs#L125)
- Menu chuột phải cổ điển (Windows 11) · [128](../AIO_PC_Doctor/ToggleCatalog.cs#L128)
- Ảnh thu nhỏ trong Explorer · [130](../AIO_PC_Doctor/ToggleCatalog.cs#L130)
- File gần đây trong Explorer/Start · [133](../AIO_PC_Doctor/ToggleCatalog.cs#L133)
- Ẩn watermark phiên bản trên desktop · [137](../AIO_PC_Doctor/ToggleCatalog.cs#L137)
- Bảo vệ thời gian thực Defender · [144](../AIO_PC_Doctor/ToggleCatalog.cs#L144)
- Loại trừ Defender · [147](../AIO_PC_Doctor/ToggleCatalog.cs#L147)
- Remote Desktop (máy chủ) · [150](../AIO_PC_Doctor/ToggleCatalog.cs#L150)
- Remote Assistance · [153](../AIO_PC_Doctor/ToggleCatalog.cs#L153)
- Khám phá mạng (Network Discovery) · [156](../AIO_PC_Doctor/ToggleCatalog.cs#L156)
- Chia sẻ File và Máy in · [159](../AIO_PC_Doctor/ToggleCatalog.cs#L159)
- Windows Sandbox · [162](../AIO_PC_Doctor/ToggleCatalog.cs#L162)
- Hyper-V · [165](../AIO_PC_Doctor/ToggleCatalog.cs#L165)
- WSL (Linux trên Windows) · [168](../AIO_PC_Doctor/ToggleCatalog.cs#L168)
- Developer Mode · [171](../AIO_PC_Doctor/ToggleCatalog.cs#L171)
- Truy cập lưu trữ USB · [174](../AIO_PC_Doctor/ToggleCatalog.cs#L174)
- Tạm dừng Windows Update (7 ngày) · [179](../AIO_PC_Doctor/ToggleCatalog.cs#L179)
- Kết nối đo lưu lượng (metered) · [182](../AIO_PC_Doctor/ToggleCatalog.cs#L182)
- Tự khởi động lại sau cập nhật · [185](../AIO_PC_Doctor/ToggleCatalog.cs#L185)
- Cập nhật driver qua Windows Update · [188](../AIO_PC_Doctor/ToggleCatalog.cs#L188)
- Tự phát hiện proxy (WPAD) · [190](../AIO_PC_Doctor/ToggleCatalog.cs#L190)
- Storage Sense · [193](../AIO_PC_Doctor/ToggleCatalog.cs#L193)
- Lịch sử Clipboard · [198](../AIO_PC_Doctor/ToggleCatalog.cs#L198)
- Long Paths (Win32) · [201](../AIO_PC_Doctor/ToggleCatalog.cs#L201)
- OneDrive tự khởi động · [203](../AIO_PC_Doctor/ToggleCatalog.cs#L203)
- Tắt hỗ trợ chia đôi màn hình (Windows 11) · [127](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L127)
- Bật Chế độ Compact trong Explorer (Windows 11) · [129](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L129)
- Căn chỉnh thanh Taskbar sang trái (Windows 11) · [133](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L133)
- Tắt Chat (Windows 11) · [135](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L135)
- Tắt Stickers (Windows 11) · [136](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L136)
- Tắt tự động cập nhật · [139](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L139)
- Tắt Cập nhật Microsoft Store · [140](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L140)
- Tắt dịch vụ thử nghiệm · [141](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L141)
- Tắt Windows Ink · [145](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L145)
- Tắt kiểm tra chính tả · [146](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L146)
- Tắt Clipboard đám mây · [147](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L147)
- Tắt Xbox Live · [151](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L151)
- Tắt dịch vụ đo lường · [155](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L155)
- Tắt Cortana · [156](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L156)
- Nâng cao tính riêng tư · [157](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L157)
- Tắt News and Interests · [158](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L158)
- Tắt quảng cáo trong Menu Start · [159](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L159)
- Tắt Telemetry của Edge · [160](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L160)
- Tắt Edge Discover · [161](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L161)
- Khôi phục File Explorer cũ · [164](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L164)
- Ẩn thời tiết trên thanh taskbar · [165](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L165)
- Ẩn tìm kiếm trên thanh taskbar · [166](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L166)
- Tắt My People · [167](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L167)
- Tắt kiểm tra TPM 2.0 (Windows 11) · [169](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L169)
- Tắt dịch vụ cảm biến · [170](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L170)
- Gỡ truyền tới thiết bị  · [171](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L171)
- Bật giao diện điều chỉnh âm lượng cũ · [172](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L172)
- Tắt Bảo mật Dựa trên Ảo hóa · [173](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L173)
- Khôi phục Photo Viewer cổ điển (Windows 7, Windows 8) · [174](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L174)
- Tắt Chế độ chờ hiện đại · [175](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L175)
- Tắt System Restore · [180](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L180)
- Tắt Superfetch · [181](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L181)
- Tắt Chế độ ngủ đông · [182](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L182)
- Tắt Dấu thời gian NTFS · [183](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L183)
- Tắt Search · [184](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L184)
- Tắt hệ thống đo lường · [187](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L187)
- Tắt hệ thống chia sẻ trình phát đa phương tiện · [188](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L188)
- Tắt HomeGroup · [189](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L189)
- Tắt Giao thức SMBv1 · [190](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L190)
- Tắt Giao thức SMBv2 · [191](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L191)
- Tắt OneDrive · [192](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L192)
- Tắt hệ thống đo lường của Office · [195](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L195)
- Tắt hệ thống đo lường của Mozilla Firefox · [196](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L196)
- Tắt hệ thống đo lường của Google Chrome · [197](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L197)
- Tắt đo lường của NVIDIA · [198](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L198)
- Tối ưu hiệu năng · [202](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L202)
- Hiển thị tất cả biểu tượng thông báo · [203](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L203)
- Xóa độ trễ của menu · [204](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L204)
- Tắt giới hạn mạng · [205](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L205)
- Tắt báo cáo lỗi · [206](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L206)
- Tắt kiểm tra tính tương thích · [207](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L207)
- Tắt dịch vụ In · [208](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L208)
- Tắt dịch vụ Fax · [209](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L209)
- Tắt Sticky Keys · [210](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L210)
- Tắt SmartScreen · [211](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L211)
- Bật thời gian UTC · [212](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L212)
- Tắt đo từ xa Microsoft Defender · [213](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L213)

### 021 ·  Nâng cao · /unsafe

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2830)

- Tắt HPET · [118](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L118)
- Bật Màn hình đăng nhập chi tiết · [119](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L119)
- Gỡ cài đặt OneDrive · [120](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L120)
- Bật sao lưu sổ đăng ký · [121](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L121)

### 022 ·  Sửa Registry

[AIO_PC_Doctor/Forms/MainForm.Registry.cs](../AIO_PC_Doctor/Forms/MainForm.Registry.cs#L1)

- Chọn mục phát hiện (dịch / gom thủ công)
- Sửa · [5010](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5010)
- Và còn phải khởi động lại File Explorer để lưu cài đặt · [5040](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5040)
- Trình chỉnh sửa Registry · [5054](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5054)
- Bật tất cả · [5069](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5069)
- Menu chuột phải · [5084](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5084)
- Trình quản lý tác vụ (Task Manager) · [5098](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5098)
- Dấu nhắc lệnh (Command Prompt) · [5112](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5112)
- Windows Firewall · [5126](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5126)
- Hộp thoại Run · [5140](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5140)
- Tuỳ chọn thư mục · [5154](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5154)
- Control Panel · [5168](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5168)

### 023 · Tích hợp Thêm hoặc sửa menu

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5526)

- Thêm/Chỉnh sửa · [5538](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5538)
- Chỉ hiện nếu phím SHIFT được nhấn · [5590](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5590)
- Sử dụng biểu tượng của chính chương trình đó · [5679](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5679)
- ... · [5695](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5695)
- ... · [5738](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5738)

### 024 · Tích hợp Gỡ menu

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5871)

- Làm mới · [5909](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5909)
- Xoá · [5921](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5921)
- Xoá tất cả · [5933](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5933)

### 025 · Tích hợp Menu có sẵn

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5967)

- Add "Windows Apps" · [5976](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5976)
- Add "Open with CMD" · [5993](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L5993)
- Add "Take Ownership" · [6010](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6010)
- Add "Desktop Shortcuts" · [6027](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6027)
- Add "System Shortcuts" · [6044](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6044)
- Add "System Tools" · [6061](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6061)
- Add "Power Menu" · [6078](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6078)

### 026 · Tích hợp Lệnh Run

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6122)

- Xoá · [6160](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6160)
- Làm mới · [6172](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6172)
- Tạo · [6198](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6198)
- ... · [6210](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6210)

### 027 · Tích hợp Biến hệ thống

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6293)

- Xóa · [6331](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6331)
- Làm mới · [6343](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6343)
- Thêm · [6368](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6368)

### 028 · Tích hợp Phông chữ

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6426)

- Khôi phục mặc định · [6476](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6476)
- Thiết lập làm mặc định · [6489](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6489)
- Làm mới · [6527](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L6527)

## Ứng dụng & Bản quyền · 10

### 029 ·  Tải ứng dụng

[AIO_PC_Doctor/Forms/MainForm.Apps.cs](../AIO_PC_Doctor/Forms/MainForm.Apps.cs#L1)

- Làm mới các liên kết · [3336](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3336)
- Tải xuống · [3423](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3423)
- ... · [3462](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3462)
- Mở Downloads · [3525](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3525)
- Notepad++ · [1](../feed.json#L1)
- Sublime Text · [1](../feed.json#L1)
- VS Codium · [1](../feed.json#L1)
- GitHub Desktop · [1](../feed.json#L1)
- Sublime Merge · [1](../feed.json#L1)
- WinSCP · [1](../feed.json#L1)
- Postman · [1](../feed.json#L1)
- NodeJS · [1](../feed.json#L1)
- XAMPP · [1](../feed.json#L1)
- Putty · [1](../feed.json#L1)
- Visual Studio · [1](../feed.json#L1)
- VS Code · [1](../feed.json#L1)
- Android Studio · [1](../feed.json#L1)
- Eclipse · [1](../feed.json#L1)
- Python 3 · [1](../feed.json#L1)
- Python 2 · [1](../feed.json#L1)
- Java 8 JDK · [1](../feed.json#L1)
- Mozilla Firefox · [1](../feed.json#L1)
- Mozilla Firefox ESR · [1](../feed.json#L1)
- Chromium · [1](../feed.json#L1)
- Ungoogled Chromium · [1](../feed.json#L1)
- Vivaldi · [1](../feed.json#L1)
- Brave · [1](../feed.json#L1)
- Tor Browser · [1](../feed.json#L1)
- Google Chrome · [1](../feed.json#L1)
- Microsoft Edge · [1](../feed.json#L1)
- Opera · [1](../feed.json#L1)
- Discord · [1](../feed.json#L1)
- Signal · [1](../feed.json#L1)
- Session · [1](../feed.json#L1)
- Telegram · [1](../feed.json#L1)
- Viber · [1](../feed.json#L1)
- FreeTube · [1](../feed.json#L1)
- RustDesk · [1](../feed.json#L1)
- TeamViewer · [1](../feed.json#L1)
- AnyDesk · [1](../feed.json#L1)
- Mozilla Thunderbird · [1](../feed.json#L1)
- Evernote · [1](../feed.json#L1)
- MEGAsync · [1](../feed.json#L1)
- Zoom · [1](../feed.json#L1)
- Microsoft Teams · [1](../feed.json#L1)
- OneDrive · [1](../feed.json#L1)
- qBittorrent · [1](../feed.json#L1)
- Motrix · [1](../feed.json#L1)
- Deluge · [1](../feed.json#L1)
- Steam · [1](../feed.json#L1)
- Battle.net · [1](../feed.json#L1)
- Ubisoft Connect · [1](../feed.json#L1)
- EA app · [1](../feed.json#L1)
- Epic Games · [1](../feed.json#L1)
- qView · [1](../feed.json#L1)
- Foobar2000 · [1](../feed.json#L1)
- VLC Media Player · [1](../feed.json#L1)
- PotPlayer · [1](../feed.json#L1)
- GIMP · [1](../feed.json#L1)
- Gyazo · [1](../feed.json#L1)
- Lightshot · [1](../feed.json#L1)
- Apple iTunes · [1](../feed.json#L1)
- Spotify · [1](../feed.json#L1)
- BS.Player · [1](../feed.json#L1)
- MP3 Tag · [1](../feed.json#L1)
- Audacity · [1](../feed.json#L1)
- Blender · [1](../feed.json#L1)
- OBS Studio · [1](../feed.json#L1)
- ShareX · [1](../feed.json#L1)
- Winamp · [1](../feed.json#L1)
- K-Lite Codec Pack · [1](../feed.json#L1)
- 7-zip · [1](../feed.json#L1)
- PeaZip · [1](../feed.json#L1)
- WinRAR · [1](../feed.json#L1)
- OpenShell · [1](../feed.json#L1)
- LibreOffice · [1](../feed.json#L1)
- Adobe Reader · [1](../feed.json#L1)
- SumatraPDF · [1](../feed.json#L1)
- Foxit PDF Reader · [1](../feed.json#L1)
- .NET Framework 3.5 · [1](../feed.json#L1)
- .NET Framework 4.0 · [1](../feed.json#L1)
- .NET Framework 4.5.2 · [1](../feed.json#L1)
- .NET Framework 4.7.2 · [1](../feed.json#L1)
- .NET Framework 4.8 · [1](../feed.json#L1)
- Visual C++ Redist · [1](../feed.json#L1)
- Everything · [1](../feed.json#L1)
- DirectX · [1](../feed.json#L1)
- F.lux · [1](../feed.json#L1)
- WinCDEmu · [1](../feed.json#L1)
- IObit Uninstaller · [1](../feed.json#L1)
- IObit Smart Defrag · [1](../feed.json#L1)
- IObit Software Updater · [1](../feed.json#L1)
- IObit Driver Booster · [1](../feed.json#L1)
- Revo Uninstaller · [1](../feed.json#L1)
- DDU · [1](../feed.json#L1)
- Malwarebytes · [1](../feed.json#L1)
- Rufus · [1](../feed.json#L1)
- Balena Etcher · [1](../feed.json#L1)
- TCP Optimizer · [1](../feed.json#L1)
- Wireshark · [1](../feed.json#L1)
- Bulk Crap Uninstaller · [1](../feed.json#L1)
- VirtualBox · [1](../feed.json#L1)

### 030 ·  Winget

[AIO_PC_Doctor/Controls/WingetPanel.cs](../AIO_PC_Doctor/Controls/WingetPanel.cs#L1)

- Kiểm tra winget · [209](../AIO_PC_Doctor/Controls/WingetPanel.cs#L209)
- Liệt kê bản nâng cấp · [210](../AIO_PC_Doctor/Controls/WingetPanel.cs#L210)
- Cài mục đã chọn · [211](../AIO_PC_Doctor/Controls/WingetPanel.cs#L211)
- Nâng cấp mục đã chọn · [212](../AIO_PC_Doctor/Controls/WingetPanel.cs#L212)
- Hủy · [213](../AIO_PC_Doctor/Controls/WingetPanel.cs#L213)
- Tìm kiếm · [214](../AIO_PC_Doctor/Controls/WingetPanel.cs#L214)
- Chọn tất cả · [215](../AIO_PC_Doctor/Controls/WingetPanel.cs#L215)
- Bỏ chọn · [216](../AIO_PC_Doctor/Controls/WingetPanel.cs#L216)
- Nhập danh sách chuẩn... · [217](../AIO_PC_Doctor/Controls/WingetPanel.cs#L217)
- Xuất danh sách... · [218](../AIO_PC_Doctor/Controls/WingetPanel.cs#L218)
- Cài danh sách chuẩn · [219](../AIO_PC_Doctor/Controls/WingetPanel.cs#L219)

### 031 · Bản quyền Kiểm kê phần mềm

[AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L188)

- Làm mới kiểm kê · [199](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L199)
- Xuất CSV (không khóa) · [201](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L201)

### 032 · Bản quyền Bản quyền & kích hoạt

[AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L335)

- Hiện / Ẩn khóa · [357](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L357)
- Sao chép khóa đã chọn · [359](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L359)
- Làm mới kích hoạt · [424](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L424)
- Mở cài đặt kích hoạt · [430](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L430)
- Trợ giúp kích hoạt Microsoft · [437](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L437)
- Lưu vào kho · [632](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L632)
- Hiện · [634](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L634)
- Sao chép · [636](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L636)
- Xóa · [638](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L638)

### 033 · Bản quyền Lệnh bản quyền

[AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L904)

- Kiểm tra lại ospp.vbs · [992](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L992)
- Chi tiết · [1318](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L1318)
- Sao chép · [1353](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L1353)
- Xem thông tin bản quyền · [264](../AIO_PC_Doctor/LicenseAdminHelper.cs#L264)
- Thông tin bản quyền chi tiết · [276](../AIO_PC_Doctor/LicenseAdminHelper.cs#L276)
- Hạn kích hoạt · [288](../AIO_PC_Doctor/LicenseAdminHelper.cs#L288)
- Cài khóa sản phẩm · [330](../AIO_PC_Doctor/LicenseAdminHelper.cs#L330)
- Kích hoạt Windows · [343](../AIO_PC_Doctor/LicenseAdminHelper.cs#L343)
- Gỡ khóa sản phẩm · [356](../AIO_PC_Doctor/LicenseAdminHelper.cs#L356)
- Xóa khóa khỏi registry · [368](../AIO_PC_Doctor/LicenseAdminHelper.cs#L368)
- Đặt lại bộ đếm kích hoạt (rearm) · [381](../AIO_PC_Doctor/LicenseAdminHelper.cs#L381)
- Cài lại file bản quyền · [394](../AIO_PC_Doctor/LicenseAdminHelper.cs#L394)
- Đặt máy chủ KMS · [408](../AIO_PC_Doctor/LicenseAdminHelper.cs#L408)
- Xóa máy chủ KMS · [421](../AIO_PC_Doctor/LicenseAdminHelper.cs#L421)
- Trạng thái bản quyền Office · [481](../AIO_PC_Doctor/LicenseAdminHelper.cs#L481)
- Tất cả bản quyền Office · [494](../AIO_PC_Doctor/LicenseAdminHelper.cs#L494)
- Cài khóa Office · [509](../AIO_PC_Doctor/LicenseAdminHelper.cs#L509)
- Kích hoạt Office · [522](../AIO_PC_Doctor/LicenseAdminHelper.cs#L522)
- Gỡ khóa Office (5 ký tự cuối) · [535](../AIO_PC_Doctor/LicenseAdminHelper.cs#L535)
- Đặt máy chủ KMS cho Office · [550](../AIO_PC_Doctor/LicenseAdminHelper.cs#L550)
- Đặt cổng KMS cho Office · [563](../AIO_PC_Doctor/LicenseAdminHelper.cs#L563)
- Xóa máy chủ KMS của Office · [576](../AIO_PC_Doctor/LicenseAdminHelper.cs#L576)
- Hộp thoại phiên bản Windows · [301](../AIO_PC_Doctor/LicenseAdminHelper.cs#L301)
- Hộp thoại đổi khóa sản phẩm · [314](../AIO_PC_Doctor/LicenseAdminHelper.cs#L314)
- Khóa OA3 trong firmware (CIM) · [435](../AIO_PC_Doctor/LicenseAdminHelper.cs#L435)
- Sản phẩm đang cài, khóa một phần (CIM) · [450](../AIO_PC_Doctor/LicenseAdminHelper.cs#L450)
- Phiên bản/build Windows (Get-ComputerInfo) · [464](../AIO_PC_Doctor/LicenseAdminHelper.cs#L464)

### 034 · Bản quyền Cài đặt hơn 180 ngày

[AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs](../AIO_PC_Doctor/Controls/SoftwareLicensePanel.cs#L1686)


### 035 ·  Portable Apps

[AIO_PC_Doctor/Controls/PortableAppsPanel.cs](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L1)

- Copy mục đã chọn · [127](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L127)
- Hủy · [133](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L133)
- Duyệt... · [156](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L156)
- Mở thư mục đích · [158](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L158)
- Copy không cần mạng · [392](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L392)
- Mở Cài đặt Windows · [405](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L405)
- Trang chính thức · [409](../AIO_PC_Doctor/Controls/PortableAppsPanel.cs#L409)
- UniKey · [63](../AIO_PC_Doctor/PortableAppsCatalog.cs#L63)
- EVKey · [74](../AIO_PC_Doctor/PortableAppsCatalog.cs#L74)
- 7-Zip · [86](../AIO_PC_Doctor/PortableAppsCatalog.cs#L86)
- Microsoft Pinyin · [97](../AIO_PC_Doctor/PortableAppsCatalog.cs#L97)
- Rime Weasel · [108](../AIO_PC_Doctor/PortableAppsCatalog.cs#L108)
- UltraViewer · [120](../AIO_PC_Doctor/PortableAppsCatalog.cs#L120)
- EVKey for Mac · [131](../AIO_PC_Doctor/PortableAppsCatalog.cs#L131)
- UniKey on Mac (built-in) · [143](../AIO_PC_Doctor/PortableAppsCatalog.cs#L143)
- 7-Zip for Mac · [153](../AIO_PC_Doctor/PortableAppsCatalog.cs#L153)
- macOS Pinyin · [163](../AIO_PC_Doctor/PortableAppsCatalog.cs#L163)
- Rime Squirrel · [173](../AIO_PC_Doctor/PortableAppsCatalog.cs#L173)
- Rufus · [185](../AIO_PC_Doctor/PortableAppsCatalog.cs#L185)
- SumatraPDF · [200](../AIO_PC_Doctor/PortableAppsCatalog.cs#L200)
- Notepad++ · [214](../AIO_PC_Doctor/PortableAppsCatalog.cs#L214)
- VLC media player · [228](../AIO_PC_Doctor/PortableAppsCatalog.cs#L228)
- Everything (voidtools) · [242](../AIO_PC_Doctor/PortableAppsCatalog.cs#L242)
- CPU-Z · [256](../AIO_PC_Doctor/PortableAppsCatalog.cs#L256)
- HWiNFO · [270](../AIO_PC_Doctor/PortableAppsCatalog.cs#L270)
- Malwarebytes · [284](../AIO_PC_Doctor/PortableAppsCatalog.cs#L284)
- ESET Online Scanner · [299](../AIO_PC_Doctor/PortableAppsCatalog.cs#L299)
- Macrium Reflect · [314](../AIO_PC_Doctor/PortableAppsCatalog.cs#L314)

### 036 ·  Ứng dụng đã cài

[AIO_PC_Doctor/Forms/MainForm.UninstallSoftware.cs](../AIO_PC_Doctor/Forms/MainForm.UninstallSoftware.cs#L1)

- Xuất danh sách · [513](../AIO_PC_Doctor/Forms/MainForm.UninstallSoftware.cs#L513)
- Lưu nhóm/ghi chú · [518](../AIO_PC_Doctor/Forms/MainForm.UninstallSoftware.cs#L518)
- Khôi phục ứng dụng Store đã gỡ · [2872](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2872)
- Gỡ cài đặt · [2886](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2886)
- Làm mới · [2899](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2899)
- Chỉ mục gỡ được · [2926](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2926)
- Chọn tất cả · [2941](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2941)

### 037 ·  Khởi động

[AIO_PC_Doctor/Forms/MainForm.Startup.cs](../AIO_PC_Doctor/Forms/MainForm.Startup.cs#L1)

- Chọn tất cả · [2994](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L2994)
- Bỏ chọn · [3020](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3020)
- Enable · [3034](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3034)
- Disable · [3048](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3048)
- Xoá · [3063](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3063)
- Sao lưu · [3157](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3157)
- Khôi phục · [3170](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3170)
- Làm mới · [3183](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3183)
- ↑ · [3195](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3195)

### 038 ·  Autoruns

[AIO_PC_Doctor/Controls/SuppCPanels.cs](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L180)

- Làm mới · [200](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L200)
- Tắt / Bật mục đã chọn · [205](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L205)
- Mở nhật ký sao lưu · [207](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L207)

## Khôi phục & Lịch sử · 5

### 039 · Lịch sử Hệ thống

[AIO_PC_Doctor/Controls/DashboardPanel.cs](../AIO_PC_Doctor/Controls/DashboardPanel.cs#L129)

- Làm mới lịch sử · [147](../AIO_PC_Doctor/Controls/DashboardPanel.cs#L147)
- Xuất CSV · [148](../AIO_PC_Doctor/Controls/DashboardPanel.cs#L148)

### 040 · Lịch sử Dòng thời gian quét

[AIO_PC_Doctor/Controls/DashboardPanel.cs](../AIO_PC_Doctor/Controls/DashboardPanel.cs#L174)

- Làm mới dòng thời gian · [193](../AIO_PC_Doctor/Controls/DashboardPanel.cs#L193)
- Xuất CSV · [194](../AIO_PC_Doctor/Controls/DashboardPanel.cs#L194)

### 041 · Khôi phục Hoàn tác

[AIO_PC_Doctor/Controls/RestoreUndoPanel.cs](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L117)

- Hoàn tác thay đổi đã chọn · [130](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L130)
- Hoàn tác mọi thay đổi đã ghi · [131](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L131)
- Làm mới lịch sử · [132](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L132)

### 042 · Khôi phục Mặc định toàn cục

[AIO_PC_Doctor/Controls/RestoreUndoPanel.cs](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L161)

- Xem trước điều sẽ thay đổi · [179](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L179)
- Khôi phục mặc định toàn cục… · [180](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L180)

### 043 · Khôi phục Điểm khôi phục

[AIO_PC_Doctor/Controls/RestoreUndoPanel.cs](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L203)

- Làm mới + kiểm tra trước · [216](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L216)
- Tạo điểm khôi phục · [224](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L224)
- Bật System Protection… · [240](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L240)
- Mở cài đặt System Protection · [241](../AIO_PC_Doctor/Controls/RestoreUndoPanel.cs#L241)

## Chuẩn CIS & Chính sách · 9

### 044 ·  CIS Benchmark

[AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L1)

- Quét lại · [269](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L269)
- Chọn L1 an toàn · [270](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L270)
- Điểm khôi phục · [271](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L271)
- Áp dụng mục an toàn đã chọn · [272](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L272)
- Áp dụng mục · [273](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L273)
- Khôi phục mục · [274](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L274)
- Khôi phục tất cả · [275](../AIO_PC_Doctor/Controls/CisBenchmarkPanel.cs#L275)
- Machine Inactivity Lock Limit (<= 15 min / 900s) · [131](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L131)
- Do Not Allow Anonymous Enumeration of SAM Accounts · [148](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L148)
- Do Not Allow Anonymous Enumeration of SAM & Shares · [163](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L163)
- LAN Manager Auth Level: Send NTLMv2 Only (Refuse LM & NTLM) · [178](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L178)
- UAC: Run All Administrators in Admin Approval Mode · [193](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L193)
- Disable Remote Registry Service (RemoteRegistry) · [208](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L208)
- Disable Print Spooler Service (Spooler) · [221](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L221)
- Windows Defender Firewall: Domain Profile Enabled · [234](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L234)
- Windows Defender Firewall: Private Profile Enabled · [249](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L249)
- Windows Defender Firewall: Public Profile Enabled · [264](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L264)
- Turn Off AutoPlay / AutoRun on All Drives · [279](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L279)
- Turn Off Multicast Name Resolution (LLMNR) · [295](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L295)
- Disable Legacy SMBv1 Server Protocol · [311](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L311)
- Restrict Windows Diagnostic Telemetry Data (Security/Basic) · [326](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L326)
- Ensure Defender Real-Time Protection Is Not Disabled · [342](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L342)
- Enable Potentially Unwanted Application (PUA) Blocking · [359](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L359)
- Disable Solicited Remote Assistance (fAllowToGetHelp = 0) · [375](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L375)
- Enable PowerShell Script Block Logging · [390](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L390)
- Turn Off Windows Copilot AI Assistant · [406](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L406)
- Accounts: Guest Account Status Is Disabled (read-only status) · [441](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L441)
- Audit: Force Audit Policy Subcategory Settings (Override Legacy Categories) · [455](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L455)
- Interactive Logon: Do Not Display Last Signed-In User Name · [476](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L476)
- Microsoft Network Client: Digitally Sign Communications (Always) - SMB Signing · [497](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L497)
- Microsoft Network Server: Digitally Sign Communications (Always) - SMB Signing · [513](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L513)
- Network Access: Do Not Allow Storage of Passwords/Credentials for Network Authentication · [529](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L529)
- Network Security: Do Not Store LAN Manager Hash on Next Password Change · [545](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L545)
- UAC: Admin Elevation Prompt = Prompt for Consent on the Secure Desktop (2) · [560](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L560)
- UAC: Switch to the Secure Desktop When Prompting for Elevation · [584](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L584)
- WDigest Authentication Disabled (No Plaintext Logon Credentials in Memory) · [599](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L599)
- Credential Guard Is Running (read-only status) · [621](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L621)
- Remote Desktop: Require Network Level Authentication (NLA) · [635](../AIO_PC_Doctor/CisBenchmarkHelper.cs#L635)

### 045 · Kiểm soát thực thi Phần mở rộng

[AIO_PC_Doctor/Controls/ExecutionControlPanel.cs](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L1)

- + Add Custom Target... · [161](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L161)
- Refresh Live Status · [162](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L162)
- No Pending Changes · [308](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L308)
- Reset & Unblock All · [311](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L311)
- Import JSON · [312](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L312)
- Export JSON · [313](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L313)
- .ps1 · [65](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L65)
- .psm1 · [66](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L66)
- .psd1 · [67](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L67)
- .vbs · [68](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L68)
- .vbe · [69](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L69)
- .js · [70](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L70)
- .jse · [71](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L71)
- .bat · [72](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L72)
- .cmd · [73](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L73)
- .wsf · [74](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L74)
- .wsh · [75](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L75)
- .hta · [76](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L76)
- .scr · [77](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L77)
- .reg · [78](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L78)
- .inf · [79](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L79)
- Chế độ kiểm tra (chỉ HKCU cho phần mở rộng file — kiểm tra an toàn theo người dùng) · [219](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L219)

### 046 · Kiểm soát thực thi Trình thông dịch

[AIO_PC_Doctor/Controls/ExecutionControlPanel.cs](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L1)

- + Add Custom Target... · [161](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L161)
- Refresh Live Status · [162](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L162)
- No Pending Changes · [308](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L308)
- Reset & Unblock All · [311](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L311)
- Import JSON · [312](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L312)
- Export JSON · [313](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L313)
- powershell.exe · [84](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L84)
- pwsh.exe · [85](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L85)
- cmd.exe · [86](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L86)
- wscript.exe · [87](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L87)
- cscript.exe · [88](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L88)
- mshta.exe · [89](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L89)
- rundll32.exe · [90](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L90)
- regsvr32.exe · [91](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L91)

### 047 · Kiểm soát thực thi LOLBins

[AIO_PC_Doctor/Controls/ExecutionControlPanel.cs](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L1)

- + Add Custom Target... · [161](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L161)
- Refresh Live Status · [162](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L162)
- No Pending Changes · [308](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L308)
- Reset & Unblock All · [311](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L311)
- Import JSON · [312](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L312)
- Export JSON · [313](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L313)
- certutil.exe · [96](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L96)
- bitsadmin.exe · [97](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L97)
- msbuild.exe · [98](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L98)
- installutil.exe · [99](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L99)
- reg.exe · [100](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L100)
- schtasks.exe · [101](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L101)
- wmic.exe · [102](../AIO_PC_Doctor/Controls/ExecutionControlPanel.cs#L102)

### 048 · Bảo mật Trình duyệt & tiện ích

[AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L148)

- Làm mới (chỉ đọc) · [167](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L167)
- Xuất CSV… · [168](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L168)

### 049 · Bảo mật Tài khoản & đăng nhập

[AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L206)


### 050 · Bảo mật Hướng dẫn MFA

[AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L234)


### 051 · Bảo mật BitLocker

[AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L304)

- Làm mới BitLocker (chỉ đọc) · [324](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L324)
- Xem recovery key… · [326](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L326)
- Đóng · [622](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L622)

### 052 · Bảo mật Chứng chỉ

[AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L646)

- Làm mới chứng chỉ (chỉ đọc) · [665](../AIO_PC_Doctor/Controls/BrowserAccountSecurityPanel.cs#L665)

## Quét YARA & Xóa an toàn · 5

### 053 · YARA Mục tiêu quét

[AIO_PC_Doctor/Controls/YaraScannerPanel.cs](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L233)

- Chọn thư mục… · [314](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L314)
- Chọn tệp… · [323](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L323)
- Downloads · [350](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L350)
- Temp · [356](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L356)
- Startup folders · [361](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L361)
- Refresh Processes · [366](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L366)
- Quét mục tiêu đã chọn · [418](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L418)
- Hủy · [426](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L426)

### 054 · YARA Quy tắc & engine

[AIO_PC_Doctor/Controls/YaraScannerPanel.cs](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L919)

- Duyệt… · [938](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L938)
- Tự định vị · [939](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L939)
- Tải xuống chính thức · [940](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L940)
- Làm mới quy tắc · [951](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L951)
- Nhập quy tắc (.yar)… · [952](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L952)
- Xác thực quy tắc đã chọn · [953](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L953)
- Mở thư mục rules\ · [954](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L954)

### 055 · YARA Kết quả & báo cáo

[AIO_PC_Doctor/Controls/YaraScannerPanel.cs](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L978)

- Xuất báo cáo HTML… · [988](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L988)
- Sao chép SHA-256 của mục chọn · [989](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L989)
- Mở thư mục khớp · [990](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L990)
- Cách ly file đã chọn… · [991](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L991)

### 056 · YARA Cách ly

[AIO_PC_Doctor/Controls/YaraScannerPanel.cs](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1026)

- Làm mới danh sách · [1037](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1037)
- Khôi phục mục chọn… · [1039](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1039)
- Xóa vĩnh viễn… · [1042](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1042)
- Mở thư mục cách ly · [1045](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1045)

### 057 · YARA Gói quy tắc & lịch quét

[AIO_PC_Doctor/Controls/YaraScannerPanel.cs](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1066)

- Tải gói danh mục… · [1090](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1090)
- Mở trang nguồn · [1093](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1093)
- Bật gói đã chọn · [1106](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1106)
- Tắt gói đã chọn · [1110](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1110)
- Quay lại phiên bản trước… · [1113](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1113)
- Làm mới gói · [1116](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1116)
- Nhập ZIP gói… · [1124](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1124)
- Nhập thư mục gói… · [1127](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1127)
- Quay lại quy tắc cũ… · [1129](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1129)
- Tải xuống & Nhập… · [1156](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1156)
- Tạo quét hàng tuần… · [1186](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1186)
- Xóa quét hàng tuần… · [1189](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1189)
- Kiểm tra trạng thái · [1191](../AIO_PC_Doctor/Controls/YaraScannerPanel.cs#L1191)

## Mạng & Kết nối · 21

### 058 · Công cụ mạng Kết nối hiện tại

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L148)

- Làm mới kết nối của tôi · [152](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L152)
- LAN Scanner · [156](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L156)
- Wi-Fi Analyzer · [157](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L157)
- Kết nối · [158](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L158)

### 059 · Công cụ mạng Traceroute

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L166)

- Truy vết tuyến · [171](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L171)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 060 · Công cụ mạng Tra cứu DNS

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L183)

- Tra cứu · [189](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L189)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 061 · Công cụ mạng Kiểm tra cổng

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L202)

- Kiểm tra cổng · [208](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L208)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 062 · Công cụ mạng Sửa nhanh

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L222)

- Xóa bộ nhớ đệm DNS · [226](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L226)
- Gia hạn địa chỉ IP · [228](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L228)
- Đặt lại Winsock... · [230](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L230)
- Đặt lại TCP/IP... · [232](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L232)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 063 · Công cụ mạng IP công cộng

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L256)

- Kiểm tra IP công cộng của tôi · [260](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L260)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 064 · Công cụ mạng Đo tốc độ

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L299)

- Bắt đầu kiểm tra tốc độ... · [319](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L319)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 065 · Công cụ mạng Wake-on-LAN

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L436)

- Gửi gói đánh thức · [458](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L458)
- Lưu thiết bị · [460](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L460)
- Xóa mục chọn · [462](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L462)
- Làm mới danh sách · [464](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L464)
- Hủy · [138](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L138)

### 066 · Công cụ mạng Lịch sử quét

[AIO_PC_Doctor/Controls/NetworkToolsPanel.cs](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L589)

- Làm mới lịch sử · [593](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L593)
- Xuất CSV... · [595](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L595)
- Xóa lịch sử... · [597](../AIO_PC_Doctor/Controls/NetworkToolsPanel.cs#L597)

### 067 ·  Ping

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4517)

- Xuất · [4528](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4528)
- Sao chép IP · [4540](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4540)
- Sao chép · [4552](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4552)
- Kiểm tra SHODAN.io · [4603](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4603)
- Ping · [4616](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4616)

### 068 ·  Đổi DNS

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4219)

- Thiết lập DNS · [4231](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4231)
- Thiết lập DNS tùy chỉnh · [4328](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4328)
- Thiết lập cho tất cả các bộ chuyển mạng · [4342](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4342)
- Mở Các kết nối mạng · [4453](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4453)
- Xoá bộ nhớ đệm của DNS · [4465](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4465)

### 069 ·  HOSTS

[AIO_PC_Doctor/Forms/MainForm.Designer.cs](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4672)

- WWW CNAME · [4712](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4712)
- Chỉ đọc · [4776](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4776)
- Chặn · [4817](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4817)
- Làm mới · [4831](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4831)
- Xoá · [4845](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4845)
- Xoá tất cả · [4860](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4860)
- Thêm · [4876](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4876)

### 070 · Giám sát Adapter

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L310)

- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 071 · Giám sát Kết nối

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L335)

- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 072 · Giám sát Cổng

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L345)

- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 073 · Giám sát Tiến trình

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L355)

- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 074 · Giám sát ARP

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L365)

- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 075 · Giám sát Bộ nhớ DNS

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L375)

- Flush DNS Cache · [388](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L388)
- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 076 · Giám sát Wi-Fi

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L410)

- Scan Wi-Fi Networks · [423](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L423)
- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 077 · Giám sát Quét mạng LAN

[AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L438)

- Scan Subnet (1-254) · [470](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L470)
- Hủy · [471](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L471)
- Refresh Now · [246](../AIO_PC_Doctor/Controls/NetworkMonitorPanel.cs#L246)

### 078 ·  Phân tích Wi-Fi

[AIO_PC_Doctor/Controls/SuppCPanels.cs](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L350)

- Quét lại · [389](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L389)

## Phần cứng & Ổ đĩa · 31

### 079 · Kiểm kê Tổng quan

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 080 · Kiểm kê CPU

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 081 · Kiểm kê RAM

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 082 · Kiểm kê Lưu trữ

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 083 · Kiểm kê Đồ họa & bo mạch

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 084 · Kiểm kê Mạng & thiết bị

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 085 · Kiểm kê Pin & nguồn

[AIO_PC_Doctor/Controls/HardwarePanel.cs](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L74)

- Làm mới · [106](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L106)
- Lưu báo cáo... · [107](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L107)
- Sao chép tất cả · [108](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L108)
- Sao chép tóm tắt sức khỏe pin · [109](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L109)
- Xuất tóm tắt sức khỏe pin... · [110](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L110)
- Đo tốc độ đọc/ghi -> · [174](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L174)
- Kiểm tra SMART / đĩa nhanh -> · [176](../AIO_PC_Doctor/Controls/HardwarePanel.cs#L176)

### 086 · Chẩn đoán Quick / Full / Stress

[AIO_PC_Doctor/Controls/DiagnosticsPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L112)

- Chạy hồ sơ nhanh · [126](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L126)
- Chạy hồ sơ đầy đủ · [127](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L127)
- Chạy hồ sơ căng thẳng · [128](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L128)
- Hủy bài kiểm tra đang chạy · [83](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L83)
- Xuất kết quả CSV… · [88](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L88)
- Xóa kết quả · [89](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L89)

### 087 · Chẩn đoán Tải CPU & RAM

[AIO_PC_Doctor/Controls/DiagnosticsPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L137)

- Chạy căng thẳng CPU · [149](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L149)
- Chạy kiểm tra RAM · [151](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L151)
- Hủy bài kiểm tra đang chạy · [83](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L83)
- Xuất kết quả CSV… · [88](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L88)
- Xóa kết quả · [89](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L89)

### 088 · Chẩn đoán Ổ đĩa & SMART

[AIO_PC_Doctor/Controls/DiagnosticsPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L160)

- Kiểm tra SMART / Sức khỏe · [177](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L177)
- Duyệt… · [179](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L179)
- Chạy kiểm tra tốc độ · [181](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L181)
- Hủy bài kiểm tra đang chạy · [83](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L83)
- Xuất kết quả CSV… · [88](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L88)
- Xóa kết quả · [89](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L89)

### 089 · Chẩn đoán Mạng & pin

[AIO_PC_Doctor/Controls/DiagnosticsPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L190)

- Chạy kiểm tra độ trễ mạng · [198](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L198)
- Kiểm tra mòn pin · [199](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L199)
- Hủy bài kiểm tra đang chạy · [83](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L83)
- Xuất kết quả CSV… · [88](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L88)
- Xóa kết quả · [89](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L89)

### 090 · Chẩn đoán GPU & kết xuất 2D

[AIO_PC_Doctor/Controls/DiagnosticsPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L208)

- Kiểm tra kiểm kê GPU / Driver · [221](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L221)
- Chạy khói kết xuất 2D (5 giây) · [222](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L222)
- Hủy bài kiểm tra đang chạy · [83](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L83)
- Xuất kết quả CSV… · [88](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L88)
- Xóa kết quả · [89](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L89)

### 091 · Chẩn đoán Thiết bị ngoại vi

[AIO_PC_Doctor/Controls/DiagnosticsPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L231)

- Phát âm kiểm tra · [242](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L242)
- Kiểm tra hiện diện ngoại vi · [246](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L246)
- Nghe thấy âm (Đạt) · [248](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L248)
- Không nghe thấy âm (Thất bại) · [250](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L250)
- Kiểm tra loa: Trái · [259](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L259)
- Kiểm tra loa: Phải · [262](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L262)
- Kiểm tra loa: Cả hai · [265](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L265)
- Kiểm tra loa: Dừng · [268](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L268)
- Ghi kết quả bàn phím / chuột · [310](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L310)
- Đặt lại số đếm tương tác · [312](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L312)
- Hủy bài kiểm tra đang chạy · [83](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L83)
- Xuất kết quả CSV… · [88](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L88)
- Xóa kết quả · [89](../AIO_PC_Doctor/Controls/DiagnosticsPanel.cs#L89)

### 092 · Kiểm thử Bàn phím

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L310)

- Làm lại test bàn phím · [351](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L351)
- Xuất kết quả bàn phím... · [352](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L352)
- Đánh dấu Đạt · [273](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L273)
- Đánh dấu Không đạt · [275](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L275)
- Chưa test · [277](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L277)

### 093 · Kiểm thử Màn hình

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L540)

- Màu đơn sắc · [549](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L549)
- Chuyển màu · [551](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L551)
- Độ nét chữ · [553](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L553)
- Bàn cờ · [555](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L555)
- Đánh dấu Đạt · [273](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L273)
- Đánh dấu Không đạt · [275](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L275)
- Chưa test · [277](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L277)

### 094 · Kiểm thử Loa

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L635)

- Đánh dấu Đạt · [273](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L273)
- Đánh dấu Không đạt · [275](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L275)
- Chưa test · [277](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L277)

### 095 · Kiểm thử Micro

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L697)

- Bắt đầu test micro · [706](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L706)
- Dừng · [707](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L707)
- Ghi 3 giây · [708](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L708)
- Phát lại · [709](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L709)
- Đánh dấu Đạt · [273](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L273)
- Đánh dấu Không đạt · [275](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L275)
- Chưa test · [277](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L277)

### 096 · Kiểm thử Webcam

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L902)

- Bật camera · [911](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L911)
- Tắt camera · [912](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L912)
- Lưu ảnh chụp... · [913](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L913)
- Đánh dấu Đạt · [273](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L273)
- Đánh dấu Không đạt · [275](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L275)
- Chưa test · [277](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L277)

### 097 · Kiểm thử Chuột & touchpad

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L994)

- Làm lại test chuột · [1051](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L1051)
- Đánh dấu Đạt · [273](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L273)
- Đánh dấu Không đạt · [275](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L275)
- Chưa test · [277](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L277)

### 098 · Kiểm thử Tổng kết

[AIO_PC_Doctor/Controls/HardwareTestPanel.cs](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L1071)

- Làm mới tổng kết · [1083](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L1083)
- Xuất tổng kết... · [1085](../AIO_PC_Doctor/Controls/HardwareTestPanel.cs#L1085)

### 099 ·  Lệnh xử lý sự cố

[AIO_PC_Doctor/Controls/TroubleshootPanel.cs](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L1)

- Sao chép · [122](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L122)
- Chạy & thu kết quả · [123](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L123)
- PS Admin · [124](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L124)
- CMD Admin · [125](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L125)
- Dừng · [126](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L126)
- Xuất nhật ký… · [132](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L132)
- Hỗ trợ Microsoft · [133](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L133)
- Xem tên máy tính · [21](../AIO_PC_Doctor/TroubleshootCatalog.cs#L21)
- Xem cấu hình IP · [22](../AIO_PC_Doctor/TroubleshootCatalog.cs#L22)
- Ping gateway · [23](../AIO_PC_Doctor/TroubleshootCatalog.cs#L23)
- Ping DNS công cộng · [24](../AIO_PC_Doctor/TroubleshootCatalog.cs#L24)
- Ping máy theo tên · [25](../AIO_PC_Doctor/TroubleshootCatalog.cs#L25)
- Tra cứu DNS · [26](../AIO_PC_Doctor/TroubleshootCatalog.cs#L26)
- Xem trạng thái Wi-Fi · [27](../AIO_PC_Doctor/TroubleshootCatalog.cs#L27)
- Liệt kê card mạng · [28](../AIO_PC_Doctor/TroubleshootCatalog.cs#L28)
- Kiểm tra máy và cổng · [29](../AIO_PC_Doctor/TroubleshootCatalog.cs#L29)
- Truy vết đường đi · [30](../AIO_PC_Doctor/TroubleshootCatalog.cs#L30)
- Phân giải tên DNS · [31](../AIO_PC_Doctor/TroubleshootCatalog.cs#L31)
- Xóa bộ nhớ đệm DNS · [32](../AIO_PC_Doctor/TroubleshootCatalog.cs#L32)
- Xem proxy WinHTTP · [33](../AIO_PC_Doctor/TroubleshootCatalog.cs#L33)
- Quét mạng Wi-Fi · [34](../AIO_PC_Doctor/TroubleshootCatalog.cs#L34)
- Xem chi tiết cấu hình IP · [35](../AIO_PC_Doctor/TroubleshootCatalog.cs#L35)
- Xem bảng ARP · [36](../AIO_PC_Doctor/TroubleshootCatalog.cs#L36)
- Xem bảng định tuyến · [37](../AIO_PC_Doctor/TroubleshootCatalog.cs#L37)
- Liệt kê kết nối và cổng · [38](../AIO_PC_Doctor/TroubleshootCatalog.cs#L38)
- Phân tích pathping · [39](../AIO_PC_Doctor/TroubleshootCatalog.cs#L39)
- Thống kê lưu lượng card mạng · [40](../AIO_PC_Doctor/TroubleshootCatalog.cs#L40)
- Đặt lại proxy WinHTTP · [41](../AIO_PC_Doctor/TroubleshootCatalog.cs#L41)
- Đăng ký lại DNS · [42](../AIO_PC_Doctor/TroubleshootCatalog.cs#L42)
- Tạo báo cáo WLAN · [43](../AIO_PC_Doctor/TroubleshootCatalog.cs#L43)
- Cấp lại địa chỉ IP · [44](../AIO_PC_Doctor/TroubleshootCatalog.cs#L44)
- Đặt lại Winsock · [45](../AIO_PC_Doctor/TroubleshootCatalog.cs#L45)
- Đặt lại TCP/IP · [46](../AIO_PC_Doctor/TroubleshootCatalog.cs#L46)
- Xem phiên bản Windows · [47](../AIO_PC_Doctor/TroubleshootCatalog.cs#L47)
- Xem thông tin hệ thống · [48](../AIO_PC_Doctor/TroubleshootCatalog.cs#L48)
- Xem người dùng hiện tại · [49](../AIO_PC_Doctor/TroubleshootCatalog.cs#L49)
- Mở Windows Update · [50](../AIO_PC_Doctor/TroubleshootCatalog.cs#L50)
- Kiểm tra dịch vụ Update · [51](../AIO_PC_Doctor/TroubleshootCatalog.cs#L51)
- Kiểm tra đồng bộ giờ · [52](../AIO_PC_Doctor/TroubleshootCatalog.cs#L52)
- Mở cài đặt Khởi động · [53](../AIO_PC_Doctor/TroubleshootCatalog.cs#L53)
- Tóm tắt thông tin máy · [54](../AIO_PC_Doctor/TroubleshootCatalog.cs#L54)
- Mở giám sát độ tin cậy · [55](../AIO_PC_Doctor/TroubleshootCatalog.cs#L55)
- Quét file hệ thống (SFC) · [56](../AIO_PC_Doctor/TroubleshootCatalog.cs#L56)
- DISM kiểm tra nhanh · [57](../AIO_PC_Doctor/TroubleshootCatalog.cs#L57)
- Cập nhật Group Policy · [58](../AIO_PC_Doctor/TroubleshootCatalog.cs#L58)
- Đồng bộ lại giờ hệ thống · [59](../AIO_PC_Doctor/TroubleshootCatalog.cs#L59)
- Khởi động lại Explorer · [60](../AIO_PC_Doctor/TroubleshootCatalog.cs#L60)
- Kiểm tra Fast Startup · [61](../AIO_PC_Doctor/TroubleshootCatalog.cs#L61)
- DISM quét sâu · [62](../AIO_PC_Doctor/TroubleshootCatalog.cs#L62)
- DISM sửa kho thành phần · [63](../AIO_PC_Doctor/TroubleshootCatalog.cs#L63)
- Sửa DISM bằng ISO (hướng dẫn) · [64](../AIO_PC_Doctor/TroubleshootCatalog.cs#L64)
- Chế độ an toàn (hướng dẫn) · [65](../AIO_PC_Doctor/TroubleshootCatalog.cs#L65)
- Mở Device Manager · [66](../AIO_PC_Doctor/TroubleshootCatalog.cs#L66)
- Liệt kê thiết bị có lỗi · [67](../AIO_PC_Doctor/TroubleshootCatalog.cs#L67)
- Quét thay đổi phần cứng · [68](../AIO_PC_Doctor/TroubleshootCatalog.cs#L68)
- Chọn thư mục sao lưu driver · [69](../AIO_PC_Doctor/TroubleshootCatalog.cs#L69)
- Thiết bị trạng thái lỗi · [70](../AIO_PC_Doctor/TroubleshootCatalog.cs#L70)
- Liệt kê driver đã cài · [71](../AIO_PC_Doctor/TroubleshootCatalog.cs#L71)
- Mở cập nhật driver tùy chọn · [72](../AIO_PC_Doctor/TroubleshootCatalog.cs#L72)
- Xuất toàn bộ driver · [73](../AIO_PC_Doctor/TroubleshootCatalog.cs#L73)
- Xem trước bản sao lưu driver · [74](../AIO_PC_Doctor/TroubleshootCatalog.cs#L74)
- Kiểm tra hãng/ngày driver · [75](../AIO_PC_Doctor/TroubleshootCatalog.cs#L75)
- Liệt kê gói driver · [76](../AIO_PC_Doctor/TroubleshootCatalog.cs#L76)
- Kiểm tra chữ ký file · [77](../AIO_PC_Doctor/TroubleshootCatalog.cs#L77)
- Cài lại một driver (hướng dẫn) · [78](../AIO_PC_Doctor/TroubleshootCatalog.cs#L78)
- Đếm gói sao lưu driver · [79](../AIO_PC_Doctor/TroubleshootCatalog.cs#L79)
- Cài driver từ bản sao lưu · [80](../AIO_PC_Doctor/TroubleshootCatalog.cs#L80)
- Tìm driver không ký số · [81](../AIO_PC_Doctor/TroubleshootCatalog.cs#L81)
- Liệt kê ổ đĩa · [82](../AIO_PC_Doctor/TroubleshootCatalog.cs#L82)
- Liệt kê ổ vật lý · [83](../AIO_PC_Doctor/TroubleshootCatalog.cs#L83)
- Xem dung lượng trống · [84](../AIO_PC_Doctor/TroubleshootCatalog.cs#L84)
- Xem loại ổ SSD/HDD · [85](../AIO_PC_Doctor/TroubleshootCatalog.cs#L85)
- Kiểm tra cờ dirty của ổ · [86](../AIO_PC_Doctor/TroubleshootCatalog.cs#L86)
- Chkdsk chỉ đọc · [87](../AIO_PC_Doctor/TroubleshootCatalog.cs#L87)
- Phân tích tối ưu ổ · [88](../AIO_PC_Doctor/TroubleshootCatalog.cs#L88)
- Phân tích chống phân mảnh · [89](../AIO_PC_Doctor/TroubleshootCatalog.cs#L89)
- Thư mục lớn trong hồ sơ · [90](../AIO_PC_Doctor/TroubleshootCatalog.cs#L90)
- Kiểm tra trạng thái TRIM · [91](../AIO_PC_Doctor/TroubleshootCatalog.cs#L91)
- Chkdsk quét trực tuyến · [92](../AIO_PC_Doctor/TroubleshootCatalog.cs#L92)
- Chkdsk sửa khi khởi động lại · [93](../AIO_PC_Doctor/TroubleshootCatalog.cs#L93)
- Quét bề mặt ổ (hướng dẫn) · [94](../AIO_PC_Doctor/TroubleshootCatalog.cs#L94)
- Ổ RAW/mất phân vùng (hướng dẫn) · [95](../AIO_PC_Doctor/TroubleshootCatalog.cs#L95)
- Thay đổi TRIM (hướng dẫn) · [96](../AIO_PC_Doctor/TroubleshootCatalog.cs#L96)
- Chỉ số độ tin cậy ổ · [97](../AIO_PC_Doctor/TroubleshootCatalog.cs#L97)
- Xem cấu hình khởi động · [98](../AIO_PC_Doctor/TroubleshootCatalog.cs#L98)
- Kiểm tra môi trường khôi phục · [99](../AIO_PC_Doctor/TroubleshootCatalog.cs#L99)
- Mở cài đặt Khôi phục · [100](../AIO_PC_Doctor/TroubleshootCatalog.cs#L100)
- Kiểm tra trạng thái BitLocker · [101](../AIO_PC_Doctor/TroubleshootCatalog.cs#L101)
- Thứ tự khởi động (hướng dẫn) · [102](../AIO_PC_Doctor/TroubleshootCatalog.cs#L102)
- Khởi động lại vào khôi phục · [103](../AIO_PC_Doctor/TroubleshootCatalog.cs#L103)
- Sửa khởi động (hướng dẫn) · [104](../AIO_PC_Doctor/TroubleshootCatalog.cs#L104)
- CMD trong WinRE (hướng dẫn) · [105](../AIO_PC_Doctor/TroubleshootCatalog.cs#L105)
- Quét hệ điều hành WinRE (hướng dẫn) · [106](../AIO_PC_Doctor/TroubleshootCatalog.cs#L106)
- Sửa MBR (hướng dẫn) · [107](../AIO_PC_Doctor/TroubleshootCatalog.cs#L107)
- Sửa boot sector (hướng dẫn) · [108](../AIO_PC_Doctor/TroubleshootCatalog.cs#L108)
- Dựng lại BCD (hướng dẫn) · [109](../AIO_PC_Doctor/TroubleshootCatalog.cs#L109)
- Dung lượng thư mục Temp · [110](../AIO_PC_Doctor/TroubleshootCatalog.cs#L110)
- Dung lượng Thùng rác · [111](../AIO_PC_Doctor/TroubleshootCatalog.cs#L111)
- File lớn trong Downloads · [112](../AIO_PC_Doctor/TroubleshootCatalog.cs#L112)
- Mở cài đặt Lưu trữ · [113](../AIO_PC_Doctor/TroubleshootCatalog.cs#L113)
- Thư mục không tự xóa (hướng dẫn) · [114](../AIO_PC_Doctor/TroubleshootCatalog.cs#L114)
- Mở danh sách ứng dụng · [115](../AIO_PC_Doctor/TroubleshootCatalog.cs#L115)
- Dung lượng cache Update · [116](../AIO_PC_Doctor/TroubleshootCatalog.cs#L116)
- Cache Delivery Optimization · [117](../AIO_PC_Doctor/TroubleshootCatalog.cs#L117)
- Dọn Temp người dùng (xem trước) · [118](../AIO_PC_Doctor/TroubleshootCatalog.cs#L118)
- Dọn Thùng rác · [119](../AIO_PC_Doctor/TroubleshootCatalog.cs#L119)
- Gỡ ứng dụng lớn (hướng dẫn) · [120](../AIO_PC_Doctor/TroubleshootCatalog.cs#L120)
- Phân tích kho thành phần · [121](../AIO_PC_Doctor/TroubleshootCatalog.cs#L121)
- Dọn kho thành phần DISM · [122](../AIO_PC_Doctor/TroubleshootCatalog.cs#L122)
- Mở Disk Cleanup · [123](../AIO_PC_Doctor/TroubleshootCatalog.cs#L123)
- Liệt kê máy in · [124](../AIO_PC_Doctor/TroubleshootCatalog.cs#L124)
- Xem hàng đợi in · [125](../AIO_PC_Doctor/TroubleshootCatalog.cs#L125)
- Mở cài đặt Máy in · [126](../AIO_PC_Doctor/TroubleshootCatalog.cs#L126)
- Ping máy in mạng · [127](../AIO_PC_Doctor/TroubleshootCatalog.cs#L127)
- Khởi động lại Print Spooler · [128](../AIO_PC_Doctor/TroubleshootCatalog.cs#L128)
- Xóa hàng đợi in · [129](../AIO_PC_Doctor/TroubleshootCatalog.cs#L129)
- Đặt máy in mặc định (hướng dẫn) · [130](../AIO_PC_Doctor/TroubleshootCatalog.cs#L130)
- Mở thuộc tính máy chủ in · [131](../AIO_PC_Doctor/TroubleshootCatalog.cs#L131)
- Chi tiết driver máy in · [132](../AIO_PC_Doctor/TroubleshootCatalog.cs#L132)
- Cài lại driver máy in (hướng dẫn) · [133](../AIO_PC_Doctor/TroubleshootCatalog.cs#L133)
- Mở cài đặt Bàn phím · [134](../AIO_PC_Doctor/TroubleshootCatalog.cs#L134)
- Mở cài đặt Chuột · [135](../AIO_PC_Doctor/TroubleshootCatalog.cs#L135)
- Sticky/Filter Keys (hướng dẫn) · [136](../AIO_PC_Doctor/TroubleshootCatalog.cs#L136)
- Đầu thu và pin (hướng dẫn) · [137](../AIO_PC_Doctor/TroubleshootCatalog.cs#L137)
- Liệt kê phím/chuột · [138](../AIO_PC_Doctor/TroubleshootCatalog.cs#L138)
- Khởi động lại bộ gõ (ctfmon) · [139](../AIO_PC_Doctor/TroubleshootCatalog.cs#L139)
- Mở cài đặt Gõ phím · [140](../AIO_PC_Doctor/TroubleshootCatalog.cs#L140)
- Mở cài đặt Ngôn ngữ · [141](../AIO_PC_Doctor/TroubleshootCatalog.cs#L141)
- Quét lại thiết bị nhập · [142](../AIO_PC_Doctor/TroubleshootCatalog.cs#L142)
- Ghép Bluetooth HID (hướng dẫn) · [143](../AIO_PC_Doctor/TroubleshootCatalog.cs#L143)
- Mở cài đặt Màn hình · [144](../AIO_PC_Doctor/TroubleshootCatalog.cs#L144)
- Mở cài đặt Âm thanh · [145](../AIO_PC_Doctor/TroubleshootCatalog.cs#L145)
- Đặt lại driver đồ họa (hướng dẫn) · [146](../AIO_PC_Doctor/TroubleshootCatalog.cs#L146)
- Liệt kê thiết bị âm thanh · [147](../AIO_PC_Doctor/TroubleshootCatalog.cs#L147)
- Mở quyền riêng tư Camera · [148](../AIO_PC_Doctor/TroubleshootCatalog.cs#L148)
- Mở chẩn đoán DirectX · [149](../AIO_PC_Doctor/TroubleshootCatalog.cs#L149)
- Liệt kê màn hình/camera · [150](../AIO_PC_Doctor/TroubleshootCatalog.cs#L150)
- Xem card đồ họa · [151](../AIO_PC_Doctor/TroubleshootCatalog.cs#L151)
- Khởi động lại Windows Audio · [152](../AIO_PC_Doctor/TroubleshootCatalog.cs#L152)
- Cài lại driver GPU (hướng dẫn) · [153](../AIO_PC_Doctor/TroubleshootCatalog.cs#L153)
- HDR và tần số quét (hướng dẫn) · [154](../AIO_PC_Doctor/TroubleshootCatalog.cs#L154)
- Mở ứng dụng Camera · [155](../AIO_PC_Doctor/TroubleshootCatalog.cs#L155)
- Tiến trình tốn CPU nhất · [156](../AIO_PC_Doctor/TroubleshootCatalog.cs#L156)
- Tiến trình tốn RAM nhất · [157](../AIO_PC_Doctor/TroubleshootCatalog.cs#L157)
- Mở Resource Monitor · [158](../AIO_PC_Doctor/TroubleshootCatalog.cs#L158)
- Mở Task Manager · [159](../AIO_PC_Doctor/TroubleshootCatalog.cs#L159)
- Liệt kê dịch vụ đang chạy · [160](../AIO_PC_Doctor/TroubleshootCatalog.cs#L160)
- Truy vấn một dịch vụ · [161](../AIO_PC_Doctor/TroubleshootCatalog.cs#L161)
- Tiến trình kèm dịch vụ · [162](../AIO_PC_Doctor/TroubleshootCatalog.cs#L162)
- Mở bảng Dịch vụ · [163](../AIO_PC_Doctor/TroubleshootCatalog.cs#L163)
- Tóm tắt RAM và CPU · [164](../AIO_PC_Doctor/TroubleshootCatalog.cs#L164)
- Khởi động lại dịch vụ cho phép · [165](../AIO_PC_Doctor/TroubleshootCatalog.cs#L165)
- Báo cáo hiệu quả nguồn · [166](../AIO_PC_Doctor/TroubleshootCatalog.cs#L166)
- Báo cáo pin · [167](../AIO_PC_Doctor/TroubleshootCatalog.cs#L167)
- Chẩn đoán bộ nhớ (hướng dẫn) · [168](../AIO_PC_Doctor/TroubleshootCatalog.cs#L168)
- Danh sách lệnh khởi động · [169](../AIO_PC_Doctor/TroubleshootCatalog.cs#L169)
- Xem tài khoản hiện tại · [170](../AIO_PC_Doctor/TroubleshootCatalog.cs#L170)
- Liệt kê phiên đăng nhập · [171](../AIO_PC_Doctor/TroubleshootCatalog.cs#L171)
- Liệt kê tài khoản cục bộ (chỉ xem) · [172](../AIO_PC_Doctor/TroubleshootCatalog.cs#L172)
- Trạng thái gia nhập miền · [173](../AIO_PC_Doctor/TroubleshootCatalog.cs#L173)
- Tóm tắt Group Policy · [174](../AIO_PC_Doctor/TroubleshootCatalog.cs#L174)
- Kiểm tra nguồn giờ miền · [175](../AIO_PC_Doctor/TroubleshootCatalog.cs#L175)
- Thời hạn kích hoạt · [176](../AIO_PC_Doctor/TroubleshootCatalog.cs#L176)
- Thông tin giấy phép · [177](../AIO_PC_Doctor/TroubleshootCatalog.cs#L177)
- Kích hoạt lại sau đổi phần cứng (hướng dẫn) · [178](../AIO_PC_Doctor/TroubleshootCatalog.cs#L178)
- Tài khoản miền bị khóa (hướng dẫn) · [179](../AIO_PC_Doctor/TroubleshootCatalog.cs#L179)
- Trạng thái Defender · [180](../AIO_PC_Doctor/TroubleshootCatalog.cs#L180)
- Mở Windows Security · [181](../AIO_PC_Doctor/TroubleshootCatalog.cs#L181)
- Trạng thái Firewall · [182](../AIO_PC_Doctor/TroubleshootCatalog.cs#L182)
- Cập nhật chữ ký Defender · [183](../AIO_PC_Doctor/TroubleshootCatalog.cs#L183)
- Quét virus nhanh · [184](../AIO_PC_Doctor/TroubleshootCatalog.cs#L184)
- Quy tắc Firewall của ứng dụng · [185](../AIO_PC_Doctor/TroubleshootCatalog.cs#L185)
- Lịch sử bảo vệ · [186](../AIO_PC_Doctor/TroubleshootCatalog.cs#L186)
- Trạng thái BitLocker · [187](../AIO_PC_Doctor/TroubleshootCatalog.cs#L187)
- Quét virus toàn bộ · [188](../AIO_PC_Doctor/TroubleshootCatalog.cs#L188)
- Trạng thái Tamper Protection · [189](../AIO_PC_Doctor/TroubleshootCatalog.cs#L189)
- Quét ngoại tuyến (hướng dẫn) · [190](../AIO_PC_Doctor/TroubleshootCatalog.cs#L190)
- Mở cài đặt Firewall · [191](../AIO_PC_Doctor/TroubleshootCatalog.cs#L191)
- Cô lập máy nghi nhiễm (hướng dẫn) · [192](../AIO_PC_Doctor/TroubleshootCatalog.cs#L192)
- Khóa khôi phục BitLocker (hướng dẫn) · [193](../AIO_PC_Doctor/TroubleshootCatalog.cs#L193)
- Liệt kê điểm khôi phục · [194](../AIO_PC_Doctor/TroubleshootCatalog.cs#L194)
- Tạo điểm khôi phục · [195](../AIO_PC_Doctor/TroubleshootCatalog.cs#L195)
- Mở File History · [196](../AIO_PC_Doctor/TroubleshootCatalog.cs#L196)
- Bật System Restore · [197](../AIO_PC_Doctor/TroubleshootCatalog.cs#L197)
- Nhắc sao lưu driver · [198](../AIO_PC_Doctor/TroubleshootCatalog.cs#L198)
- Sao lưu cài đặt ứng dụng (hướng dẫn) · [199](../AIO_PC_Doctor/TroubleshootCatalog.cs#L199)
- Liệt kê bản sao lưu hệ thống · [200](../AIO_PC_Doctor/TroubleshootCatalog.cs#L200)
- Sao lưu ảnh hệ thống (hướng dẫn) · [201](../AIO_PC_Doctor/TroubleshootCatalog.cs#L201)
- Khôi phục từ điểm khôi phục (hướng dẫn) · [202](../AIO_PC_Doctor/TroubleshootCatalog.cs#L202)
- Dung lượng Shadow Copy · [203](../AIO_PC_Doctor/TroubleshootCatalog.cs#L203)
- Liệt kê bản sao bóng · [204](../AIO_PC_Doctor/TroubleshootCatalog.cs#L204)
- Sao lưu NAS theo lịch (hướng dẫn) · [205](../AIO_PC_Doctor/TroubleshootCatalog.cs#L205)
- Mở Registry Editor · [206](../AIO_PC_Doctor/TroubleshootCatalog.cs#L206)
- Xuất sao lưu khóa Run · [207](../AIO_PC_Doctor/TroubleshootCatalog.cs#L207)
- Đọc khóa Run khởi động · [208](../AIO_PC_Doctor/TroubleshootCatalog.cs#L208)
- Đọc khóa Run toàn máy · [209](../AIO_PC_Doctor/TroubleshootCatalog.cs#L209)
- So sánh chụp registry (hướng dẫn) · [210](../AIO_PC_Doctor/TroubleshootCatalog.cs#L210)
- Nhập file .reg an toàn (hướng dẫn) · [211](../AIO_PC_Doctor/TroubleshootCatalog.cs#L211)
- Khôi phục khóa registry (hướng dẫn) · [212](../AIO_PC_Doctor/TroubleshootCatalog.cs#L212)
- Đếm mục gỡ cài đặt · [213](../AIO_PC_Doctor/TroubleshootCatalog.cs#L213)
- Mở Event Viewer · [214](../AIO_PC_Doctor/TroubleshootCatalog.cs#L214)
- Mở giám sát độ tin cậy · [215](../AIO_PC_Doctor/TroubleshootCatalog.cs#L215)
- Lỗi hệ thống 24 giờ qua · [216](../AIO_PC_Doctor/TroubleshootCatalog.cs#L216)
- Lỗi ứng dụng 24 giờ qua · [217](../AIO_PC_Doctor/TroubleshootCatalog.cs#L217)
- Sự kiện màn hình xanh gần đây · [218](../AIO_PC_Doctor/TroubleshootCatalog.cs#L218)
- Truy vấn nhật ký dạng chữ · [219](../AIO_PC_Doctor/TroubleshootCatalog.cs#L219)
- Xuất bản sao nhật ký System · [220](../AIO_PC_Doctor/TroubleshootCatalog.cs#L220)
- Đọc Event ID (hướng dẫn) · [221](../AIO_PC_Doctor/TroubleshootCatalog.cs#L221)
- Báo cáo pin · [222](../AIO_PC_Doctor/TroubleshootCatalog.cs#L222)
- Xem chế độ nguồn hiện tại · [223](../AIO_PC_Doctor/TroubleshootCatalog.cs#L223)
- Mở cài đặt Nguồn & ngủ · [224](../AIO_PC_Doctor/TroubleshootCatalog.cs#L224)
- Trạng thái ngủ khả dụng · [225](../AIO_PC_Doctor/TroubleshootCatalog.cs#L225)
- Nguồn đánh thức gần nhất · [226](../AIO_PC_Doctor/TroubleshootCatalog.cs#L226)
- Hẹn giờ đánh thức · [227](../AIO_PC_Doctor/TroubleshootCatalog.cs#L227)
- Phân tích hiệu quả năng lượng · [228](../AIO_PC_Doctor/TroubleshootCatalog.cs#L228)
- Yêu cầu nguồn chặn ngủ · [229](../AIO_PC_Doctor/TroubleshootCatalog.cs#L229)
- Thiết bị được phép đánh thức · [230](../AIO_PC_Doctor/TroubleshootCatalog.cs#L230)
- Máy không ngủ/tự thức (hướng dẫn) · [231](../AIO_PC_Doctor/TroubleshootCatalog.cs#L231)
- Liệt kê thiết bị USB · [232](../AIO_PC_Doctor/TroubleshootCatalog.cs#L232)
- Tháo USB an toàn (hướng dẫn) · [233](../AIO_PC_Doctor/TroubleshootCatalog.cs#L233)
- Kiểm tra cáp/cổng (hướng dẫn) · [234](../AIO_PC_Doctor/TroubleshootCatalog.cs#L234)
- Thiết bị USB có lỗi · [235](../AIO_PC_Doctor/TroubleshootCatalog.cs#L235)
- Quét lại phần cứng USB · [236](../AIO_PC_Doctor/TroubleshootCatalog.cs#L236)
- USB selective suspend (hướng dẫn) · [237](../AIO_PC_Doctor/TroubleshootCatalog.cs#L237)
- Ổ lưu trữ USB · [238](../AIO_PC_Doctor/TroubleshootCatalog.cs#L238)
- USB không nhận/RAW (hướng dẫn) · [239](../AIO_PC_Doctor/TroubleshootCatalog.cs#L239)
- Lịch sử USB lưu trữ (đọc) · [240](../AIO_PC_Doctor/TroubleshootCatalog.cs#L240)
- Khởi động lại một thiết bị USB (hướng dẫn) · [241](../AIO_PC_Doctor/TroubleshootCatalog.cs#L241)
- Mở ứng dụng mặc định · [242](../AIO_PC_Doctor/TroubleshootCatalog.cs#L242)
- Kiểm tra proxy hệ thống · [243](../AIO_PC_Doctor/TroubleshootCatalog.cs#L243)
- Xóa cache trình duyệt (hướng dẫn) · [244](../AIO_PC_Doctor/TroubleshootCatalog.cs#L244)
- Kiểm tra tiện ích mở rộng (hướng dẫn) · [245](../AIO_PC_Doctor/TroubleshootCatalog.cs#L245)
- Đặt lại cài đặt trình duyệt (hướng dẫn) · [246](../AIO_PC_Doctor/TroubleshootCatalog.cs#L246)
- Liệt kê Visual C++ runtime · [247](../AIO_PC_Doctor/TroubleshootCatalog.cs#L247)
- Lỗi ứng dụng 0xc000007b (hướng dẫn) · [248](../AIO_PC_Doctor/TroubleshootCatalog.cs#L248)
- Ứng dụng crash gần đây · [249](../AIO_PC_Doctor/TroubleshootCatalog.cs#L249)
- Cài lại ứng dụng chính thức (hướng dẫn) · [250](../AIO_PC_Doctor/TroubleshootCatalog.cs#L250)
- Liệt kê ứng dụng đã cài · [251](../AIO_PC_Doctor/TroubleshootCatalog.cs#L251)

### 100 ·  Danh mục lỗi

[AIO_PC_Doctor/Controls/TroubleshootPanel.cs](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L1)

- Sao chép · [122](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L122)
- Chạy & thu kết quả · [123](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L123)
- PS Admin · [124](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L124)
- CMD Admin · [125](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L125)
- Dừng · [126](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L126)
- Lệnh liên quan · [128](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L128)
- Xuất nhật ký… · [132](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L132)
- Hỗ trợ Microsoft · [133](../AIO_PC_Doctor/Controls/TroubleshootPanel.cs#L133)
- Thiếu file cập nhật · [256](../AIO_PC_Doctor/TroubleshootCatalog.cs#L256)
- Dịch vụ Update bị tắt · [257](../AIO_PC_Doctor/TroubleshootCatalog.cs#L257)
- Ổ đầy khi cập nhật · [258](../AIO_PC_Doctor/TroubleshootCatalog.cs#L258)
- Chưa được đề xuất bản nâng cấp · [259](../AIO_PC_Doctor/TroubleshootCatalog.cs#L259)
- Cập nhật quá thời gian chờ · [260](../AIO_PC_Doctor/TroubleshootCatalog.cs#L260)
- Không tới được máy chủ cập nhật · [261](../AIO_PC_Doctor/TroubleshootCatalog.cs#L261)
- Bị từ chối quyền khi cập nhật · [262](../AIO_PC_Doctor/TroubleshootCatalog.cs#L262)
- Tải cập nhật thất bại · [263](../AIO_PC_Doctor/TroubleshootCatalog.cs#L263)
- Thành phần cập nhật hỏng · [264](../AIO_PC_Doctor/TroubleshootCatalog.cs#L264)
- Cập nhật lặp yêu cầu khởi động lại · [265](../AIO_PC_Doctor/TroubleshootCatalog.cs#L265)
- Thiếu file nguồn cập nhật · [266](../AIO_PC_Doctor/TroubleshootCatalog.cs#L266)
- Lỗi ngăn xếp bảo trì · [267](../AIO_PC_Doctor/TroubleshootCatalog.cs#L267)
- Màn hình xanh sau cập nhật · [268](../AIO_PC_Doctor/TroubleshootCatalog.cs#L268)
- Xung đột IRQ/lỗi driver · [269](../AIO_PC_Doctor/TroubleshootCatalog.cs#L269)
- Lỗi trang bộ nhớ · [270](../AIO_PC_Doctor/TroubleshootCatalog.cs#L270)
- Driver đồ họa quá thời gian · [271](../AIO_PC_Doctor/TroubleshootCatalog.cs#L271)
- Vi phạm DPC watchdog · [272](../AIO_PC_Doctor/TroubleshootCatalog.cs#L272)
- Ngoại lệ dịch vụ hệ thống · [273](../AIO_PC_Doctor/TroubleshootCatalog.cs#L273)
- Kiểm tra bảo mật nhân thất bại · [274](../AIO_PC_Doctor/TroubleshootCatalog.cs#L274)
- Lỗi trạng thái nguồn driver · [275](../AIO_PC_Doctor/TroubleshootCatalog.cs#L275)
- Lỗi quản lý bộ nhớ · [276](../AIO_PC_Doctor/TroubleshootCatalog.cs#L276)
- Tiến trình hệ thống quan trọng dừng · [277](../AIO_PC_Doctor/TroubleshootCatalog.cs#L277)
- Không truy cập được ổ khởi động · [278](../AIO_PC_Doctor/TroubleshootCatalog.cs#L278)
- Lỗi phần cứng WHEA · [279](../AIO_PC_Doctor/TroubleshootCatalog.cs#L279)
- Không tìm thấy tên DNS · [280](../AIO_PC_Doctor/TroubleshootCatalog.cs#L280)
- Kết nối quá thời gian chờ · [281](../AIO_PC_Doctor/TroubleshootCatalog.cs#L281)
- IP tự cấp 169.254 · [282](../AIO_PC_Doctor/TroubleshootCatalog.cs#L282)
- Wi-Fi đã nối nhưng không Internet · [283](../AIO_PC_Doctor/TroubleshootCatalog.cs#L283)
- Cáp mạng bị rút/không nhận · [284](../AIO_PC_Doctor/TroubleshootCatalog.cs#L284)
- Wi-Fi hay bị rớt · [285](../AIO_PC_Doctor/TroubleshootCatalog.cs#L285)
- Trùng địa chỉ IP · [286](../AIO_PC_Doctor/TroubleshootCatalog.cs#L286)
- Proxy không phản hồi · [287](../AIO_PC_Doctor/TroubleshootCatalog.cs#L287)
- Xác thực VPN thất bại · [288](../AIO_PC_Doctor/TroubleshootCatalog.cs#L288)
- Gateway mặc định không khả dụng · [289](../AIO_PC_Doctor/TroubleshootCatalog.cs#L289)
- Máy chủ DNS không phản hồi · [290](../AIO_PC_Doctor/TroubleshootCatalog.cs#L290)
- VPN nối được nhưng không vào LAN · [291](../AIO_PC_Doctor/TroubleshootCatalog.cs#L291)
- Chưa cài driver (Code 28) · [292](../AIO_PC_Doctor/TroubleshootCatalog.cs#L292)
- Thiết bị không xác định · [293](../AIO_PC_Doctor/TroubleshootCatalog.cs#L293)
- Thiết bị không khởi động được (Code 10) · [294](../AIO_PC_Doctor/TroubleshootCatalog.cs#L294)
- Cấu hình registry thiếu (Code 19) · [295](../AIO_PC_Doctor/TroubleshootCatalog.cs#L295)
- Driver hỏng/thiếu (Code 39) · [296](../AIO_PC_Doctor/TroubleshootCatalog.cs#L296)
- Thiết bị dừng báo lỗi (Code 43) · [297](../AIO_PC_Doctor/TroubleshootCatalog.cs#L297)
- Thiết bị bị tắt (Code 22) · [298](../AIO_PC_Doctor/TroubleshootCatalog.cs#L298)
- Thiết bị không hiện diện (Code 45) · [299](../AIO_PC_Doctor/TroubleshootCatalog.cs#L299)
- Không xác minh được chữ ký driver (Code 52) · [300](../AIO_PC_Doctor/TroubleshootCatalog.cs#L300)
- Driver bị chặn bởi chính sách · [301](../AIO_PC_Doctor/TroubleshootCatalog.cs#L301)
- Máy in ngoại tuyến · [302](../AIO_PC_Doctor/TroubleshootCatalog.cs#L302)
- Dịch vụ in bị dừng · [303](../AIO_PC_Doctor/TroubleshootCatalog.cs#L303)
- Lệnh in kẹt hàng đợi · [304](../AIO_PC_Doctor/TroubleshootCatalog.cs#L304)
- Không tìm thấy máy quét · [305](../AIO_PC_Doctor/TroubleshootCatalog.cs#L305)
- Lỗi máy in mặc định 0x00000709 · [306](../AIO_PC_Doctor/TroubleshootCatalog.cs#L306)
- Driver máy in không khả dụng · [307](../AIO_PC_Doctor/TroubleshootCatalog.cs#L307)
- Kẹt giấy/hết giấy · [308](../AIO_PC_Doctor/TroubleshootCatalog.cs#L308)
- Lỗi chia sẻ máy in 0x0000011b · [309](../AIO_PC_Doctor/TroubleshootCatalog.cs#L309)
- Chưa kích hoạt sau đổi phần cứng · [310](../AIO_PC_Doctor/TroubleshootCatalog.cs#L310)
- Tài khoản bị khóa · [311](../AIO_PC_Doctor/TroubleshootCatalog.cs#L311)
- Sai PIN/Windows Hello lỗi · [312](../AIO_PC_Doctor/TroubleshootCatalog.cs#L312)
- Không tới được máy chủ kích hoạt/KMS · [313](../AIO_PC_Doctor/TroubleshootCatalog.cs#L313)
- Khóa sản phẩm bị chặn · [314](../AIO_PC_Doctor/TroubleshootCatalog.cs#L314)
- Mất quan hệ tin cậy miền · [315](../AIO_PC_Doctor/TroubleshootCatalog.cs#L315)
- Máy chủ kích hoạt không khả dụng · [316](../AIO_PC_Doctor/TroubleshootCatalog.cs#L316)
- Mật khẩu hết hạn · [317](../AIO_PC_Doctor/TroubleshootCatalog.cs#L317)
- Ổ đĩa đầy · [318](../AIO_PC_Doctor/TroubleshootCatalog.cs#L318)
- File đang dùng/bị từ chối quyền · [319](../AIO_PC_Doctor/TroubleshootCatalog.cs#L319)
- Tên/đường dẫn file quá dài · [320](../AIO_PC_Doctor/TroubleshootCatalog.cs#L320)
- Ổ bị đánh dấu dirty cần chkdsk · [321](../AIO_PC_Doctor/TroubleshootCatalog.cs#L321)
- Lỗi sao chép/CRC · [322](../AIO_PC_Doctor/TroubleshootCatalog.cs#L322)
- Ổ không hiện trong Explorer · [323](../AIO_PC_Doctor/TroubleshootCatalog.cs#L323)
- Ổ hiển thị RAW · [324](../AIO_PC_Doctor/TroubleshootCatalog.cs#L324)
- Cảnh báo sức khỏe ổ SMART · [325](../AIO_PC_Doctor/TroubleshootCatalog.cs#L325)
- Thiếu file DLL · [326](../AIO_PC_Doctor/TroubleshootCatalog.cs#L326)
- Ứng dụng không phản hồi · [327](../AIO_PC_Doctor/TroubleshootCatalog.cs#L327)
- Ứng dụng bị SmartScreen chặn · [328](../AIO_PC_Doctor/TroubleshootCatalog.cs#L328)
- Vi phạm truy cập bộ nhớ 0xc0000005 · [329](../AIO_PC_Doctor/TroubleshootCatalog.cs#L329)
- Lỗi ảnh chương trình 0xc000007b · [330](../AIO_PC_Doctor/TroubleshootCatalog.cs#L330)
- Ứng dụng không khởi tạo được 0xc0000142 · [331](../AIO_PC_Doctor/TroubleshootCatalog.cs#L331)
- Lỗi .NET Framework · [332](../AIO_PC_Doctor/TroubleshootCatalog.cs#L332)
- Cấu hình side-by-side không đúng · [333](../AIO_PC_Doctor/TroubleshootCatalog.cs#L333)
- Kẹt ở logo Windows · [334](../AIO_PC_Doctor/TroubleshootCatalog.cs#L334)
- Không có thiết bị khởi động · [335](../AIO_PC_Doctor/TroubleshootCatalog.cs#L335)
- Màn hình khôi phục BitLocker · [336](../AIO_PC_Doctor/TroubleshootCatalog.cs#L336)
- Lặp Automatic Repair · [337](../AIO_PC_Doctor/TroubleshootCatalog.cs#L337)
- Cần Safe Mode sau cài driver · [338](../AIO_PC_Doctor/TroubleshootCatalog.cs#L338)
- Lỗi BCD 0xc000000f · [339](../AIO_PC_Doctor/TroubleshootCatalog.cs#L339)
- Mất tiếng loa · [340](../AIO_PC_Doctor/TroubleshootCatalog.cs#L340)
- Màn hình đen, máy vẫn chạy · [341](../AIO_PC_Doctor/TroubleshootCatalog.cs#L341)
- Camera bị chặn quyền riêng tư · [342](../AIO_PC_Doctor/TroubleshootCatalog.cs#L342)
- Không nhận micro · [343](../AIO_PC_Doctor/TroubleshootCatalog.cs#L343)
- Màn hình nhấp nháy/sai độ phân giải · [344](../AIO_PC_Doctor/TroubleshootCatalog.cs#L344)
- Không nhận màn hình thứ hai · [345](../AIO_PC_Doctor/TroubleshootCatalog.cs#L345)
- Phím chậm/bị bỏ qua (Filter Keys) · [346](../AIO_PC_Doctor/TroubleshootCatalog.cs#L346)
- Bàn phím gõ sai ký tự · [347](../AIO_PC_Doctor/TroubleshootCatalog.cs#L347)
- Chuột giật/nhảy con trỏ · [348](../AIO_PC_Doctor/TroubleshootCatalog.cs#L348)
- Touchpad không hoạt động · [349](../AIO_PC_Doctor/TroubleshootCatalog.cs#L349)
- Thiết bị Bluetooth không ghép được · [350](../AIO_PC_Doctor/TroubleshootCatalog.cs#L350)
- Thiết bị HID lỗi Code 43 · [351](../AIO_PC_Doctor/TroubleshootCatalog.cs#L351)
- Bảo vệ Defender đang tắt · [352](../AIO_PC_Doctor/TroubleshootCatalog.cs#L352)
- Phát hiện mối đe dọa/đã cách ly · [353](../AIO_PC_Doctor/TroubleshootCatalog.cs#L353)
- Firewall chặn ứng dụng · [354](../AIO_PC_Doctor/TroubleshootCatalog.cs#L354)
- Chữ ký Defender đã cũ · [355](../AIO_PC_Doctor/TroubleshootCatalog.cs#L355)
- Cảnh báo chứng chỉ không tin cậy · [356](../AIO_PC_Doctor/TroubleshootCatalog.cs#L356)
- Dấu hiệu mã độc tống tiền/file bị mã hóa · [357](../AIO_PC_Doctor/TroubleshootCatalog.cs#L357)

### 101 ·  Hướng dẫn kiểm tra RAM

[AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L750)

- Mở Windows Memory Diagnostic… · [773](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L773)
- Trang chính thức MemTest86 · [777](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L777)
- Trang chính thức MemTest86+ · [780](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L780)

### 102 ·  Sức khỏe ổ đĩa

[AIO_PC_Doctor/Controls/DiskHealthPanel.cs](../AIO_PC_Doctor/Controls/DiskHealthPanel.cs#L1)

- Làm mới · [56](../AIO_PC_Doctor/Controls/DiskHealthPanel.cs#L56)
- Xuất HTML · [58](../AIO_PC_Doctor/Controls/DiskHealthPanel.cs#L58)
- Xuất JSON · [60](../AIO_PC_Doctor/Controls/DiskHealthPanel.cs#L60)
- Xuất CSV · [62](../AIO_PC_Doctor/Controls/DiskHealthPanel.cs#L62)

### 103 · Ổ đĩa Đo hiệu năng

[AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L480)

- Chọn… · [511](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L511)
- Chạy đo tốc độ · [525](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L525)
- Hủy · [528](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L528)

### 104 · Ổ đĩa Phân vùng

[AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L640)

- Làm mới · [673](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L673)
- Mở Disk Management của Windows · [675](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L675)

### 105 · Thiết bị Thiết bị PnP

[AIO_PC_Doctor/Controls/DeviceDriverPanel.cs](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L114)

- Refresh Devices · [118](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L118)
- Scan Hardware Changes · [119](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L119)
- Open Device Manager · [120](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L120)
- Chỉ hiện lỗi / cảnh báo · [121](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L121)

### 106 · Thiết bị Sao lưu & cài driver

[AIO_PC_Doctor/Controls/DeviceDriverPanel.cs](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L145)

- Refresh Drivers · [160](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L160)
- Backup All Drivers · [161](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L161)
- Install from Folder (.inf) · [162](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L162)
- Remove Selected OEM · [163](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L163)
- Microsoft Catalog Search · [164](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L164)
- Official Vendor Page · [165](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L165)
- Install Guidance · [166](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L166)
- Hướng dẫn quay lại · [167](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L167)
- Verify Downloaded Installer · [168](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L168)
- Run Verified Installer · [169](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L169)

### 107 · Thiết bị Hồ sơ Wi-Fi

[AIO_PC_Doctor/Controls/DeviceDriverPanel.cs](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L216)

- Refresh Profiles · [220](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L220)
- Export Encrypted Wi-Fi · [221](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L221)
- Import Encrypted Wi-Fi · [222](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L222)
- Backup Plaintext XML (legacy) · [223](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L223)
- Restore Wi-Fi XML · [224](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L224)
- Bao gồm mật khẩu trong xuất mã hóa (tùy chọn) · [225](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L225)
- DPAPI thay vì cụm mật khẩu (chỉ cùng PC/người dùng) · [233](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L233)
- Hiện mật khẩu Wi-Fi đã lưu · [241](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L241)

### 108 · Thiết bị Sức khỏe & quản trị

[AIO_PC_Doctor/Controls/DeviceDriverPanel.cs](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L265)

- Run Health Check · [279](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L279)
- Tạo điểm khôi phục… · [298](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L298)
- Device Manager · [307](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L307)
- Services · [308](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L308)
- Event Viewer · [309](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L309)
- Resource Monitor · [310](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L310)
- System Info · [311](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L311)
- DirectX Diag · [312](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L312)
- Network Adapters · [313](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L313)
- Programs & Features · [314](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L314)
- Group Policy · [315](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L315)
- Run SFC /scannow · [316](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L316)
- Run DISM RestoreHealth · [317](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L317)
- Reset Winsock & IP · [318](../AIO_PC_Doctor/Controls/DeviceDriverPanel.cs#L318)

### 109 ·  Hoạt động thư mục

[AIO_PC_Doctor/Forms/MainForm.DiskActivity.cs](../AIO_PC_Doctor/Forms/MainForm.DiskActivity.cs#L1)

- Chọn thư mục (dịch / gom thủ công)
- Toàn ổ đĩa (dịch / gom thủ công)
- Bắt đầu (dịch / gom thủ công)
- Dừng (dịch / gom thủ công)
- Thêm (dịch / gom thủ công)
- Xóa (dịch / gom thủ công)
- Xóa tất cả (dịch / gom thủ công)
- Xuất… (dịch / gom thủ công)
- Mở vị trí (dịch / gom thủ công)
- Sao chép đường dẫn (dịch / gom thủ công)
- Loại trừ thư mục (dịch / gom thủ công)

## Dọn dẹp & Tiện ích · 21

### 110 ·  Dọn dẹp

[AIO_PC_Doctor/Forms/MainForm.Cleaner.cs](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L1)

- Cleanmgr ... · [3593](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3593)
- Phân tích · [3608](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3608)
- Chọn tất cả · [3625](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3625)
- Dọn dẹp · [3656](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L3656)
- Báo cáo lỗi · [4119](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4119)
- Các tệp tạm thời · [4133](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4133)
- Dọn sạch thùng rác · [4147](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4147)
- BSOD minidumps · [4161](../AIO_PC_Doctor/Forms/MainForm.Designer.cs#L4161)
- Chrome · Bộ nhớ đệm · [42](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L42)
- Chrome · Cookies · [42](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L42)
- Chrome · Lịch sử · [42](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L42)
- Chrome · Phiên · [42](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L42)
- Chrome · Mật khẩu · [42](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L42)
- Firefox · Bộ nhớ đệm · [43](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L43)
- Firefox · Cookies · [43](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L43)
- Firefox · Lịch sử · [43](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L43)
- Edge · Bộ nhớ đệm · [44](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L44)
- Edge · Cookies · [44](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L44)
- Edge · Lịch sử · [44](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L44)
- Edge · Phiên · [44](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L44)
- Brave · Bộ nhớ đệm · [45](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L45)
- Brave · Cookies · [45](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L45)
- Brave · Lịch sử · [45](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L45)
- Brave · Phiên · [45](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L45)
- Brave · Mật khẩu · [45](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L45)
- Internet Explorer · Bộ nhớ đệm · [46](../AIO_PC_Doctor/Forms/MainForm.Cleaner.cs#L46)

### 111 ·  Tệp đang bị khóa

[AIO_PC_Doctor/Forms/MainForm.FileHandles.cs](../AIO_PC_Doctor/Forms/MainForm.FileHandles.cs#L1)

- Chọn tệp (dịch / gom thủ công)
- Tìm (dịch / gom thủ công)
- Chọn tất cả (dịch / gom thủ công)
- Dừng (dịch / gom thủ công)

### 112 · Xóa an toàn Chọn phương pháp

[AIO_PC_Doctor/Controls/SecureErasePanel.cs](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L169)

- Đề xuất · [214](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L214)

### 113 · Xóa an toàn Tệp & thư mục

[AIO_PC_Doctor/Controls/SecureErasePanel.cs](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L255)

- Duyệt file… · [275](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L275)
- Duyệt thư mục… · [276](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L276)
- Xem trước (chỉ đọc) · [277](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L277)
- Xóa file đã xem trước… · [324](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L324)
- Hủy · [329](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L329)

### 114 · Xóa an toàn Vùng trống

[AIO_PC_Doctor/Controls/SecureErasePanel.cs](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L486)

- Duyệt thư mục… · [501](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L501)
- Xem trước (chỉ đọc) · [502](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L502)
- Lau không gian trống… · [530](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L530)
- Hủy · [535](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L535)

### 115 · Xóa an toàn Purge / Destroy

[AIO_PC_Doctor/Controls/SecureErasePanel.cs](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L659)

- Làm mới ổ đĩa (chỉ đọc) · [674](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L674)
- Bật Purge có hướng dẫn · [704](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L704)
- Hiện các bước hướng dẫn… · [738](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L738)
- Tạo biên bản Purge… · [759](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L759)
- Tạo hồ sơ chứng thực… · [821](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L821)

### 116 · Xóa an toàn Biên bản

[AIO_PC_Doctor/Controls/SecureErasePanel.cs](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1317)

- Làm mới · [1330](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1330)
- Mở thư mục · [1331](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1331)
- Xuất HTML… · [1332](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1332)
- Xuất TXT… · [1334](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1334)
- Xuất JSON… · [1336](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1336)
- Xác minh chuỗi hồ sơ · [1343](../AIO_PC_Doctor/Controls/SecureErasePanel.cs#L1343)

### 117 · Phục hồi Thùng rác

[AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L102)

- Làm mới · [110](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L110)
- Khôi phục tới thư mục đã chọn · [112](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L112)
- Khôi phục về thư mục gốc · [115](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L115)
- Hủy · [118](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L118)
- Chọn… · [128](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L128)

### 118 · Phục hồi Shadow Copy

[AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L142)

- Làm mới bản chụp · [151](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L151)
- Hủy · [156](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L156)
- Liệt kê · [165](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L165)
- Lên một cấp · [167](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L167)
- Chọn… · [177](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L177)
- Khôi phục mục đã chọn tới thư mục đích · [179](../AIO_PC_Doctor/Controls/RecoveryDiskPanels.cs#L179)

### 119 ·  Tìm tệp nhanh

[AIO_PC_Doctor/Controls/SuppCPanels.cs](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L530)

- Chọn… · [555](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L555)
- Tìm · [569](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L569)
- Hủy · [571](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L571)
- Mở vị trí · [574](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L574)
- Sao chép đường dẫn · [576](../AIO_PC_Doctor/Controls/SuppCPanels.cs#L576)

### 120 ·  Công cụ PDF

[AIO_PC_Doctor/Controls/PdfToolsPanel.cs](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L1)

- Thông tin PDF... · [69](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L69)
- Gộp PDF... · [71](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L71)
- Trình chỉnh sửa trực quan... · [72](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L72)
- Trích xuất trang... · [73](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L73)
- Tách PDF... · [74](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L74)
- Xóa trang... · [75](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L75)
- Xoay trang... · [76](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L76)
- Thêm ảnh... · [80](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L80)
- Images to PDF... · [83](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L83)
- Bảo vệ PDF... · [85](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L85)
- Mở khóa PDF... · [86](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L86)
- Watermark... · [87](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L87)
- Hủy · [97](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L97)
- Nén dung lượng PDF... · [145](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L145)
- Trích xuất ảnh JPEG từ PDF... · [146](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L146)
- Sắp xếp lại thứ tự trang... · [148](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L148)
- Đánh số trang... · [149](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L149)
- Sửa Metadata PDF... · [150](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L150)
- Đóng dấu ảnh chữ ký... · [152](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L152)
- Chèn chữ vào trang... · [153](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L153)
- Tô sáng vùng trang... · [154](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L154)
- Vẽ hình đánh dấu... · [155](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L155)
- Thêm ghi chú dính... · [156](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L156)
- Xóa ảnh đang chọn khỏi danh sách · [158](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L158)
- Xóa toàn bộ danh sách ảnh · [159](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L159)
- Thêm công cụ ▾ · [161](../AIO_PC_Doctor/Controls/PdfToolsPanel.cs#L161)

### 121 ·  Trình sửa PDF

[AIO_PC_Doctor/Controls/PdfVisualForm.cs](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L1)

- Mở PDF... · [119](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L119)
- Trang trước · [123](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L123)
- Trang sau · [126](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L126)
- Vừa chiều rộng · [138](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L138)
- Vừa trang · [141](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L141)
- 100% · [144](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L144)
- Thu nhỏ - · [147](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L147)
- Phóng to + · [150](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L150)
- Xoay trái · [153](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L153)
- Xoay phải · [157](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L157)
- Xóa trang đã chọn · [161](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L161)
- Trích trang đã chọn... · [165](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L165)
- Tách trang đã chọn... · [169](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L169)
- Đặt lại · [173](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L173)
- Lưu bản sao... · [177](../AIO_PC_Doctor/Controls/PdfVisualForm.cs#L177)

### 122 ·  Chụp màn hình

[AIO_PC_Doctor/Controls/ScreenshotPanel.cs](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L1)

- Chụp toàn màn hình · [56](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L56)
- Chụp cửa sổ đang hoạt động · [58](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L58)
- Chụp vùng... · [60](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L60)
- Hoàn tác · [103](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L103)
- Sao chép vào clipboard · [118](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L118)
- Lưu PNG... · [120](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L120)
- Lưu JPG... · [122](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L122)
- Xóa lịch sử · [148](../AIO_PC_Doctor/Controls/ScreenshotPanel.cs#L148)

### 123 ·  Nén tệp, ảnh & PDF

[AIO_PC_Doctor/Controls/FileCompressorPanel.cs](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L1)

- Thêm file... · [83](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L83)
- Thêm thư mục... · [85](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L85)
- Xóa mục chọn · [87](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L87)
- Xóa hàng đợi · [89](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L89)
- Duyệt... · [130](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L130)
- Nén hàng đợi · [132](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L132)
- Hủy · [134](../AIO_PC_Doctor/Controls/FileCompressorPanel.cs#L134)

### 124 · Kiểm tra tệp Mã băm

[AIO_PC_Doctor/Controls/FileHashPanel.cs](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L60)

- Sao chép · [72](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L72)
- Chọn tệp... · [90](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L90)
- Tính hash · [101](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L101)

### 125 · Kiểm tra tệp Tệp trùng

[AIO_PC_Doctor/Controls/FileHashPanel.cs](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L125)

- Chọn thư mục... · [135](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L135)
- Tìm tệp trùng · [143](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L143)
- Hủy · [145](../AIO_PC_Doctor/Controls/FileHashPanel.cs#L145)

### 126 ·  Lịch sử USB

[AIO_PC_Doctor/Controls/UsbHistoryPanel.cs](../AIO_PC_Doctor/Controls/UsbHistoryPanel.cs#L1)

- Làm mới · [65](../AIO_PC_Doctor/Controls/UsbHistoryPanel.cs#L65)
- Xuất CSV... · [85](../AIO_PC_Doctor/Controls/UsbHistoryPanel.cs#L85)

### 127 · Sao chép Hàng chờ

[AIO_PC_Doctor/Controls/CopyQueuePanel.cs](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L220)

- Xem trước (listing) · [247](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L247)
- Chạy hàng chờ · [253](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L253)
- Tạm dừng · [255](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L255)
- Hủy job · [258](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L258)
- Hủy hàng chờ · [261](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L261)
- Xuất nhật ký... · [293](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L293)
- Thêm job · [345](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L345)
- Nhân bản · [346](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L346)
- Xóa job · [347](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L347)
- ↑ · [348](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L348)
- ↓ · [349](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L349)
- Lưu preset... · [350](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L350)
- Mở preset... · [352](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L352)
- Thêm file... · [405](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L405)
- Thêm thư mục... · [407](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L407)
- Bỏ nguồn · [409](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L409)
- Chọn... · [432](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L432)
- Kiểm tra kết nối · [433](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L433)
- Lưu mật khẩu (DPAPI) · [447](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L447)
- Xóa mật khẩu · [449](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L449)

### 128 · Sao chép Lịch sao chép

[AIO_PC_Doctor/Controls/CopyQueuePanel.cs](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L600)

- Đăng ký / Sửa job · [661](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L661)
- Xóa job đã chọn · [670](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L670)
- Mở Windows Task Scheduler · [672](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L672)
- Làm mới trạng thái · [675](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L675)
- Bật · [677](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L677)
- Tắt · [679](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L679)
- Chạy ngay · [681](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L681)
- Xem nhật ký gần nhất · [683](../AIO_PC_Doctor/Controls/CopyQueuePanel.cs#L683)

### 129 ·  Gắn & ghi ISO

[AIO_PC_Doctor/Controls/IsoToolsPanel.cs](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L1)

- Chọn ISO... · [88](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L88)
- Gắn ISO · [110](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L110)
- Tháo ổ · [117](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L117)
- Mở ổ đĩa · [124](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L124)
- Ghi đĩa bằng Windows · [126](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L126)
- Kiểm chứng SHA-256 · [133](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L133)
- Hủy · [140](../AIO_PC_Doctor/Controls/IsoToolsPanel.cs#L140)

### 130 ·  Xem Hex

[AIO_PC_Doctor/Controls/HexViewerPanel.cs](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L1)

- Chọn tệp... · [102](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L102)
- Trang trước · [111](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L111)
- Trang sau · [113](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L113)
- Nhảy tới · [127](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L127)
- Tìm tiếp · [145](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L145)
- Hủy · [147](../AIO_PC_Doctor/Controls/HexViewerPanel.cs#L147)

## Báo cáo & Kiểm toán · 17

### 131 ·  Xuất & gửi báo cáo

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L300)

- Save config.js · [309](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L309)
- Reload config.js · [310](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L310)
- Export & View HTML · [311](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L311)
- Export PDF (print) · [312](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L312)
- Xuất báo cáo nhanh · [313](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L313)
- Xuất CMDB · [314](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L314)
- Send Audit Report · [339](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L339)

### 132 · Kênh gửi Teams

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L355)

- Validate (no send) · [365](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L365)
- Test Send · [366](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L366)

### 133 · Kênh gửi Slack

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L382)

- Validate (no send) · [396](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L396)
- Test Send · [397](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L397)

### 134 · Kênh gửi Discord

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L415)

- Validate (no send) · [427](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L427)
- Test Send · [428](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L428)

### 135 · Kênh gửi Telegram

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L445)

- Validate (no send) · [457](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L457)
- Test Send · [458](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L458)

### 136 · Kênh gửi Email SMTP

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L475)

- Validate (no send) · [513](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L513)
- Test Send · [514](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L514)

### 137 · Kênh gửi Nhật ký gửi & thử lại

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L535)

- Retry selected · [560](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L560)
- Retry due now · [561](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L561)
- Clear finished · [562](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L562)
- Clear all · [563](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L563)

### 138 · Kênh gửi Quyền riêng tư & bí mật

[AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L582)

- Protect secrets now (DPAPI) · [634](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L634)
- Restore plaintext to config.js · [635](../AIO_PC_Doctor/Controls/ApplicationConfigPanel.cs#L635)

### 139 · Tài sản Kiểm kê

[AIO_PC_Doctor/Controls/AssetSchedulePanel.cs](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L106)

- Collect Inventory · [148](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L148)
- Save User / Department · [150](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L150)
- Xuất JSON… · [152](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L152)
- Xuất CSV… · [154](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L154)
- Save as Baseline Snapshot · [156](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L156)

### 140 · Tài sản So sánh thay đổi

[AIO_PC_Doctor/Controls/AssetSchedulePanel.cs](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L184)

- Collect & Compare · [194](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L194)
- Export Diff (.txt)… · [196](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L196)

### 141 · Tài sản Lịch tuần

[AIO_PC_Doctor/Controls/AssetSchedulePanel.cs](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L218)

- Create / Update Weekly Task · [254](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L254)
- Remove Weekly Task · [256](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L256)
- Refresh Status · [258](../AIO_PC_Doctor/Controls/AssetSchedulePanel.cs#L258)

### 142 · Cảnh báo Trung tâm thông báo

[AIO_PC_Doctor/Controls/NotificationAuditPanel.cs](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L121)

- Kiểm tra ngay · [133](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L133)
- Đánh dấu đã đọc · [135](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L135)
- Hoãn 24 giờ · [137](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L137)
- Bỏ qua · [140](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L140)
- Đánh dấu tất cả đã đọc · [143](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L143)

### 143 · Cảnh báo Ngưỡng cảnh báo

[AIO_PC_Doctor/Controls/NotificationAuditPanel.cs](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L261)

- Lưu cài đặt · [319](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L319)
- Chấp nhận khởi động hiện tại làm mốc · [321](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L321)

### 144 · Cảnh báo Nhật ký kiểm toán

[AIO_PC_Doctor/Controls/NotificationAuditPanel.cs](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L443)

- Xác minh chuỗi · [455](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L455)
- Xuất bản sao nhật ký... · [457](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L457)
- Làm mới · [459](../AIO_PC_Doctor/Controls/NotificationAuditPanel.cs#L459)

### 145 · Bằng chứng Gói chẩn đoán

[AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L98)

- Tạo gói chẩn đoán... · [143](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L143)
- Hủy · [145](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L145)

### 146 · Bằng chứng Snapshot trước & sau

[AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L231)

- Chụp snapshot · [255](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L255)
- Hủy · [257](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L257)
- So sánh với hiện tại · [278](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L278)
- So sánh hai mục đã chọn · [280](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L280)
- Xuất diff... · [282](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L282)
- Xóa snapshot · [285](../AIO_PC_Doctor/Controls/DiagnosticSnapshotPanel.cs#L285)

### 147 ·  Cloud Readiness · cục bộ

[AIO_PC_Doctor/Controls/CloudReadinessPanel.cs](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L1)

- Lưu cài đặt cục bộ · [60](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L60)
- Xác thực endpoint (không mạng) · [62](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L62)
- Xem trước payload kiểm kê đội máy · [77](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L77)
- Xem trước payload cảnh báo · [80](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L80)
- Xem trước payload kiểm toán · [83](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L83)
- Xác minh gói script (cục bộ, không bao giờ chạy) · [95](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L95)
- Bật endpoint đám mây tương lai (chỉ cờ sẵn sàng) · [50](../AIO_PC_Doctor/Controls/CloudReadinessPanel.cs#L50)

## Cài đặt · 7

### 148 ·  Hành vi

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L176)

- Truy cập nhanh · [176](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L176)
- Khởi động cùng Windows · [176](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L176)
- Nhận biết DPI · [176](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L176)

### 149 ·  Giao diện

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L178)

- Sáng / tối (dịch / gom thủ công)
- Màu nhấn (dịch / gom thủ công)

### 150 ·  Ngôn ngữ

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L180)

- Tiếng Việt (dịch / gom thủ công)
- English (dịch / gom thủ công)
- 简体中文 (dịch / gom thủ công)

### 151 ·  Cập nhật

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L182)

- Cập nhật khi khởi động · [182](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L182)
- Kiểm tra cập nhật (dịch / gom thủ công)
- Mở GitHub Releases (dịch / gom thủ công)

### 152 ·  Sao lưu cài đặt

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L184)

- Xuất cài đặt (dịch / gom thủ công)
- Nhập cài đặt (dịch / gom thủ công)

### 153 ·  Khắc phục sự cố

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L186)

- Mở thư mục logs (dịch / gom thủ công)
- Sao chép chẩn đoán (dịch / gom thủ công)
- Xem lỗi (dịch / gom thủ công)
- Mở thư mục cấu hình (dịch / gom thủ công)
- Sửa chữa (dịch / gom thủ công)
- Củng cố chính sách (dịch / gom thủ công)

### 154 ·  Giới thiệu

[AIO_PC_Doctor/Forms/MainForm.Options.cs](../AIO_PC_Doctor/Forms/MainForm.Options.cs#L188)

