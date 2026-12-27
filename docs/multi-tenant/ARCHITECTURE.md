# ADR 001 · Mỗi tenant một database và tiến trình

Đã được chủ dự án chọn cho SQL Server 2014. Shared schema tiết kiệm tài nguyên nhưng phải sửa mọi đường SQL và khóa ngoại. [SQL Server RLS](https://learn.microsoft.com/en-us/sql/relational-databases/security/row-level-security) có từ 2016. Schema riêng vẫn cần đổi mapping bảng dbo và giới hạn quyền theo schema. Database riêng giữ tên bảng, khóa và mã sinh, hỗ trợ tách máy khi tăng tải. Đổi lại cần triển khai và nâng cấp theo từng tenant.

Platform quản lý catalog. Tenant có thể có tổ chức, chi nhánh, phòng ban và người dùng. Một định danh platform liên kết nhiều tài khoản cục bộ qua membership. Mỗi instance chỉ đọc một database nghiệp vụ đã gắn định danh. Chuyển tenant bằng chuyển origin và đăng nhập lại. Không truyền bearer qua URL. Di chuyển từng khách hàng đã xác thực sang catalog rỗng, đối chiếu và chuyển DNS sau khi đạt điều kiện.
