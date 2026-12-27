# Phân quyền

| Chủ thể | Quyền | Giới hạn |
|---|---|---|
| Platform user có IsAdmin và PlatformHost | Tạo tenant, cập nhật hồ sơ, trạng thái tenant khác, mời tài khoản, publish, assign, grant | Cần membership hoạt động ở host quản trị. Không tự có quyền CRUD |
| ADMIN cục bộ | Quản lý membership, đổi role, tạo và gán chi nhánh, settings, override | Không tự đổi role hoặc sửa membership của platform admin |
| Role do catalog cấp | Các cặp Entity và ActionName đã grant | Module phải bật và qua quyền VOL hiện hữu |
| INVITED | Nhận lời mời bằng tài khoản cục bộ tương ứng | Không có dữ liệu nghiệp vụ |
| SUSPENDED, REMOVED | Không có quyền nghiệp vụ | Đọc lại trạng thái mỗi request |

Không hỗ trợ truy cập support xuyên tenant. Vai trò ADMIN, STAFF, VIEWER được seed khi tạo tenant. Schema chứa nhiều role, thao tác đổi role hiện dành cho membership có một role. Tài khoản local phải được cấp riêng. Chưa hỗ trợ tenant admin tự liên kết một danh tính platform mới.
