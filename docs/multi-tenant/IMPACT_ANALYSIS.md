# Ảnh hưởng

Bộ lọc EF không bao phủ Dapper, SQL tùy chỉnh, import hàng loạt hay file tĩnh. Đổi connection mặc định theo request sẽ gây tranh chấp vì ConnectionPool static. Không dùng CreateID làm khách hàng. Không suy diễn quan hệ từ tên cột khi DB thiếu FK.

Mỗi bản triển khai phải có tài khoản SQL giới hạn một catalog, thư mục riêng, khóa JWT riêng và cache riêng. Tách quyền vận hành khỏi quyền dữ liệu. Chặn đường chưa xác định trong chế độ tenant. Bản cũ chỉ dùng trong mạng riêng đến khi hoàn tất mapping. Tách dữ liệu làm tăng chi phí phát hành, kiểm thử và sao lưu.
