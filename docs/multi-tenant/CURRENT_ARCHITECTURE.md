# Kiến trúc trước thay đổi

Kiểm kê git theo thư mục và đọc các đường thực thi chính. Bản chạy local là vol.web (Vue 3, Vite, Element Plus, Vuex, hash router) và vol.api (ASP.NET Core 8, Autofac, EF Core, Dapper). vol.api.sqlsugar là backend khác. v3版本代码 gồm .NET 6, Vue và uniapp cũ. Chưa đánh giá từng file trong các bản này.

## Builder

1. views/builder/coder.vue gọi api/builder. Sys_TableInfoService.GetTableTree, LoadTable và SyncTable đọc catalog của bảng vật lý có sẵn. Không thấy CREATE TABLE trong đường sinh CRUD này.
2. Sys_TableInfo và Sys_TableColumn giữ metadata chia sẻ. CreateEntityModel, CreateServices và CreateVuePage sinh source entity, service, controller và Vue. Thay đổi cần build và triển khai lại. DetailName sinh quan hệ danh sách. Không thấy kho JSON chung cho bản ghi CRUD.
3. ViewGrid và extension sử dụng cấu hình sinh ra. Form designer riêng ở formDraggable, FormDesignOptions và FormCollectionObject. Sys_Menu, Sys_RoleAuth, Sys_Role và Sys_User quản lý menu và quyền. UserDepartment và Department quản lý đơn vị.
4. ApiBaseController gọi ServiceBase.GetPageData, Add, Update, Del, Import, Export qua service và RepositoryBase. VOLContext lấy kết nối từ DBServerProvider. QuerySql, FromSqlRaw, Dapper và partial controller cho phép SQL và action riêng. Báo cáo tùy chỉnh cần kiểm tra từng truy vấn.
5. Startup bật JWT, ApiAuthorizeFilter và ActionExecuteFilter. JwtHelper dùng jti làm User_Id. Login lưu Token trong Sys_User. UserContext cache user và role. TenancyManager hiện lọc CreateID tùy chọn.
6. Startup phục vụ Upload tĩnh, đăng ký SignalR, Quartz, workflow MES. Có KafkaManager, cache bộ nhớ/Redis, Sys_Log, Sys_QuartzLog, Sys_WorkFlowTableAuditLog. Cần kiểm soát cả đường ngoài HTTP.
7. DB chứa script SQL nhiều hệ. VP_App dùng SQL Server 2014 Express, 57 bảng, 0 FK khai báo, 51 Sys_TableInfo, 2 user và 5 MES_Customer tại lần đọc đầu. Không thấy project test .NET hay EF migration cho bản chạy. package.json có Vitest.
