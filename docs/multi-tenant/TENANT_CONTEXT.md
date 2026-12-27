# Vòng đời request

Startup bật TenantGate khi có section Tenancy. Middleware sau UseAuthentication và trước UseAuthorization, dùng tenant cố định của process. Khi khởi động, Id phải trùng Sys_TenantBinding. API legacy kiểm tra bảng đánh dấu trên SQL Server để tránh chạy sai chế độ.

1. Từ chối header X-Tenant-Id và query tenantId. Đọc trạng thái tenant từ catalog. Chỉ ACTIVE có thể tiếp tục.
2. Cho phép login và captcha. Các request khác phải có JWT hợp lệ, jti là LocalUserId, tài khoản Enable=1 và bearer khớp Token trong DB.
3. Tìm membership theo (TenantId, LocalUserId). INVITED chỉ được POST /api/tenant/accept. Đọc lại quyền và assignment mỗi lần. X-Branch-Id phải được gán.
4. TenantContext.Require(http) đọc context của request. UserId là định danh platform. LocalUserId dùng cho VOL. RequestId và CorrelationId lấy từ server. Dọn Items trong finally. Không lấy context từ static hay request khác.
5. GET /api/tenant/context trả về các lựa chọn và module. Chuyển origin bắt buộc đăng nhập lại. Không dùng token của A ở B.

Không truyền context sang tác vụ nền. Chặn Quartz, hub, workflow khởi tạo tự động và route ngoài danh sách ở chế độ tenant. Việc khóa có hiệu lực tại request tiếp theo. Chưa hủy request đang chạy hoặc buộc đổi JWT sau khi khôi phục.
