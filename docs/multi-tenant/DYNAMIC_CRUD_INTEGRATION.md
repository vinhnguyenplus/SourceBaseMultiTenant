# CRUD sinh tự động

Giữ quy trình coder.vue → Sys_TableInfoService → mã C# và Vue → build. Chạy Builder ở môi trường phát triển tin cậy, tách khỏi API tenant. TenantGate nhận diện method kế thừa ApiBaseController<T> qua ControllerActionDescriptor. Mọi bảng vật lý trên instance này thuộc TENANT. Không thêm điều kiện SQL theo chuỗi hoặc yêu cầu sửa từng controller.

Sau khi duyệt service, publish template, assign phiên bản và grant action. Thiếu một bước thì mặc định từ chối. Cho phép GetPageData, GetDetailPage, Add, Update, Del. Vẫn chạy filter VOL. Từ chối Sys_*, override controller, SQL action riêng, import, export và cờ export trong phân trang. Module bị tắt mất quyền ngay tại API. Chỉ nhận JSON có Content-Length tối đa 1 MiB.

Phạm vi hiện tại chỉ TENANT. Không publish dữ liệu cần GLOBAL hoặc BRANCH. Kiểm tra chi nhánh trên header chưa lọc bản ghi theo chi nhánh. Không có bộ phân tích SQL cho partial service. Mỗi bản phát hành cần rà soát QuerySql, connection phụ, detail, file và action gọi gián tiếp. Chưa tự tạo bảng mới hay thay đổi UI coder.vue. Kiểm thử dùng MES_Customer đã được sinh sẵn.
