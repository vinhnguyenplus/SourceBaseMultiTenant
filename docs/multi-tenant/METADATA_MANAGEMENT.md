# Template và tùy chỉnh

POST /api/tenant/manage với operation publish tạo phiên bản PLATFORM_TEMPLATE. Ví dụ thân request

```json
{"operation":"publish","name":"Demo","entity":"MES_Customer","version":2,"json":"{\"columns\":[{\"field\":\"CustomerName\",\"label\":\"Tên\"}]}"}
```

assign chọn target, entity, version và enabled. customize lưu TENANT_CUSTOM vào OverrideJson theo tenant và phiên bản đang bật. Ví dụ giá trị JSON của override

```json
{"fields":{"CustomerName":{"label":"Khách hàng","hidden":false}}}
```

tenantMetadata.js chỉ thay nhãn hoặc ẩn cột trong grid của trang tenant. Không chạy script do người dùng cung cấp. Không coi ẩn trường là kiểm soát quyền ở server. Template có override sẽ từ chối nâng hoặc hạ phiên bản với HTTP 409. Sao lưu override và giải quyết thủ công trước khi đổi version. Chưa có lịch sử override, tự động merge, dependency graph, tùy biến form hoặc tích hợp trực tiếp ViewGrid cũ. Không lưu bí mật trong Settings hay Definition.
