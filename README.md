# Daily Fresh – Thực hành Buổi 4

**Kiều Châu Kiệt** · MSSV **2124110300** · Lớp **CCQ2411E**

Ứng dụng hỗ trợ nghiệp vụ thu ngân và quản lý kho cho tiệm bánh ngọt và nước ép Daily Fresh. WinForms gọi ASP.NET Core Web API trên .NET 8. EF Core Code-First lưu nhóm hàng và khách hàng vào SQL Server. Bảng Products có khóa ngoại tới Categories; các bảng hóa đơn và tài khoản được thêm ở Buổi 4.

## Tạo cơ sở dữ liệu trước khi chạy lần đầu

1. Mở solution trong Visual Studio. Chọn MiniSupermarket.API làm Startup Project.
2. Kiểm tra DefaultConnection trong MiniSupermarket.API/appsettings.json. Cấu hình mặc định dùng SQL Server LocalDB, instance `(localdb)\MSSQLLocalDB`, database `DailyFreshDb` và Windows Authentication.
3. Mở **Tools → NuGet Package Manager → Package Manager Console**, chọn **Default project → MiniSupermarket.API**, chạy `Update-Database`. Ba migration đã nằm trong mã nguồn. InitialCreateDatabase tạo Categories và Products cùng 5 nhóm hàng Daily Fresh; AddCustomersTable tạo Customers cùng 3 khách hàng mẫu; AddBuoi4SalesAndAccounts tạo tài khoản demo và bảng hóa đơn.
4. Mở SSMS, kết nối cùng instance và chọn DailyFreshDb. Dùng các truy vấn sau để kiểm tra dữ liệu mẫu và đối chiếu sau khi thao tác trên WinForms.

```sql
USE DailyFreshDb;
SELECT CategoryId, CategoryName, Description FROM dbo.Categories ORDER BY CategoryId;
SELECT CustomerId, CustomerName, PhoneNumber, Address, RewardPoints, MembershipRank
FROM dbo.Customers ORDER BY CustomerId;
```

Để kiểm tra tính bền vững, thêm nhóm “Bánh theo mùa” hoặc một khách hàng trên WinForms, ghi lại ID, tắt cả API và WinForms rồi mở lại. Đăng nhập lại, tìm bản ghi, sửa và kiểm tra trong SSMS trước khi xóa dữ liệu thử.

## Đăng nhập và phân quyền

- `AuthController` cấp JWT có hiệu lực 2 giờ qua `POST /api/auth/login`. API xác thực chữ ký, nơi phát hành, đối tượng nhận và thời hạn của JWT.
- `FormLogin` mở khi khởi chạy WinForms. Sau khi đăng nhập, `SessionManager` giữ token và vai trò trong bộ nhớ. `ApiClientService` gắn Bearer token vào các yêu cầu CRUD và tìm kiếm. Nút **Đăng xuất** xóa phiên và mở lại màn hình đăng nhập.
- Tài khoản kiểm thử được lưu trong SQL Server. JWT có hiệu lực 2 giờ; `JwtSettings:Secret` cần được cấu hình khi chạy Production.

`FormMainShell` nhúng form con động và lọc sidebar theo role. Admin thấy toàn bộ chức năng; Cashier chỉ POS/Khách hàng; Warehouse chỉ Danh mục/Sản phẩm. Màn hình mặc định lần lượt là Danh mục, POS và Sản phẩm. API cũng kiểm tra quyền ở từng endpoint.

15 tài khoản mẫu (mật khẩu `123456`) được tạo bởi migration Buổi 4:

| Username | Họ tên | Vai trò |
| --- | --- | --- |
| `admin01` | Nguyễn Quản Trị | Admin |
| `admin02` | Trần Giám Đốc | Admin |
| `cashier01` | Lê Thu Ngân | Cashier |
| `cashier02` | Phạm Bán Hàng | Cashier |
| `cashier03` | Hoàng Thu Ngân | Cashier |
| `cashier04` | Vũ Thị Quầy | Cashier |
| `cashier05` | Đỗ Bán Lẻ | Cashier |
| `ware01` | Ngô Quản Kho | Warehouse |
| `ware02` | Bùi Kiểm Kê | Warehouse |
| `ware03` | Dương Thủ Kho | Warehouse |
| `ware04` | Lý Nhập Hàng | Warehouse |
| `admin_backup` | Đặng Hỗ Trợ | Admin |
| `cashier06` | Hồ Ca Chiều | Cashier |
| `ware05` | Trương Vận Chuyển | Warehouse |
| `supervisor` | Mai Giám Sát | Admin |

Tài khoản mới lưu mật khẩu dưới dạng PBKDF2 hash. Chạy migration `AddBuoi4SalesAndAccounts` bằng `Update-Database` với Default project `MiniSupermarket.API` trước khi đăng nhập.

| Chức năng | Admin | Cashier | Warehouse |
| --- | --- | --- | --- |
| CRUD danh mục | Có | 403 | Có |
| CRUD sản phẩm/kho | Có | 403 | Có |
| POS và checkout | Có | Có | 403 |
| Quản lý khách hàng | Có | Có | 403 |
| Báo cáo và tài khoản | Có | 403 | 403 |

`FormPOS` gọi `POST /api/orders/checkout`, trừ tồn kho và ghi hóa đơn trong cùng SQL transaction; thành viên nhận điểm. `FormQuickReport` gọi `GET /api/reports/daily?date=yyyy-MM-dd`; `FormUserManagement` gọi các endpoint `/api/users` để tạo tài khoản, reset mật khẩu và khóa/mở khóa.

## Chạy trong Visual Studio

1. Mở `MiniSupermarket.sln` với Visual Studio hỗ trợ .NET 8 và hai workload **ASP.NET and web development** và **.NET desktop development**. Để Visual Studio khôi phục các gói NuGet.
2. Chọn cấu hình khởi chạy cả API và WinForms. Nếu cấu hình chưa có, mở **Configure Startup Projects**, chọn **Multiple startup projects** rồi đặt **Start** cho cả hai, để API phía trên WinForms.
3. Nhấn **F5** và chờ [Swagger](https://localhost:7123/swagger) mở. Nếu máy chưa tin cậy chứng chỉ HTTPS phát triển, chạy `dotnet dev-certs https --trust` rồi mở lại solution.
4. Trong Package Manager Console chọn Default project `MiniSupermarket.API`, chạy `Update-Database`. Sau đó thử `admin01`, `cashier01`, `ware01` (mật khẩu `123456`) để kiểm tra sidebar và màn hình mặc định. Nếu đổi cổng API trong `launchSettings.json`, cập nhật `BaseAddress` trong `ApiClientService.cs`.

## Kiểm thử trên Swagger

Gọi `POST /api/auth/login` với JSON sau. Sao chép giá trị trường `token`, bấm **Authorize** và dán token. Swagger tự thêm tiền tố `Bearer`. Khi đổi tài khoản, dùng **Logout** trong hộp thoại Authorize rồi nhập token mới.

```json
{ "username": "cashier01", "password": "123456" }
```

| Kịch bản | Thao tác | HTTP mong đợi |
| --- | --- | --- |
| Chưa đăng nhập | `GET /api/categories` hoặc `GET /api/customers` | 401 |
| Sai mật khẩu | `POST /api/auth/login` | 401 |
| Cashier vào POS | `GET /api/categories/staff-pos` | 200 |
| Cashier vào trang Admin | `GET /api/categories/admin-dashboard` | 403 |
| Admin vào trang Admin | `GET /api/categories/admin-dashboard` | 200 |
| Cashier thêm khách sai dữ liệu | `POST /api/customers` với `phoneNumber: "12345"` hoặc `rewardPoints: -10` | 400 |
| Cashier thêm khách hợp lệ | `POST /api/customers` với dữ liệu mẫu bên dưới | 201 |
| Cashier tìm khách | `GET /api/customers/search?keyword=0900000003` | 200 |
| Cashier sửa khách | `PUT /api/customers/{id}` với dữ liệu hợp lệ | 204 |
| Cashier xóa khách | `DELETE /api/customers/{id}` | 403 |
| Admin xóa khách | `DELETE /api/customers/{id}` | 204 |

Thay `{id}` bằng `customerId` của khách vừa thêm. Để chạy lại ca thêm khách, dùng số điện thoại chưa có hoặc xóa khách thử bằng tài khoản Admin.

```json
{
  "fullName": "Lê Minh",
  "phoneNumber": "0900000003",
  "address": "Phan Rang",
  "rewardPoints": 0,
  "membershipRank": "Chuẩn"
}
```

`fullName` trong JSON ánh xạ đến cột SQL `CustomerName`. Họ tên dài 2–100 ký tự, địa chỉ tối đa 200 ký tự và điểm tích lũy từ 0 đến 1.000.000. Số điện thoại được chuẩn hóa về 10 chữ số bắt đầu bằng `0`. API trả `409` nếu số đã thuộc khách hàng khác.
