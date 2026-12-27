# Ma trận 35 ca

Các kết quả dưới đây giới hạn ở fixture. Đạt yêu cầu có assertion chạy thành công. Một phần và chưa chạy đều chưa đủ để nghiệm thu.

| TC | Kiểm tra | Kết quả |
|---|---|---|
|01|A thêm MES_Customer, kiểm tra SQL|Đạt|
|02|B không đọc được OnlyA|Đạt|
|03|B lọc theo GUID A, rows rỗng, total=0|Đạt|
|04|Admin B gửi Update bằng ID A, đối chiếu hai DB|Đạt|
|05|Admin B gửi Del bằng ID A, A còn nguyên|Đạt|
|06|Export trực tiếp bị chặn và export=true bị chặn|Một phần, chưa có export hợp lệ|
|07|Search và total trả rỗng ở B|Một phần, chưa chạy aggregation|
|08|Bulk action nhiều ID|Chưa chạy|
|09|Từ chối X-Tenant-Id và tenant_id trong mainData|Đạt|
|10|Từ chối X-Branch-Id của B trong A|Đạt|
|11|User 6 chọn mặc định và chuyển từ A sang login B trên Edge, dùng phiên thử của B|Đạt|
|12|ADMIN ở A và VIEWER ở B, B không Add được|Đạt|
|13|REMOVED khi token vẫn hợp lệ bị chặn|Đạt|
|14|SUSPENDED làm context bị từ chối|Một phần, chưa chạy job hoặc session dài|
|15|Sinh lại CRUD mới qua UI Builder|Chưa chạy|
|16|Đọc MES_Customer qua API A và B sau khi copy dữ liệu tổng hợp|Đạt|
|17|Override A không xuất hiện trong context B|Đạt|
|18|Master data GLOBAL|Chưa chạy|
|19|FK nghiệp vụ chéo tenant|Chưa chạy|
|20|Cache quyền và metadata|Một phần, hai tiến trình đọc đồng thời|
|21|File cá nhân cùng ID ở B và user khác trả 404, chủ file đọc/xóa được|Đạt|
|22|Quartz run và start trả 403|Một phần, chưa chạy job có context và retry|
|23|SignalR negotiate trả 403|Một phần, chưa chạy gửi nhận giữa các nhóm|
|24|Import bị từ chối|Một phần, chưa có import hợp lệ|
|25|Builder action bị chặn|Một phần, chưa rà hết partial SQL|
|26|Tắt module, GetPageData trả 403|Đạt|
|27|Audit Add có UserId=6, TenantId=1, Result=200|Đạt|
|28|Edge chuyển origin, B chưa có user trước khi nạp phiên thử, kiểm tra OnlyA và A custom trên grid B|Đạt|
|29|Build và captcha legacy HTTP 200|Một phần, chưa regression toàn hệ thống|
|30|Pilot 2 bản ghi, từ chối thiếu mapping, chạy lại không nhân đôi|Một phần, chưa migrate đủ 57 bảng|
|31|16 lần đọc đan xen không lẫn OnlyA|Đạt|
|32|Không JWT trả 401 và JWT A bị B từ chối|Đạt|
|33|Tenant admin không tạo được tenant, không có action cấp IsAdmin|Một phần, chưa thử mọi đường nâng quyền|
|34|Đổi version khi đã có override bị 409|Đạt|
|35|A2 trả 403, sau khi cấp quyền trả 200, thu hồi trả 403|Một phần, chưa kiểm tra dòng BRANCH|
