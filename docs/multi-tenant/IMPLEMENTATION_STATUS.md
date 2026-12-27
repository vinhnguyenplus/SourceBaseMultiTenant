# Trạng thái

- A · CURRENT_ARCHITECTURE, IMPACT_ANALYSIS, IMPLEMENTATION_PLAN. Kiểm kê git và catalog chỉ đọc. Build API ban đầu thành công. Chưa đọc từng file các biến thể.
- B · ARCHITECTURE. Chủ dự án chọn database và tiến trình riêng. SQL Server 2014, dữ liệu nhiều khách hàng. Chưa có mapping.
- C · DB/tenant/{catalog,bind,seed}.sql. SQL Express 2014 tạo catalog thử, chạy lại và seed 7 membership thành công sau khi bật QUOTED_IDENTIFIER. Chưa chuyển dữ liệu thật.
- D–G · TenantContext.cs, TenantGate.cs, TenantManagement.cs, Startup.cs. Release build thành công, 2 cảnh báo. JWT và token DB, quyền theo module, chặn ngoài danh sách, template có phiên bản. Chưa đủ điều kiện production. Các bước sau chỉ chạy sandbox.
- H · Tenant.vue, Login.vue, router/index.js, api/http.js. Build Vite thành công, cảnh báo chunk lớn. Chưa kiểm thử trình duyệt.
- I · Inventory.ps1, mapping.example.csv, preflight.sql, inventory.csv. 57 bảng có khóa chính, 2 tài khoản chưa mapping. Chặn cutover.
- J · tests/tenant/integration.mjs, customer-copy.sql, TenantFiles.cs, Logger.cs, tenantMetadata.js và tenantMetadata.spec.js. Hai process SQL Express, 16 request song song, test file, module, membership và copy thử 2 dòng đã chạy. Release, Vite và 2 Vitest thành công. Xem TEST_CASES.md.
- K · README.md, AGENTS.md, DATABASE_DESIGN, TENANT_CONTEXT, DYNAMIC_CRUD_INTEGRATION, METADATA_MANAGEMENT, RBAC_MATRIX, SECURITY, MIGRATION_GUIDE, USER_GUIDE, TEST_CASES và TEST_RESULTS. Kiểm tra build legacy và captcha. Chưa nghiệm thu.

## Chặn triển khai thật

Không có mapping khách hàng, tài khoản, quyền, quan hệ, workflow hoặc file của VP_App. Không chạy backfill thật. Chưa kiểm tra từng dòng source các phiên bản cũ. Chưa thử restore, phân quyền tài khoản SQL thực tế hoặc E2E trình duyệt. Chưa có GLOBAL, BRANCH theo dòng, sửa scope ở coder, custom form, template dependency/merge, SSO, hỗ trợ truy cập tạm thời, ưu tiên cấu hình, audit đầy đủ, quota hay migration toàn bộ. File cá nhân có API riêng. Upload cũ, export, import, job, workflow, hub và custom action chưa được mở. Không dùng cho production.

## Bổ sung kiểm thử mục 6
Đã chạy tests/tenant/browser.mjs và integration.mjs trên A/B giả lập. Đã kiểm tra giao diện chuyển tenant bằng phiên JWT thử, đọc sau migration và thu hồi A2. Chưa thử login thực. Xem TEST_RESULTS.md và TEST_CASES.md cho phạm vi mới nhất.
