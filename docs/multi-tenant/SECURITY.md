# Ranh giới bảo mật và điều kiện triển khai

Chỉ dùng thử. Không dùng quyền Windows sysadmin của fixture khi phục vụ khách hàng. Cần danh tính SQL riêng cho từng DB, không cho phép đọc catalog tenant khác, linked server, TRUSTWORTHY, quyền DDL hay thay binding. Tài khoản catalog hiện cần đọc và ghi bảng trực tiếp. Trước production phải giới hạn theo tenant bằng thủ tục có phân quyền hoặc API quản trị riêng và kiểm tra tài khoản thực tế.

Giữ API legacy và Builder trong mạng nội bộ. Cấm route công khai đến VP_App. Cấu hình một origin HTTPS riêng cho mỗi UI và API, proxy cùng origin, JWT key và thư mục riêng. Xác thực chủ sở hữu Origin trước khi tạo tenant. Hạn chế CORS ở proxy. Không tái sử dụng mã tài khoản local. Chưa xác minh tài khoản đích khi platform mời, cần quản trị viên kiểm tra mapping.

Memory cache cô lập theo process. TenantGate từ chối Redis. Không cache quyền catalog. Cache quyền VOL cũ có thể chậm cập nhật. API file cá nhân dùng GUID dưới PrivateFiles/TenantId/MembershipId, POST octet-stream tối đa 10 MiB, GET hoặc DELETE theo ID. Không đặt thư mục trong web root hoặc cho phép symlink. Chưa có ACL chia sẻ, quét virus, quota hay chuyển file cũ. Không phục vụ Upload tĩnh trong chế độ tenant.

Sys_TenantAudit ghi mã HTTP, tenant, user, membership, branch, request và action sau kiểm tra context. Sự kiện quản trị ghi trong transaction. Logger cũ không sao chép payload request tenant. Chưa ghi đủ old/new, record ID, đăng nhập thành công ở mức nghiệp vụ, từ chối trước context và switch. Mã 200 có thể chứa lỗi nghiệp vụ VOL. Cần audit bền vững khi DB audit lỗi. Không cho phép mở lại job, SignalR, workflow, import, export hay SQL tùy chỉnh khi chưa có test riêng.
