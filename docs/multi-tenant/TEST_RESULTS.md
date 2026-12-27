# Kết quả kiểm thử

- Backend dotnet build vol.api/VOL.WebApi -c Release thành công. Lần build lại có CS1570 ở HomePageMessageHub và ASP0001 ở Startup. Hai nhánh middleware đều có thứ tự Routing, Authentication, Authorization, Endpoints. Cần rà lại trước phát hành.
- Frontend Vite build thường và VITE_TENANCY=true thành công. Có cảnh báo kích thước chunk trên 500 kB. Vitest chạy tenantMetadata.spec.js, 2/2 đạt.
- node tests/tenant/integration.mjs trả mã 0. Catalog cuối VOL_MTTest_ede01dd6eb, DB A và B thêm hậu tố 1 và 2. Hai instance .NET thật, schema 57 bảng mỗi DB, fixture JWT do test ký bằng khóa tạm. Tài khoản local fixture có Role_Id=1 để kiểm tra riêng cổng tenant. Chưa kiểm tra đầy đủ filter VOL của user thông thường. Không có dữ liệu thật trong fixture.
- SQL Express 2014 chạy catalog 2 lần, seed, migration thử có mapping và kiểm tra thiếu mapping. Đã giữ bộ cuối, dọn các bộ trước. Xem TEST_CASES.md để phân biệt mức độ kiểm thử. Lỗi logger ElapsedTime xuất hiện ở lần đầu, đã bỏ sao chép payload sang logger cũ cho request có đánh dấu tenant.
- Chạy bản Release mới chế độ legacy Development trên loopback tạm, captcha 200. Hai dịch vụ local 9990 và 9991 đã trả 200 ở trang chủ và captcha. Chưa chạy E2E trình duyệt, đăng nhập bằng mật khẩu, backup/restore, test hiệu năng tải lớn hoặc test trên SqlSugar. Không có kết luận an toàn production.

## Kiểm tra bổ sung mục 6 trên tenant giả lập

Bộ mới VOL_MTTest_cb93f42455, thêm hậu tố 1 và 2 cho DB nghiệp vụ. Build Release incremental và Vite tenant thành công. Hai Vitest đạt. Integration và Edge chạy thành công sau khi sửa cách nạp phiên thử cho B bằng điều hướng toàn trang. Trang A hiện ADMIN, OnlyA, A custom. Chọn B chuyển sang trang login trống phiên. Sau khi cấp JWT thử, B hiện VIEWER, OnlyB, Customer và không có tab thành viên. Không thử mật khẩu, captcha hay reverse proxy thật. Phiên fixture thay thế đăng nhập. Địa chỉ .example.test chỉ tồn tại trong browser test.

API đã đọc đúng hai tập bản ghi sau migration. Cấp rồi thu hồi A2 thay đổi mã trả về 403 → 200 → 403. Menu, thiết kế form, Builder, workflow, Quartz run/start, SignalR negotiate, import multipart và export đều trả 403. Đây là kiểm tra chặn truy cập. Chưa nghiệm thu chiều cho phép, GLOBAL, lọc từng dòng BRANCH hoặc tạo CRUD mới.

Chạy lại từ root sau khi build Release và build vol.web với VITE_TENANCY=true. Yêu cầu Edge cài sẵn.

```powershell
npm.cmd install --prefix "$env:TEMP/vol-tenant-browser" --no-save --no-audit --no-fund playwright-core
$env:NODE_PATH="$env:TEMP/vol-tenant-browser/node_modules"
$env:VOL_BROWSER_TEST='1'
node tests/tenant/integration.mjs
```
