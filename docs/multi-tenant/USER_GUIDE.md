# Chạy thử

Đọc MIGRATION_GUIDE.md trước. Test tự động độc lập với hai server local đang chạy. Không trỏ API tenant vào VP_App. Fixture không chứa mật khẩu đăng nhập. Không cung cấp mặc định tài khoản quản trị.

## Cấu hình bản thử thủ công

Dùng một bản publish, thư mục làm việc, process identity, origin và DB riêng cho mỗi tenant. Cài schema VOL trong DB riêng rồi bind đúng ID. Cấp tài khoản local hợp lệ và tạo mapping được phê duyệt trong Sys_PlatformUser, Sys_TenantMembership và Sys_MembershipRole. Chỉ bootstrap IsAdmin trên host quản trị. Token được tạo khi login. Cấu hình biến môi trường ngoài git.

| Biến | Giá trị |
|---|---|
| Tenancy__Id | Số dương trùng binding |
| Tenancy__Catalog | Kết nối catalog quản trị |
| Tenancy__PlatformHost | true chỉ trên host quản trị |
| Tenancy__PrivateFiles | Đường dẫn tuyệt đối ngoài web root, tùy chọn |
| Connection__DbConnectionString | SQL Server của đúng tenant |
| Connection__DBType | MsSql |
| Connection__UseRedis | false |
| Secret__JWT | Khóa ngẫu nhiên riêng từng host, tối thiểu 32 ký tự |
| Kestrel__Endpoints__Local__Url | Địa chỉ loopback riêng cho process sau reverse proxy |

Trong vol.web chạy PowerShell

```powershell
$env:VITE_TENANCY='true'
npm.cmd run build
npm.cmd run test:unit -- run src/views/tenantMetadata.spec.js --threads false
```

Phục vụ dist và proxy /api trên cùng origin HTTPS. Sau login mở /#/tenant. Ở host platform, tạo hồ sơ, chọn dòng để sửa hoặc mời tài khoản đã tồn tại. Tenant mới ở PENDING. Cấp DB, process, account và module trước khi ACTIVE. Tài khoản INVITED đăng nhập vào đúng host để chấp nhận. Chuyển tenant sẽ xóa thông tin Vuex của phiên cũ và mở trang đăng nhập origin đích.

Tab Module hỗ trợ phát hành template, gán phiên bản và grant theo role khi có quyền platform. Cần phân quyền VOL hiện có. Xem METADATA_MANAGEMENT.md để cấu hình cột. Tenant admin có thể thay nhãn, ẩn cột, đổi role, khóa thành viên và gán chi nhánh. Không sử dụng tenant thử cho dữ liệu có yêu cầu giới hạn theo chi nhánh.
