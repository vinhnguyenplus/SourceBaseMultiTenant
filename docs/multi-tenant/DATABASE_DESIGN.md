# Thiết kế dữ liệu

DB/tenant/catalog.sql tạo catalog riêng trên SQL Server 2014. Sys_Tenant giữ thông tin liên hệ, cấu hình và trạng thái. Code và Origin duy nhất. Sys_PlatformUser là định danh chung. Sys_TenantMembership liên kết UserId với một LocalUserId trong Sys_User từng database. Hai khóa duy nhất theo tenant ngăn gán trùng. IsDefault chỉ được bật một lần cho mỗi người. JoinedAt dùng UTC.

Sys_TenantRole và Sys_MembershipRole gắn vai trò theo tenant. Sys_TenantGrant chứa cặp controller và action. Sys_TenantBranch và Sys_TenantUserBranch dùng FK ghép để chặn assignment sai tenant. Department hiện có nằm trong database tenant. Chưa có bảng Organization riêng.

Sys_ModuleTemplate lưu định nghĩa bất biến theo Entity, Version. App là tên nhóm. Sys_TenantModule giữ phiên bản, trạng thái và OverrideJson. Sys_TenantAudit ghi hành động. SQL từ chối DELETE tenant và UPDATE/DELETE audit cho public. Không cấp db_owner, DDL hoặc quyền trên database khác cho tài khoản ứng dụng.

DB/tenant/bind.sql gắn một dòng Slot=1 vào database nghiệp vụ. Không có cột TenantId trong MES_Customer. Database là ranh giới sở hữu. Các tham chiếu nội bộ vẫn cần FK hợp lệ, đặc biệt khi di chuyển dữ liệu có ID trùng.

## Hiệu năng

SHOWPLAN_TEXT trên fixture SQL Express cho thấy Index Seek ở (TenantId,LocalUserId), Clustered Index Seek ở MembershipRole, TenantGrant và TenantModule. Ba tập branch, role, permission dùng một QueryMultiple. Còn các lượt đọc riêng cho tenant, token và membership và một lượt ghi audit. Chưa đo p95, tải lớn, chi phí dashboard hay quota. Cần kiểm tra lại plan sau khi có dữ liệu thật.
