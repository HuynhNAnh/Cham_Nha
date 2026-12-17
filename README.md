# Chạm Nhà (`Cham_Nha`) — Hệ thống Bán hàng & Quản trị Nội thất ứng dụng Công nghệ XML

> **Bài tập lớn môn Công nghệ XML** — Ứng dụng Web thương mại điện tử và quản trị cửa hàng nội thất **Chạm Nhà** xây dựng bằng **ASP.NET MVC 5 (.NET Framework 4.7.2)**, kết hợp toàn diện **LINQ to XML**, **XML DOM (`XmlDocument` / XPath)**, **XSLT (`XslCompiledTransform`)**, **SpreadsheetML (xuất Excel)** và **đồng bộ hai chiều SQL Server ↔ XML**.

---

## 1. Thành viên nhóm & Phân công công việc

Dự án được phát triển theo quy trình **3 nhánh tính năng độc lập → gộp về `main`** (18 commit chia đều 6 commit/thành viên):

| STT | Thành viên | Nhánh phát triển | Mảng phụ trách chính |
| :---: | :--- | :--- | :--- |
| 1 | **Huỳnh Ngọc Anh** | `feature/huynhngocanh-storefront` | Giao diện cửa hàng (`_Layout`, `Site.css`), Trang chủ, bộ lọc & tìm kiếm trực tiếp (`LiveSearch`), Chi tiết sản phẩm & Đánh giá, Wishlist, Giới thiệu & Đặt lịch tư vấn, Hồ sơ & Lịch sử đơn hàng khách hàng. |
| 2 | **Thanh Vinh** | `feature/thanhvinh-core-sales` | Khởi tạo giải pháp ASP.NET MVC, thiết kế `Models/Entities.cs` & kho dữ liệu XML cốt lõi, dịch vụ lõi `XmlCoreService`, Xác thực & Phân quyền tài khoản, Giỏ hàng / Voucher / Thanh toán, Giao diện Admin Dashboard, Đơn hàng, Hóa đơn, CRM, Voucher & Tư vấn. |
| 3 | **An Khang** | `feature/ankhang-admin-sql-export` | Khung quản trị (`_AdminLayout`, `Admin.css`), `AdminController` với phân quyền RBAC 4 vai trò, Quản lý Kho / Danh mục & thao tác `XmlDocument` DOM, Kịch bản CSDL `QuanLyNoiThat.sql` & Đồng bộ SQL Server ↔ XML, 5 mẫu chuyển đổi XSLT, `ExportService` xuất Excel/XML/XSLT. |

---

## 2. Công nghệ sử dụng

- **Backend:** C#, ASP.NET MVC 5 (`5.2.9`), .NET Framework `4.7.2`, Session-based Authentication & RBAC.
- **Công nghệ XML cốt lõi:**
  - **LINQ to XML (`System.Xml.Linq` / `XDocument`)**: Đọc, lọc, thống kê và cập nhật 9 tệp dữ liệu XML.
  - **XML DOM (`System.Xml` / `XmlDocument` + XPath)**: Thêm, sửa, xóa và tra cứu sản phẩm trực tiếp trên cây DOM kèm nhật ký thực thi.
  - **XSLT (`System.Xml.Xsl.XslCompiledTransform`)**: Chuyển đổi dữ liệu XML sang báo cáo HTML / hóa đơn in ấn qua 5 tệp `.xslt`.
  - **SpreadsheetML (XML Excel)**: Sinh tệp `.xls` có định dạng bảng, tiêu đề, công thức tổng hợp mà không cần thư viện ngoài.
- **Cơ sở dữ liệu (tùy chọn đồng bộ):** Microsoft SQL Server (`QuanLyNoiThat.sql` với 9 bảng, 6 Functions, 5 Triggers, 4 Views, 2 Stored Procedures).
- **Frontend:** Razor View Engine, HTML5, CSS3 tùy biến (`Site.css`, `Admin.css`), Bootstrap, JavaScript / jQuery (Live Search AJAX).

---

## 3. Tính năng chính

### A. Cửa hàng dành cho Khách hàng (Storefront)
- **Khám phá & tìm kiếm sản phẩm:** Hiển thị theo 5 danh mục (*Phòng Khách, Phòng Ăn, Phòng Ngủ, Văn Phòng, Decor*), lọc theo từ khóa không dấu, khoảng giá, trạng thái còn hàng, sắp xếp, phân trang và gợi ý tìm kiếm trực tiếp (`store-live-search.js`).
- **Chi tiết sản phẩm & Đánh giá:** Xem thông số (chất liệu, kích thước, màu sắc, bảo hành, xuất xứ, tồn kho), sản phẩm liên quan và gửi đánh giá sao (`danhgia.xml`).
- **Danh sách yêu thích (Wishlist):** Lưu và quản lý nhanh các sản phẩm quan tâm.
- **Giỏ hàng, Voucher & Thanh toán:** Thêm/cập nhật/xóa sản phẩm, áp mã giảm giá (`PhanTram` / `TienMat`), tự động miễn phí vận chuyển cho đơn từ **10.000.000 ₫** (phí chuẩn 250.000 ₫), tự động trừ tồn kho và lượt voucher khi đặt hàng thành công.
- **Tài khoản & Tư vấn:** Đăng ký/đăng nhập, cập nhật thông tin cá nhân, theo dõi & hủy đơn hàng, gửi yêu cầu đặt lịch tư vấn không gian (`lienhe.xml`).

### B. Hệ thống Quản trị (Admin Portal & RBAC)
- **Phân quyền 4 vai trò nội bộ:** `Admin` (toàn quyền), `Sales` (bán hàng, đơn hàng, khách hàng, voucher, tư vấn), `Warehouse` (sản phẩm, danh mục, kho DOM, báo cáo tồn kho), `Accountant` (báo cáo, hóa đơn, xuất dữ liệu).
- **Dashboard tổng quan:** Thống kê doanh thu, đơn hàng chờ xử lý, khách hàng, tổng tồn kho, cảnh báo sản phẩm sắp hết hàng, thống kê theo danh mục và đếm node XML DOM.
- **Quản lý vận hành:** Sản phẩm (kèm upload ảnh), Danh mục, Đơn hàng & In hóa đơn, Khách hàng (CRM & tổng chi tiêu), Voucher, Yêu cầu tư vấn & Đánh giá, Tài khoản nội bộ.

### C. Phân hệ Chuyên sâu Công nghệ XML
- **Thao tác XML DOM (`Admin/TraCuuKho` & `Admin/Bai1`):** CRUD trực tiếp lên `sanpham.xml` bằng `XmlDocument` và truy vấn XPath, hiển thị đoạn mã C# và log thực thi.
- **Báo cáo Tồn kho XSLT (`Admin/BaoCao`):** Chuyển đổi `sanpham.xml` qua `BaoCaoTonKho.xslt` thành báo cáo HTML trực quan.
- **Trung tâm Xuất dữ liệu (`Admin/XuatDuLieu`):** Hỗ trợ xuất **Excel (SpreadsheetML)**, **XML chuẩn hóa**, xem trước & tải mẫu **XSLT** cho sản phẩm, tồn kho, danh mục, đơn hàng, hóa đơn, khách hàng, voucher, tư vấn và đánh giá.
- **Đồng bộ SQL Server ↔ XML (`Admin/SqlXml`):** Đồng bộ toàn bộ dữ liệu XML vào SQL Server, xem dữ liệu các bảng/Views SQL trực tiếp trên web và xuất ngược dữ liệu từ SQL Server ra XML.

---

## 4. Cấu trúc thư mục

```text
Cham_Nha/
├── ChamNha.slnx                      # Solution Visual Studio
├── README.md                         # Tài liệu dự án
└── ChamNha/
    ├── App_Data/
    │   ├── *.xml                     # 9 tệp dữ liệu XML (sanpham, danhmuc, khachhang, donhang,
    │   │                             #   chitietdonhang, voucher, danhgia, lienhe, taikhoan)
    │   ├── *.xslt                    # 5 mẫu XSLT (BaoCaoTonKho, DanhSachSanPham,
    │   │                             #   DanhSachDonHang, DanhSachKhachHang, HoaDonBanHang)
    │   ├── QuanLyNoiThat.sql         # Kịch bản khởi tạo CSDL SQL Server (Tables, Functions, Triggers, Views, SP)
    │   └── images/                   # Hình ảnh sản phẩm nội thất
    ├── App_Start/                    # BundleConfig, FilterConfig, RouteConfig
    ├── Content/                      # Site.css (Storefront), Admin.css (Admin), Bootstrap
    ├── Controllers/                  # HomeController, AccountController, CartController,
    │                                 #   WishlistController, AdminController
    ├── Models/
    │   └── Entities.cs               # Entities & ViewModels toàn hệ thống
    ├── Scripts/                      # store-live-search.js, xml-live-search.js, jQuery, Bootstrap
    ├── Services/
    │   ├── XmlCoreService.cs         # Xử lý LINQ to XML, XmlDocument DOM, SQL↔XML Sync & XSLT
    │   └── ExportService.cs          # Xuất XML, chuyển đổi XSLT và tạo Excel SpreadsheetML
    ├── Views/
    │   ├── Account/                  # Login, Register
    │   ├── Admin/                    # Dashboard, SanPham, SuaSanPham, DanhMuc, DonHang, InHoaDon,
    │   │                             #   KhachHang, Voucher, TuVan, TaiKhoan, ThaoTacXml, BaoCao,
    │   │                             #   XuatDuLieu, SqlXml
    │   ├── Cart/                     # Index, Checkout, OrderSuccess
    │   ├── Home/                     # Index, ChiTiet, About, Contact, TaiKhoan, LichSuDonHang
    │   ├── Wishlist/                 # Index
    │   └── Shared/                   # _Layout, _AdminLayout, Error
    └── Web.config                    # Cấu hình ASP.NET MVC & chuỗi kết nối SQL Server
```

---

## 5. Hướng dẫn cài đặt & chạy dự án

### Yêu cầu môi trường
- **Hệ điều hành:** Windows 10/11
- **IDE:** Visual Studio 2022 hoặc 2019 (đã cài Workload *ASP.NET and web development*)
- **Runtime:** .NET Framework `4.7.2`
- **CSDL (nếu dùng chức năng Đồng bộ SQL ↔ XML):** Microsoft SQL Server (Express / Developer) + SSMS

### Các bước chạy
1. **Clone repository:**
   ```bash
   git clone https://github.com/HuynhNAnh/Cham_Nha.git
   cd Cham_Nha
   ```
2. **Mở dự án:** Mở tệp `ChamNha.slnx` (hoặc `ChamNha/ChamNha.csproj`) bằng Visual Studio.
3. **Khôi phục NuGet Packages:** Nhấp chuột phải vào Solution → chọn **Restore NuGet Packages**, sau đó Build (`Ctrl + Shift + B`).
4. **Cấu hình SQL Server *(tùy chọn — chỉ cần cho trang `Admin/SqlXml`)*:**
   - Mở `ChamNha/App_Data/QuanLyNoiThat.sql` trong SSMS và thực thi để tạo CSDL `QuanLyNoiThat`.
   - Kiểm tra chuỗi kết nối `QuanLyNoiThat` trong `ChamNha/Web.config`:
     ```xml
     <add name="QuanLyNoiThat"
          connectionString="Server=.;Database=QuanLyNoiThat;Integrated Security=True;"
          providerName="System.Data.SqlClient" />
     ```
     *(Đổi `Server=.` thành tên instance SQL Server trên máy bạn nếu cần, ví dụ `.\SQLEXPRESS`.)*
5. **Chạy ứng dụng:** Nhấn `F5` (IIS Express), ứng dụng mặc định chạy tại `https://localhost:44351/`.

---

## 6. Tài khoản dùng thử & Mã Voucher mẫu

### Tài khoản nội bộ (Quản trị — `ChamNha/App_Data/taikhoan.xml`)

| Vai trò | Tên đăng nhập | Email | Mật khẩu | Phạm vi quyền |
| :--- | :--- | :--- | :--- | :--- |
| **Admin** | `admin01` | `admin@chamnha.vn` | `admin@123` | Toàn quyền hệ thống, quản lý tài khoản & đồng bộ SQL–XML |
| **Sales** | `sales01` | `sales01@chamnha.vn` | `sales@123` | Đơn hàng, hóa đơn, khách hàng, voucher, tư vấn & đánh giá |
| **Warehouse** | `kho01` | `kho01@chamnha.vn` | `kho@123` | Sản phẩm, danh mục, thao tác XML DOM & báo cáo tồn kho |
| **Accountant** | `ketoan01` | `ketoan01@chamnha.vn` | `ketoan@123` | Xem báo cáo, hóa đơn & xuất dữ liệu thống kê |

### Tài khoản khách hàng mẫu (`ChamNha/App_Data/khachhang.xml`)
- **Email:** `khang@gmail.com` | **Mật khẩu:** `123456` *(hoặc đăng ký tài khoản mới trực tiếp trên website)*

### Mã Voucher mẫu (`ChamNha/App_Data/voucher.xml`)
- `CHAMNHA10`: Giảm 10% (tối đa 2.000.000 ₫) cho đơn từ 5.000.000 ₫.
- `WELCOME500`: Giảm trực tiếp 500.000 ₫ cho đơn từ 3.000.000 ₫.
- `TANGGIA1TR`: Giảm trực tiếp 1.000.000 ₫ cho đơn từ 15.000.000 ₫.
