# Migration SQL Server 2014

## Kiểm kê chỉ đọc

Từ root trong PowerShell

```powershell
./DB/tenant/Inventory.ps1 -Server '.\SQLEXPRESS' -Database VP_App -Output inventory-review.csv
sqlcmd -S '.\SQLEXPRESS' -E -C -b -d VP_App -i DB/tenant/preflight.sql
```

inventory.csv chứa số dòng xấp xỉ từ partition. preflight.sql đếm từng bảng, cần chạy trên snapshot nhất quán để ký duyệt. Hiện 57 bảng UNMAPPED. Điền DB/tenant/mapping.example.csv tại nơi riêng tư. Không commit thông tin thật. Cần từng khóa, tenant, file, user, role, workflow và quan hệ master/detail. Không dùng CreateID để đoán khách hàng. Bất kỳ dòng thiếu hoặc mâu thuẫn nào cũng chặn cutover.

## Sandbox

Chạy dotnet build vol.api/VOL.WebApi -c Release, sau đó node tests/tenant/integration.mjs. Cần Node 24, SQLCMD và quyền tạo database trên SQL Express cục bộ. Harness tạo ba database VOL_MTTest_ có hậu tố ngẫu nhiên, dựng 57 bảng từ các batch CREATE TABLE, không nạp user thật. Cổng 18291 và 18292 phải trống. API thử tự dừng. Database giữ lại để đối chiếu. Seed chỉ chạy một lần trong catalog test trống.

## Tách dữ liệu

1. Backup FULL có checksum, thử restore trên máy cách ly và đối chiếu file trước khi ghi. Chọn thời điểm dừng ghi. Không chạy script SQL mẫu của framework trực tiếp trên DB đang hoạt động.
2. Tạo catalog quản trị trống và mỗi DB nghiệp vụ trống với schema đã duyệt. Dùng các lệnh dưới với tên sandbox thực tế. Không chạy bind trên nguồn.

```powershell
sqlcmd -S '.\SQLEXPRESS' -E -C -b -d CatalogSandbox -i DB/tenant/catalog.sql
sqlcmd -S '.\SQLEXPRESS' -E -C -b -d TenantSandboxA -v TenantId=1 -i DB/tenant/bind.sql
```

3. Thử trên bản restore VOL_MTStage_ riêng. customer-copy.sql chỉ dành cho MES_Customer có cùng schema. Tạo #CustomerMap và #Targets trong cùng session theo khai báo đầu file. Xem integration.mjs. Script kiểm tra binding, mapping hai chiều, so sánh EXCEPT và số dòng trong transaction, không xóa nguồn. Chưa remap CreateID/ModifyID. Chưa có copy tổng quát cho bảng khác.
4. Xác minh quyền, file, workflow, orphan, tổng dòng, các trường nghiệp vụ và regression. Chỉ chuyển traffic sau phê duyệt. Nếu thất bại trước cutover, giữ nguyên nguồn, cách ly bản đích. Sau cutover phải dừng ghi và đối soát phần phát sinh trước khi đổi về bản phục hồi. Chưa diễn tập khôi phục thật.
