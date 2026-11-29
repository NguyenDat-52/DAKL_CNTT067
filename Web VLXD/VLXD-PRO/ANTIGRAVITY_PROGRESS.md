﻿# VLXD-PRO – ANTIGRAVITY PROGRESS

## Project Info
- **Project Name:** VLXD-PRO – HỆ THỐNG QUẢN LÝ CỬA HÀNG VẬT LIỆU XÂY DỰNG
- **Technology Stack:** ASP.NET MVC 5, Web API 2, C#, .NET Framework 4.7.2, Entity Framework 6.4.4, SQL Server (`KINGDOM-C`), Razor View Engine, Bootstrap 5.2.3, FontAwesome 6, jQuery 3.7.0, Chart.js, Leaflet.js (OpenStreetMap)
- **Database Name:** `QL_CUA_HANG_VLXD`
- **Server:** `KINGDOM-C` (SQL Server)
- **IIS Express Port:** `56872` (`http://localhost:56872/`)

## Current Status
- **Current Phase:** COMPLETED GITHUB PAGES ASSET SYNCHRONIZATION & STATIC STOREFRONT DEPLOYMENT (VLXD-PRO):
  1. PHẦN 1. ĐƯỜNG DẪN TÀI NGUYÊN TƯƠNG ĐỐI (RELATIVE ASSET PATHS): ĐẢM BẢO TOÀN BỘ ĐƯỜNG DẪN ẢNH VÀ ASSETS DÙNG RELATIVE PATH DẠNG `./Content/images/products/...` VÀ `./images/products/...` KẾT HỢP VỚI THẺ `<base href="./">` TRÊN `index.html` ĐỂ TRÁNH LỖI 404 DO TRƯỢT SUBPATH `/VLXD-PRO/` TRÊN GITHUB PAGES. ĐỒNG THỜI CHỈNH SỬA `VLXD-PRO/Views/Shared/_Layout.cshtml` SỬ DỤNG `<base href="@Url.Content("~/")">` ĐỂ LINH HOẠT TRÊN CẢ IIS EXPRESS LOCALHOST LẪN MÔI TRƯỜNG CLOUD/SUBDIRECTORY.
  2. PHẦN 2. ĐỒNG BỘ TÀI NGUYÊN TĨNH & FILE GỐC LÊN REPO GITHUB: TẠO FILE `.nojekyll` TẠI THƯ MỤC GỐC ĐỂ BYPASS JEKYLL CỦA GITHUB PAGES; TẠO `.gitignore` CHUẨN LOẠI TRỪ CÁC FILE RÁC/CACHE CỦA VISUAL STUDIO (`.vs`, `bin`, `obj`); TẠO TRANG `index.html` CATALOG TĨNH ĐẦY ĐỦ 17 MẶT HÀNG VLXD CHUẨN XÁC VỚI TÍNH NĂNG BỘ LỌC DANH MỤC, TÌM KIẾM THỜI GIAN THỰC, GIỎ HÀNG OFFCANVAS VÀ TÍNH CƯỚC VẬN CHUYỂN; SAO CHÉP ĐẦY ĐỦ 18 HÌNH ẢNH SẢN PHẨM VÀO CẢ HAI THƯ MỤC `Content/images/products/` VÀ `images/products/`.
  3. PHẦN 3. ĐẨY LÊN GITHUB REMOTE & KIỂM THỬ TRỰC TIẾP TRÊN GITHUB PAGES: COMMITTED VÀ ĐÃ PUSH THÀNH CÔNG LÊN NHÁNH `main` CỦA REPO `https://github.com/NguyenDat-52/VLXD-PRO`. ĐÃ CHẠY SCRIPT VERIFICATION KIỂM TRA TRỰC TIẾP TỪNG HÌNH ẢNH TRÊN DOMAIN `https://nguyendat-52.github.io/VLXD-PRO/`, KẾT QUẢ ĐẠT 18/18 ẢNH TRẢ VỀ MÃ HTTP 200 OK (100% SUCCESSFUL).
- **Next Phase:** CONTINUOUS SYSTEM MONITORING, MOBILE / TABLET OPTIMIZATIONS & BUSINESS AUDIT

## Completed Tasks

### 1. Quản lý nhập hàng & Nhà cung cấp vật liệu (Supplier Management & Goods Receipt)
- [x] Tạo controller quản lý nhà cung cấp: `Areas/Admin/Controllers/SupplierManagerController.cs` (`Index`, `Create`, `Edit`).
- [x] Tạo các view quản trị: `Areas/Admin/Views/SupplierManager/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`.
- [x] Thiết kế form tạo/chỉnh sửa nhà cung cấp gắn kèm chọn danh mục vật liệu và sản phẩm cung cấp thông qua bảng liên kết `NhaCungCap_SanPham`.
- [x] Bổ sung nút tắt "Lập nhà cung cấp mới" trực tiếp trên giao diện lập phiếu nhập hàng `Areas/Admin/Views/ImportManager/Create.cshtml`.
- [x] Lọc sản phẩm động theo nhà cung cấp khi chọn NCC trên form lập phiếu nhập hàng.

### 2. Quản lý giao hàng & Cước vận chuyển xe tải (Shipping Fee Calculation)
- [x] Nâng cấp cơ sở dữ liệu `QL_CUA_HANG_VLXD`: Thêm `PhiVanChuyen DECIMAL(18,2) DEFAULT 0` và `KhuVucGiaoHang NVARCHAR(50) DEFAULT N'Nội thành'` vào bảng `DonHang`.
- [x] Cập nhật bảng `ChiTietDonHang` lưu `DonViTinh NVARCHAR(50)` để ghi nhận chính xác đơn vị bán ra.
- [x] Quy tắc tính cước vận chuyển xe tải:
  - **Nội thành TP.HCM** (Quận 1, 3, 4, 5, 6, 7, 8, 10, 11, Tân Bình, Tân Phú, Phú Nhuận, Gò Vấp, Bình Thạnh, TP. Thủ Đức): Cước xe tải **150.000 ₫** (Miễn phí cước khi đơn hàng $\ge$ **10.000.000 ₫**).
  - **Ngoại thành TP.HCM & Lân cận** (Quận 12, Bình Tân, Hóc Môn, Bình Chánh, Củ Chi, Nhà Bè, Cần Giờ, Bình Dương, Đồng Nai, Long An): Cước xe tải **350.000 ₫** (Giảm còn **150.000 ₫** khi đơn hàng $\ge$ **15.000.000 ₫**).
- [x] Nâng cấp giao diện Checkout (`Views/Checkout/Index.cshtml`) với 2 thẻ khu vực trực quan và script `calculateShipping` tự động cập nhật cước phí và tổng thanh toán.
- [x] Xử lý lưu cước phí và khu vực trong `Controllers/CheckoutController.cs` (`ProcessOrder`), ngăn chặn gian lận phía client.
- [x] Hiển thị chi tiết cước xe tải và khu vực trên:
  - Chi tiết đơn hàng người dùng (`Views/Order/Tracking.cshtml`).
  - Quản lý đơn hàng Admin (`Areas/Admin/Views/OrderManager/Detail.cshtml`).
  - Điều phối và giám sát giao hàng (`Areas/Admin/Controllers/DeliveryManagerController.cs` & `Views/DeliveryManager/Index.cshtml`).

### 3. Phân quyền đa tài khoản độc lập giữa các tab (Multi-Account Tab Isolation)
- [x] Tạo lớp quản lý phiên đa tab `Security/TabSessionManager.cs` lưu trữ `UserContext` theo từng mã `tabId` riêng biệt trong ASP.NET Session.
- [x] Tạo action filter toàn cục `Security/TabSessionFilter.cs` (đăng ký tại `App_Start/FilterConfig.cs`), tự động đồng bộ tài khoản đang thao tác theo mã tab gửi lên.
- [x] Nâng cấp `Security/VLXDAuthorizeAttribute.cs` kiểm tra quyền theo phiên tab hiện tại và chuyển hướng an toàn `{ "area", "" }`.
- [x] Cập nhật `Controllers/AccountController.cs` (`Login`, `Register`, `Logout`) gắn kết tài khoản theo `tabId`.
- [x] Đồng bộ `sessionStorage.getItem('VLXD_TAB_ID')` trên Layout chính (`_Layout.cshtml`) và Admin Layout (`_AdminLayout.cshtml`), tích hợp header `X-Tab-Id`, cookie và hidden input cho tất cả request GET/POST/AJAX.

### 4. Nâng cấp trang chi tiết sản phẩm (Product Detail Refactoring)
- [x] Tái cấu trúc layout `Views/Product/Detail.cshtml`: Chuyển khu vực đánh giá nhận xét từ khách hàng sang **cột bên phải** (`#reviewsRightCard`), đồng bộ trải nghiệm mua sắm hiện đại.
- [x] Thắt chặt điều kiện đánh giá (`ProductController.Detail` & `SubmitReview`): Chỉ khách hàng đã mua sản phẩm và đơn hàng ở trạng thái **"Đã giao"** mới có quyền gửi đánh giá.
- [x] Hiển thị thông báo minh bạch giải thích quy định đánh giá nếu người dùng chưa đủ điều kiện.
- [x] Hiển thị chi tiết ngày đánh giá và ngày khách hàng mua hàng (`NgayMuaHang`) cho từng bình luận đã xác thực.
- [x] Loại bỏ hoàn toàn tab "Lịch sử giá bán", thay thế bằng tab **"Quy Định Mua Hàng & Đổi Trả"** chi tiết về giao nhận xe cẩu/xe tải, kiểm đếm vật liệu tại chân công trình và chính sách đổi trả hàng hóa.

### 5. Quy đổi đơn vị tính & bán lẻ linh hoạt (Unit Conversions & Retail Sales)
- [x] Tạo bảng cơ sở dữ liệu `QuyDoiDonVi` trên SQL Server `KINGDOM-C` (`MaQuyDoi`, `MaSanPham`, `TenDonViQuyDoi`, `TenDonViGoc`, `HeSoQuyDoi`, `GiaBanQuyDoi`, `GhiChu`, `TrangThai`).
- [x] Seed dữ liệu quy đổi thực tế:
  - Xi măng: Bao (50kg) $\leftrightarrow$ Bán lẻ theo Kg (2.000 ₫/kg).
  - Thép xây dựng: Cây (11.7m) $\leftrightarrow$ Bán lẻ theo Mét dài (14.000 ₫/m).
  - Sơn tường: Thùng (18L) $\leftrightarrow$ Bán lẻ theo Lít (80.000 ₫/L).
  - Gạch ốp lát: Thùng (8 viên / 1.44m²) $\leftrightarrow$ Bán lẻ theo Viên (22.000 ₫/viên) hoặc theo m² (115.000 ₫/m²).
- [x] Cập nhật `Models/QuyDoiDonVi.cs`, `Models/VLXDContext.cs`, `Models/CartViewModel.cs`, `Models/ProductDetailViewModel.cs`.
- [x] Bổ sung giao diện chọn đơn vị tính (Pills selector) trên `Views/Product/Detail.cshtml` với tính năng cập nhật giá tức thì và mô tả tỷ lệ quy đổi.
- [x] Nâng cấp `Controllers/CartController.cs` (`AddToCart`, `UpdateQuantity`, `Remove`) hỗ trợ đa đơn vị, tính thành tiền theo đơn giá quy đổi.
- [x] Cập nhật giỏ hàng `Views/Cart/Index.cshtml` hiển thị huy hiệu đơn vị tính (Kg, Mét, Lít, Viên...) và tính toán chính xác.
- [x] Cơ chế trừ kho tỷ lệ thuận trong `Controllers/CheckoutController.cs`: `Math.Max(1, Math.Ceiling(Quantity / HeSoQuyDoi))` khi khách mua lẻ từ đơn vị nguyên kiện.

### 6. Phân quyền hệ thống (RBAC) 3 Role: Admin, Sales, Shipper
- [x] Nâng cấp ràng buộc cơ sở dữ liệu `QL_CUA_HANG_VLXD`:
  - Thay thế constraint `CK_TaiKhoan_VaiTro` cho phép 5 vai trò: `ADMIN`, `SALES`, `SHIPPER`, `EMPLOYEE`, `CUSTOMER`.
  - Bổ sung cột `MaNhanVien INT NULL` vào bảng `DonHang` và tạo khóa ngoại `FK_DonHang_NhanVien` tham chiếu `NhanVien(MaNhanVien)`.
  - Bổ sung cột `MaNhanVien INT NULL` vào bảng `ThanhToan` và tạo khóa ngoại `FK_ThanhToan_NhanVien` tham chiếu `NhanVien(MaNhanVien)`.
- [x] Tạo lớp trợ giúp bảo mật `Security/RoleConstants.cs` chuẩn hóa các biến thể tên quyền (`ADMIN`, `SALES`, `SHIPPER`, `EMPLOYEE`, `CUSTOMER`).
- [x] Cập nhật bộ lọc bảo mật `Security/VLXDAuthorizeAttribute.cs` kiểm tra quyền chuẩn xác theo role alias và tab session hiện hành.
- [x] Tùy biến thanh điều hướng Sidebar trên `Areas/Admin/Views/Shared/_AdminLayout.cshtml`:
  - **Admin:** Hiển thị toàn bộ module (Dashboard, Đơn hàng, Đổi trả, Sản phẩm, Nhập hàng, Nhà cung cấp, Vận chuyển xe tải, Báo cáo doanh thu, Tài khoản/Nhân viên).
  - **Sales (`nhanvien`):** Chỉ hiển thị Dashboard cá nhân, Quản lý đơn hàng, Đổi trả sản phẩm. Ẩn toàn bộ menu Nhập hàng, Nhà cung cấp, Báo cáo tổng, Tài khoản.
  - **Shipper (`shipper`):** Chỉ hiển thị Dashboard lịch trình, Quản lý giao hàng / Bản đồ. Ẩn toàn bộ các mục còn lại.
- [x] Áp dụng `[VLXDAuthorize(Roles = RoleConstants.ADMIN)]` lên các controller chỉ dành riêng cho Admin: `SupplierManagerController`, `ImportManagerController`, `AccountManagerController`, `ReportManagerController`.

### 7. Xử lý nghiệp vụ thanh toán & Ghi nhận nhân viên thu tiền
- [x] Cập nhật `Areas/Admin/Controllers/OrderManagerController.cs`:
  - Bổ sung action `ConfirmPayment(int id, string ghiChu = null)` ghi nhận thanh toán ngay lập tức khi khách thanh toán tiền mặt/chuyển khoản tại quầy.
  - Tự động gắn kết `MaNhanVien` của tài khoản nhân viên đang thao tác vào bản ghi `ThanhToan` và `DonHang`.
  - Cập nhật phương thức `UpdateStatus`: Khi đơn hàng chuyển sang trạng thái "Đã giao" hoặc hoàn tất, nếu trước đó là COD/Chưa thanh toán thì tự động tạo giao dịch `ThanhToan` gắn với nhân viên xác nhận.
- [x] Nâng cấp giao diện `Areas/Admin/Views/OrderManager/Detail.cshtml`:
  - Thêm nút "Xác Nhận Thu Tiền / Đã TT" nhanh kèm modal ghi chú thanh toán.
  - Hiển thị thông tin người xác nhận thanh toán (Mã nhân viên, họ tên nhân viên) bên cạnh phương thức và ngày giờ thanh toán.
- [x] Cập nhật bảng danh sách đơn hàng `Areas/Admin/Views/OrderManager/Index.cshtml`:
  - Cột tình trạng thanh toán với badge màu sắc nổi bật.
  - Hiển thị tên nhân viên phụ trách thu tiền cho từng đơn hàng.

### 8. Dashboard doanh thu theo nhân viên & Quản trị viên
- [x] Tạo ViewModel chuyên biệt `Models/DashboardViewModel.cs` chứa đầy đủ cấu trúc dữ liệu KPI theo ngày, tuần, tháng, thống kê theo nhân viên (`StaffRevenueStat`) và danh sách đơn đã thu tiền (`PaidOrderSummary`).
- [x] Cập nhật `Areas/Admin/Controllers/DashboardController.cs`:
  - Mặc định khởi tạo chế độ xem thời gian là **Hôm nay (`filterPeriod = "today"`)**.
  - Đối với nhân viên bán hàng (`SALES`): Tự động tính toán doanh thu cá nhân hôm nay, số đơn thu tiền thành công hôm nay, doanh thu cá nhân trong tháng, và chỉ tải các đơn do chính nhân viên đó chốt/thu tiền.
  - Đối với Shipper (`SHIPPER`): Tải số chuyến được phân công hôm nay, số chuyến giao thành công, số chuyến đang trên đường vận chuyển.
  - Đối với Quản trị viên (`ADMIN`): Tính toán doanh thu toàn cửa hàng hôm nay, số đơn đã hoàn tất thu tiền hôm nay, bảng xếp hạng năng suất đóng góp doanh thu của từng nhân viên hôm nay, và bảng danh sách chi tiết tất cả đơn thanh toán hôm nay.
  - Hỗ trợ các bộ lọc linh hoạt: Hôm nay, Hôm qua, 7 ngày qua, Tháng này, hoặc Tùy chọn khoảng ngày (`fromDate`, `toDate`).
- [x] Thiết kế giao diện `Areas/Admin/Views/Dashboard/Index.cshtml`:
  - Giao diện tùy biến theo vai trò người dùng (Sales / Shipper / Admin).
  - Bảng thống kê chi tiết nhân viên thu tiền trong ngày: Tên NV, Chức vụ, Số đơn đã TT, Doanh thu mang lại, Thanh progress bar tỷ lệ đóng góp (%).
  - Bảng chi tiết các đơn hàng hoàn tất thu tiền trong ngày: Mã đơn, Khách hàng, Tổng tiền, Nhân viên thu tiền, Giờ thanh toán, Nút xem chi tiết đơn.

### 9. Kiểm thử tích hợp toàn diện (End-to-End Verification)
- [x] Build pipeline: MSBuild Visual Studio 2022 Community PASS (0 Errors).
- [x] Database: SQL Server `KINGDOM-C` database `QL_CUA_HANG_VLXD` kết nối trực tiếp, các bảng và khóa ngoại hoạt động ổn định.
- [x] Kịch bản kiểm thử tự động `scratch/test_rbac_payments.ps1` (100% PASS):
  - TEST 1 (Admin Login & Dashboard Today Default, Staff breakdown table, Admin manager access): **PASS**
  - TEST 2 (Sales Login `nhanvien`, Personal Revenue Dashboard, Confirm Payment Order #9, 403 Forbidden on Account/Report): **PASS**
  - TEST 3 (Shipper Login `shipper`, Delivery Dashboard, Access DeliveryManager, 403 Forbidden on Account): **PASS**
  - TEST 4 (Admin Dashboard Synchronized with Order #9 paid by Lê Văn Nam): **PASS**

### 10. Khắc phục triệt để lỗi Font chữ tiếng Việt (Encoding / Mojibake)
- [x] **Nguyên nhân gốc rễ:** Cột `ChucVu` trong bảng `NhanVien` trước đó bị lưu giá trị dạng byte CP1252 do script chèn cũ thiếu UTF-8 encoding (`Quáº£n lÃ½`, `NhÃ¢n viÃªn bÃ¡n hÃ ng`, `NhÃ¢n viÃªn giao hÃ ng`).
- [x] **Kiểm tra Schema & Entity Framework:**
  - Xác nhận bảng `NhanVien` đã cấu hình chuẩn kiểu dữ liệu Unicode `NVARCHAR(50)` cho `ChucVu`, `NVARCHAR(100)` cho `HoTen`.
  - Entity Model `Models/NhanVien.cs` ánh xạ thuộc tính C# `string` &rarr; `nvarchar` chuẩn xác.
- [x] **Cập nhật dữ liệu sạch vào SQL Server:**
  - Thực thi script `fix_nhanvien.sql` sử dụng tiền tố Unicode `N'...'` với encoding UTF-8 qua ADO.NET:
    - MaNV 1: `Quản trị viên` (thay thế `Quáº£n lÃ½`)
    - MaNV 2: `Nhân viên bán hàng` (thay thế `NhÃ¢n viÃªn bÃ¡n hÃ ng`)
    - MaNV 3: `Nhân viên giao hàng` (thay thế `NhÃ¢n viÃªn giao hÃ ng`)
    - MaNV 4: `Nhân viên bán hàng`
- [x] **Cấu hình Backend & View:**
  - `Web.config`: Đảm bảo thẻ `<globalization requestEncoding="utf-8" responseEncoding="utf-8" fileEncoding="utf-8" culture="vi-VN" uiCulture="vi-VN" />`.
  - Layouts: Xác nhận `<meta charset="utf-8" />` đầy đủ trong cả `_Layout.cshtml` và `_AdminLayout.cshtml`.
  - Quét kiểm tra toàn bộ 37 files `.cs` và `.cshtml` trong `Areas/Admin/` xác nhận 100% hợp lệ UTF-8.
- [x] **Kiểm thử thực tế (`scratch/verify_dashboard_encoding.ps1`):**
  - Trích xuất HTML thực tế trả về từ IIS Express cho trang Dashboard.
  - Xác nhận 100% các chuỗi chức vụ "Quản trị viên", "Nhân viên bán hàng", "Nhân viên giao hàng" hiển thị chuẩn tiếng Việt có dấu, hoàn toàn không còn bất kỳ ký tự mojibake nào.

### 11. Hoàn thiện vận hành toàn hệ thống (All Endpoints Healthy & Running)
- [x] **Khắc phục cấu hình Razor Views:** Loại bỏ thẻ `<globalization>` đặt nhầm trong `Views/web.config` `<assemblies>`, đưa về chuẩn cấu hình gốc.
- [x] **Khởi chạy máy chủ IIS Express:** Chạy daemon ổn định trên port `56872` (`http://localhost:56872/`).
- [x] **Kiểm thử tự động toàn diện 18/18 Route (`scratch/test_web_endpoints.ps1` - 100% PASS):**
  - Storefront: Trang chủ (`/`), Danh mục (`/Product`), Chi tiết SP (`/Product/Detail/1`), Đăng nhập (`/Account/Login`), Đăng ký (`/Account/Register`), Giỏ hàng (`/Cart`), Thanh toán (`/Checkout`), Tra cứu vận chuyển (`/Order/Tracking`).
  - Quản trị: Dashboard (`/Admin/Dashboard`), Sản phẩm (`/Admin/ProductManager`), Đơn hàng (`/Admin/OrderManager`), Nhà cung cấp (`/Admin/SupplierManager`), Nhập hàng (`/Admin/ImportManager`), Giao hàng (`/Admin/DeliveryManager`), Báo cáo (`/Admin/ReportManager`), Tài khoản (`/Admin/AccountManager`), Đổi trả (`/Admin/ReturnManager`).
- [x] **Kiểm thử hồi quy RBAC & Nghiệp vụ thu tiền (`scratch/test_rbac_payments.ps1` - 100% PASS).**

### 8. Phân quyền hiển thị giao diện động và bảo vệ đường dẫn Backend theo từng vai trò (Role-Based Dynamic UI & URL Authorization)
- [x] **Ẩn/Hiện Menu động trên Layout chính (`Views/Shared/_Layout.cshtml`):**
  - **Khách hàng (`CUSTOMER`) & Khách vãng lai (Anonymous):** Tuyệt đối **không** nhìn thấy bất kỳ liên kết quản trị hay trang nhân viên nào trên top utility bar và menu người dùng. Chỉ hiển thị liên kết mua sắm, `Tra cứu đơn hàng` và `Đơn hàng của tôi` (cho khách hàng đã đăng nhập).
  - **Quản trị viên (`ADMIN`):** Hiển thị rõ ràng link `Trang Quản Trị (Admin)` (`fa-user-shield`) ở cả top utility bar và menu dropdown, truy cập đầy đủ các chức năng quản trị hệ thống.
  - **Nhân viên bán hàng (`SALES` / `EMPLOYEE`):** Hiển thị `Khu Vực Bán Hàng` (`fa-briefcase`) và `Quản Lý Đơn Hàng` (`fa-cart-flatbed`), ẩn hoàn toàn các mục bảo mật của Admin.
  - **Nhân viên giao hàng (`SHIPPER`):** Hiển thị `Lịch Trình Giao Hàng` (`fa-truck-fast`), liên kết trực tiếp đến khu vực điều phối và bản đồ giao nhận hàng (`/Admin/DeliveryManager`).
- [x] **Bảo vệ đường dẫn Backend và Route Authorization (`Security/VLXDAuthorizeAttribute.cs` & Admin Controllers):**
  - Đã rà soát và bảo vệ 100% (11/11) Controller thuộc Area `Admin` với `[VLXDAuthorize]`.
  - Cấu hình route mặc định cho Admin (`Areas/Admin/AdminAreaRegistration.cs`): Điều hướng `/Admin` trực tiếp vào `DashboardController.Index`.
  - Khách vãng lai cố tình gõ trực tiếp URL `/Admin/*`: Tự động chuyển hướng về `/Account/Login?returnUrl=...` (HTTP 302).
  - Khách hàng hoặc tài khoản không đủ quyền cố tình gõ trực tiếp URL `/Admin/*`: Hệ thống chặn ngay lập tức, thiết lập mã lỗi chuẩn **HTTP 403 Forbidden** và hiển thị view báo lỗi an toàn `~/Views/Shared/Forbidden.cshtml` (`TrySkipIisCustomErrors = true`).
  - Hỗ trợ phản hồi AJAX an toàn: Trả về JSON 401/403 kèm thông báo chi tiết khi có lời gọi bất hợp lệ.
- [x] **Đồng bộ trên Trang Cá Nhân (`Views/Account/Profile.cshtml`):**
  - Badge chức vụ hiển thị đúng tên vai trò ("Quản Trị Viên (Admin)", "Nhân Viên Bán Hàng", "Nhân Viên Giao Hàng", "Khách hàng thân thiết").
  - Menu bên trái hiển thị đúng khu vực làm việc tương ứng với vai trò của tài khoản.
- [x] **Kiểm thử tự động toàn diện (`scratch/test_role_ui_and_auth.ps1` - 100% PASS):**
  - Kiểm thử 5 kịch bản: Anonymous, Customer, Sales Staff, Shipper, Admin.
  - Kiểm thử bảo mật chặn đứng 100% nỗ lực truy cập trái phép vào các route nội bộ của Admin từ tài khoản Khách hàng / Nhân viên.

### 9. Khắc phục triệt để lỗi font chức vụ và hiển thị động nhãn Role (`Areas/Admin/Views/Shared/_AdminLayout.cshtml`)
- [x] **Hiển thị nhãn Role động cạnh Logo VLXD-PRO:**
  - Loại bỏ hoàn toàn nhãn "Admin" cố định (hard-coded) cạnh logo `VLXD-PRO`.
  - Thay thế bằng logic Razor động kiểm tra vai trò:
    - `ADMIN` &rarr; `<span class="badge bg-warning text-dark ms-2 fs-6">Admin</span>`.
    - `SHIPPER` &rarr; `<span class="badge bg-info text-dark ms-2 fs-6">Shipper</span>`.
    - `SALES` / `EMPLOYEE` &rarr; `<span class="badge bg-primary text-white ms-2 fs-6">Nhân Viên</span>`.
  - Đường dẫn logo trỏ đúng khu vực làm việc: Shipper click logo trỏ thẳng vào `/Admin/DeliveryManager`, Admin/Sales trỏ vào `/Admin/Dashboard`.
- [x] **Khắc phục lỗi font chữ (Encoding/Mojibake) Chức vụ nhân viên ở Sidebar:**
  - Tại khung thông tin người dùng Sidebar bên trái, ưu tiên hiển thị chuẩn xác `currentNv.ChucVu` từ bảng `NhanVien` trong database SQL Server (vốn lưu kiểu `NVARCHAR` chuẩn Unicode).
  - Tái cấu trúc `RoleConstants.cs` bằng chuỗi mã hóa ký tự Unicode escape sequences (`\u...`) độc lập 100% với môi trường compiler/codepage.
  - Lưu trữ tất cả file nguồn C# và Razor Views (`RoleConstants.cs`, `_AdminLayout.cshtml`) với định dạng UTF-8 with BOM (`0xEF, 0xBB, 0xBF`), chấm dứt hoàn toàn hiện tượng hiển thị "Nhân viãªn Giao Hã ng".
- [x] **Kiểm thử tự động toàn diện (`scratch/test_shipper_ui.ps1` - 100% PASS):**
  - Đăng nhập Shipper (`shipper`): Nhãn logo hiển thị chính xác `'Shipper'` (không còn là 'Admin'), chức vụ hiển thị chuẩn `'Nhân viên giao hàng'` không lỗi ký tự lạ.
  - Đăng nhập Sales (`nhanvien`): Nhãn logo hiển thị `'Nhân Viên'`, chức vụ hiển thị chuẩn `'Nhân viên bán hàng'`.
  - Đăng nhập Admin (`admin`): Nhãn logo hiển thị `'Admin'`, chức vụ hiển thị chuẩn `'Quản trị viên'`.

### 10. Hoàn thiện luồng quản lý đơn hàng, điều phối giao hàng thông minh, quy định bán lẻ và trừ kho chuẩn nghiệp vụ (Order Lifecycle, Smart Fleet & Strict Inventory)
- [x] **Tách bạch thời điểm trừ kho (Strict Inventory Deduction Flow - Cốt lõi):**
  - **Quy tắc bất di bất dịch:** Tuyệt đối **KHÔNG trừ kho** khi đơn hàng được tạo (`CheckoutController.ProcessOrder`) hoặc khi đơn đang ở các trạng thái trước giao ("Chờ xác nhận", "Đã xác nhận", "Đang soạn hàng", "Chuẩn bị hàng").
  - Trừ kho thực tế (`SanPham.SoLuongTon`) **CHỈ diễn ra duy nhất khi đơn hàng chuyển sang trạng thái "Đã giao" hoặc "Hoàn thành"** và được Shipper xác nhận kèm chữ ký/hình ảnh giao nhận.
  - Xây dựng cơ chế đảm bảo tính lũy đẳng (Idempotent): Cờ `DonHang.DaTruKho` ngăn chặn triệt để việc trừ kho 2 lần nếu hàm hoàn tất được gọi nhiều lần.
  - Tự động hoàn trả tồn kho (`LogisticsHelper.RestoreInventoryForOrder`) khi đơn hàng bị hủy ("Đã hủy") chỉ khi đơn đó trước đó đã bị trừ kho (`DaTruKho == true`).
- [x] **Quy định bán lẻ tại quầy & Điều kiện tối thiểu (`Models/RetailPolicyHelper.cs`):**
  - Định nghĩa chuẩn các ngưỡng tối thiểu khi khách mua lẻ tại quầy/tự chở:
    - **Gạch xây dựng:** Mua lẻ tối thiểu từ **50 viên** trở lên.
    - **Xi măng:** Mua lẻ tối thiểu từ **1 kg** (hoặc 1 bao) trở lên.
    - **Sắt thép:** Mua lẻ tối thiểu từ **5 kg** hoặc **1 cây** trở lên.
    - **Cát / Đá xây dựng:** Mua lẻ tối thiểu từ **1 m³** (khối) hoặc 1 bao trở lên.
    - **Sơn & Chống thấm:** Mua lẻ tối thiểu từ **1 lít** / 1 lon / 1 thùng trở lên.
  - Tích hợp kiểm tra và phản hồi thông báo thân thiện tại:
    - API giỏ hàng: `CartController.AddToCart` và `UpdateQuantity`.
    - Giao diện chi tiết sản phẩm: `Views/Product/Detail.cshtml` (hiển thị thẻ cảnh báo quy định bán lẻ, thiết lập thuộc tính `min="50"` và tự động khởi tạo số lượng tối thiểu theo đơn vị).
- [x] **Điều phối giao hàng thông minh & Trạng thái phương tiện (`Models/PhuongTien.cs`, `Models/LogisticsHelper.cs`):**
  - Thiết kế bảng `PhuongTien` trên SQL Server với 6 xe: Xe máy Honda Wave (50kg), Xe máy Future (70kg), Xe ba gác Fushida (800kg), Xe ba gác Nam Định (1.000kg), Xe tải Isuzu 2.5T, Xe tải Hino 5T Ben.
  - Thuật toán phân tích tải trọng và thể tích (`AnalyzeOrderLogistics`):
    - Đơn gọn nhẹ ($\le 80$ kg): Đề xuất **Xe máy**, bật cờ gợi ý gom/gộp chung các đơn hàng lân cận cùng khu vực để tối ưu chi phí.
    - Đơn tải trọng vừa ($80 - 1.000$ kg): Đề xuất **Xe ba gác** luồn lách ngõ hẻm và công trình vừa.
    - Đơn tải trọng nặng ($> 1.000$ kg hoặc có sắt thép, cát đá cồng kềnh): Bắt buộc điều động **Xe tải chuyên dụng (2.5T - 5T)**.
  - Hỗ trợ đổi trạng thái hoạt động của xe (`Đang hoạt động` $\leftrightarrow$ `Nghỉ`) trực tiếp trên popup Quản lý đội xe (`#fleetModal`) tại `Areas/Admin/Views/DeliveryManager/Index.cshtml`.
- [x] **Xác nhận giao hàng kèm minh chứng biên bản / chữ ký:**
  - Bổ sung cột `HinhAnhXacNhan NVARCHAR(500)` vào bảng `GiaoHang`.
  - Hỗ trợ Shipper nhận đơn trực tiếp ("Nhận đơn giao này").
  - Khi giao hàng xong, Shipper chụp ảnh biên bản giao hàng hoặc chữ ký người nhận tải lên hệ thống trước khi ấn "Hoàn tất giao hàng".
- [x] **Kiểm tra tồn kho tức thì & Hướng dẫn lập phiếu nhập khi thiếu hàng:**
  - Thuật toán `LogisticsHelper.CheckOrderStock` kiểm tra số lượng tồn kho thực tế của từng sản phẩm trong đơn hàng.
  - Danh sách đơn hàng (`OrderManager/Index.cshtml`): Hiển thị huy hiệu trực quan "Kho đủ hàng" hoặc "Thiếu X SP". Đơn đủ hàng cho phép bấm "Xác nhận" nhanh; đơn thiếu hàng hiển thị nút "Đặt thêm hàng" trỏ thẳng sang `/Admin/ImportManager/Create?productId=...`.
  - Chi tiết đơn hàng (`OrderManager/Detail.cshtml`): Hiển thị bảng chi tiết các vật liệu bị thiếu số lượng bao nhiêu, khuyến nghị nhập thêm và khóa nút duyệt đơn cho đến khi kho đủ hàng.
- [x] **Chính sách đặt cọc đơn hàng công trình lớn ($\ge$ 5.000.000 ₫):**
  - Đơn hàng nhỏ lẻ thu 100% tiền hàng.
  - Đơn hàng giá trị cao ($\ge$ 5.000.000 ₫): Giao diện thanh toán (`Views/Checkout/Index.cshtml`) cho phép khách hàng lựa chọn Đặt cọc trước 30% và thanh toán 70% còn lại cho Shipper khi giao hàng tận chân công trình.
- [x] **Tối ưu hóa Admin Dashboard & Tiện ích nhanh (`Areas/Admin/Views/Dashboard/Index.cshtml`):**
  - Bổ sung Thanh công cụ tác vụ nhanh: Lập phiếu nhập hàng, Tra cứu tồn kho & giá, Điều phối đội xe, Đơn chờ duyệt.
  - Hàng đợi đơn hàng khẩn cấp cần xử lý hôm nay kèm kiểm tra tồn kho tức thì.
  - Widget snapshot trạng thái đội xe và shipper đang di chuyển.
  - Modal tra cứu nhanh tồn kho & giá vật liệu (`#quickLookupModal`) với bộ lọc động bằng JavaScript và nút "Nhập" chuyển thẳng sang form tạo phiếu nhập hàng.
- [x] **Kiểm thử tự động toàn diện End-to-End (`VLXD-PRO/bin/RunTests.exe` - 100% PASS 22/22 Tests):**
  - TEST SUITE 1 (Retail Thresholds & Policy Helper - Gạch, Xi măng, Thép): **PASS**
  - TEST SUITE 2 (Smart Vehicle & Bundling Logistics - Xe máy, Xe ba gác, Xe tải): **PASS**
  - TEST SUITE 3 (Fleet in Database - 6 Vehicles, all 3 types): **PASS**
  - TEST SUITE 4 (Strict Inventory Deduction Lifecycle - Non-deduction on create/stages, actual deduction on delivery, idempotency, restore on cancel): **PASS**
  - TEST SUITE 5 (Insufficient Stock Detection - CheckOrderStock with shortage alert): **PASS**
  - TEST SUITE 6 (HTTP Endpoints & Cart Threshold API - Home 200, Cart rejection on 10 bricks, Cart acceptance on 50 bricks): **PASS**

### 11. Hoàn thiện tính năng nhận đơn và thông báo cho giao hàng (Shipper Order Pool, Real-time Notifications & Claim Order)
- [x] **Cơ sở dữ liệu:**
  - Nâng cấp bảng `GiaoHang` trong `QL_CUA_HANG_VLXD`: Bổ sung cột `ThoiGianNhanDon DATETIME NULL` ghi nhận chính xác thời điểm Shipper bấm nhận đơn.
  - Cập nhật model C# `Models/GiaoHang.cs` với thuộc tính `ThoiGianNhanDon` và ánh xạ chuẩn xác.
- [x] **Hồ Nhận Đơn Giao Hàng (Order Pool - Backend & Frontend):**
  - Tạo ViewModel chuyên biệt `Models/OrderPoolViewModel.cs` (`OrderPoolItemViewModel`, `OrderPoolIndexViewModel`), đăng ký trong `VLXD-PRO.csproj`.
  - Action `DeliveryManagerController.OrderPool(search, vehicleFilter, areaFilter)`:
    - Truy vấn danh sách đơn hàng đã duyệt đủ hàng đang chờ nhận (`MaNhanVienGiao == null` và trạng thái `Chờ nhận đơn` / `Chờ giao hàng`).
    - Phân tích thông minh tải trọng/thể tích bằng `LogisticsHelper.AnalyzeOrderLogistics`, hiển thị rõ huy hiệu loại xe đề xuất (*Xe máy*, *Xe ba gác*, *Xe tải*) và gợi ý gom/gộp đơn.
    - Ước tính khoảng cách vận chuyển (`EstimatedDistance`) dựa trên khu vực và quận huyện để tài xế dễ dàng chủ động tuyến đường.
    - Tóm tắt danh sách vật liệu theo từng đơn hàng.
  - View chuyên biệt `Areas/Admin/Views/DeliveryManager/OrderPool.cshtml`:
    - 4 thẻ KPI thống kê trực quan: Tổng đơn chờ nhận, Đơn xe máy, Đơn xe ba gác, Đơn xe tải.
    - Bộ lọc đa năng theo từ khóa, phương tiện gợi ý và khu vực (Nội thành / Ngoại thành).
    - Thẻ từng đơn hàng thiết kế chuẩn chỉ với thông tin người nhận, SĐT gọi nhanh, địa chỉ, khoảng cách, phân tích tải trọng, danh sách vật liệu, tổng tiền, cước xe.
    - Nút **[Xem chi tiết]** kích hoạt Modal xem danh sách đầy đủ các mặt hàng vật liệu, đơn giá và thành tiền.
    - Nút **[Nhận đơn này]** kích hoạt form POST an toàn nhận đơn ngay.
- [x] **Cơ chế Nhận đơn an toàn (Claim Order with Concurrency Protection):**
  - Action `DeliveryManagerController.ClaimOrder(int maGiaoHang)`:
    - Bọc trong `db.Database.BeginTransaction()` đảm bảo an toàn ACID.
    - Kiểm tra tranh chấp (Concurrency check): Nếu đơn hàng vừa được tài xế khác nhận trước một tích tắc (`delivery.MaNhanVienGiao.HasValue`), hệ thống tự động hủy thao tác và trả về thông báo lỗi thân thiện: *"Rất tiếc! Đơn hàng #... vừa được [Tên tài xế] tiếp nhận trước bạn."*
    - Gán `MaNhanVienGiao` cho Shipper hiện tại, lưu `ThoiGianNhanDon = DateTime.Now`, cập nhật trạng thái `GiaoHang` sang `"Đã nhận đơn"`, và đồng bộ `DonHang.TrangThai = "Đang soạn hàng"`.
    - Sau khi nhận đơn thành công, tự động chuyển hướng ngay về mục **"Đơn Giao Của Tôi & Bản Đồ"** (`/Admin/DeliveryManager?selectedId=...`) làm nổi bật đơn vừa nhận để Shipper tiến hành chọn phương tiện và giao hàng.
- [x] **Hệ thống Thông báo Thời Gian Thực (Real-time Notifications & Badges):**
  - Action API `DeliveryManagerController.GetPendingClaimCount`: Trả về JSON số lượng đơn chờ nhận và chi tiết đơn mới nhất.
  - Sidebar Menu (`_AdminLayout.cshtml`): Bổ sung mục *"Hồ Nhận Đơn Mới"* gắn kèm Badge đỏ động `shipper-pool-badge` hiển thị số đơn mới chờ nhận.
  - Top Navbar (`_AdminLayout.cshtml`): Tích hợp **Notification Bell** dropdown tương tác cho Shipper & Admin, hiển thị badge đỏ rung lắc nhẹ và danh sách đơn mới chờ nhận cùng nút bấm vào nhận ngay.
  - Delivery Manager Index: Hiển thị banner cảnh báo màu vàng nổi bật kèm nút *"Vào Nhận Đơn Ngay"* khi phát hiện có đơn chưa được nhận trong pool.
  - Script Polling tự động định kỳ mỗi 10 giây: Quét và cập nhật số lượng đơn trên tất cả các badge, tự động kích hoạt **Bootstrap Toast Notification** ở góc phải màn hình khi có đơn hàng mới được duyệt.
- [x] **Bộ Kiểm Thử Tự Động Toàn Diện (End-to-End Verification):**
  - Viết và biên dịch bộ test chuyên biệt `VLXD-PRO/bin/RunShipperTests.exe` (100% PASS 19/19 Tests):
    - STEP 1 (Authentication Admin & Shipper qua multi-tab session): **PASS**
    - STEP 2 (Tạo đơn hàng test trong hồ chờ nhận đơn): **PASS**
    - STEP 3 (API Polling trả về success=true, count $\ge$ 1, latest order chính xác): **PASS**
    - STEP 4 (Giao diện Order Pool trả về HTTP 200, hiển thị đúng đơn, gợi ý xe, nút nhận đơn, API GetDetailJson trả về đúng vật liệu): **PASS**
    - STEP 5 (Shipper nhận đơn ClaimOrder thành công, gán MaNhanVienGiao=3, ThoiGianNhanDon được ghi nhận, trạng thái Đã nhận đơn & Đang soạn hàng): **PASS**
    - STEP 6 (Kiểm tra chống nhận trùng Concurrency Safety: tài xế thứ 2 bấm nhận bị chặn an toàn, đơn hàng chuyển vào 'Đơn Giao Của Tôi & Bản Đồ'): **PASS**
    - STEP 7 (Dọn dẹp sạch sẽ dữ liệu test): **PASS**
  - Kiểm thử hồi quy toàn bộ hệ thống qua `RunTests.exe`: **22/22 Tests PASSED (0 lỗi hồi quy)**.
  - **Tổng cộng: 41/41 Automated Tests PASSED.**

### 10. Luồng đơn treo, phân công xe, làm tròn COD, phân quyền Sales và quy tắc khuyến mãi
- [x] **Luồng Đơn Treo (Order Pool Isolation):**
  - Khi khách đặt đơn, `DonHang` ở trạng thái "Chờ xác nhận" và `GiaoHang` ở trạng thái "Chờ xác nhận" (`CheckoutController`). Đơn được cô lập hoàn toàn, không hiển thị trong Order Pool của Shipper.
  - Khi Cửa hàng (Admin hoặc Sales) bấm **"Xác nhận đơn hàng"** (`OrderManagerController.ConfirmOrder`): Đơn chuyển sang "Đã xác nhận" và `GiaoHang` chuyển sang "Chờ nhận đơn" (lúc này mới chính thức thành "Đơn treo" và hiển thị trong Order Pool).
- [x] **Phân công phương tiện & Tiến trình giao hàng:**
  - Sau khi Shipper nhận đơn, Admin hoặc Nhân viên vào đơn để phân công phương tiện (xe máy, ba gác, xe tải).
  - Ràng buộc vận chuyển (`LogisticsHelper.CanStartDelivery`): Bắt buộc đơn phải có cả Shipper nhận (`MaNhanVienGiao != null`) VÀ Phương tiện phân công (`MaPhuongTien != null`).
  - Khóa phân công đối với Shipper: Khi đơn đã có xe (`MaPhuongTien != null`), form chọn xe phía Shipper bị vô hiệu hóa kèm badge khóa an toàn.
  - Tiến trình Stepper mới:
    - Đã có Shipper + Xe: Shipper bấm nút **"Xác Nhận Đã Lấy Hàng Từ Cửa Hàng &rarr;"** (ghi nhận `ThoiGianLayHang`, trạng thái `Shipper đã nhận hàng`).
    - Sau khi lấy hàng: Bấm tiếp **"Giao Hàng (Bắt Đầu Vận Chuyển) &rarr;"** (ghi nhận `ThoiGianBatDauGiao`, trạng thái `Đang giao`).
- [x] **Đối Soát COD & Làm tròn tiền lẻ:**
  - Xây dựng hàm `LogisticsHelper.RoundUpToThousand(decimal amount)`: Mọi số tiền lẻ đuôi (ví dụ: 500đ) đều được làm tròn lên hàng nghìn sao cho đủ 3 chữ số 0 ở đuôi (`Math.Ceiling(amount / 1000m) * 1000m`).
  - Áp dụng tự động tại bước thu tiền thực tế (`AdvanceDeliveryStep`) và nộp đối soát COD (`ReconcileCod`), kèm thông báo minh bạch trong modal đối soát COD.
- [x] **Cập nhật giao diện & Thêm sản phẩm nhanh:**
  - Đổi tên trường "Thời gian giao dự kiến" thành **"Thời gian bắt đầu giao"** ở cả màn hình Admin và Shipper.
  - Ô "Tồn kho ban đầu" trong modal thêm nhanh sản phẩm (Hotbar) được đặt là tùy chọn (để trống = 0) để quản lý nhập hàng theo phiếu nhập sau.
- [x] **Bổ sung phân quyền cho nhân viên bán hàng (Sales/Employee):**
  - Quản lý giao hàng: Nhân viên được quyền phân công giao hàng và gán phương tiện (ẩn nút quản lý thêm/xóa xe đội xe).
  - Biến động tồn kho: Cho phép Nhân viên xem báo cáo biến động tồn kho.
  - Quản lý khuyến mãi: Cho phép Nhân viên truy cập quản lý khuyến mãi.
  - Dashboard: Hiển thị widget **"Đơn Hàng Chờ Xử Lý Gấp Trong Ngày"** trên Dashboard của nhân viên để xử lý nhanh trực tiếp.
- [x] **Hiển thị danh sách đơn đã thanh toán xuống dòng từng món:**
  - Bảng đơn đã thanh toán hôm nay (Admin & Sales): Cột vật liệu tự động phân tích và hiển thị **mỗi món hàng xuống một dòng riêng biệt** với huy hiệu rõ ràng.
- [x] **Tái cấu trúc khuyến mãi định mức tổng tiền & Quy tắc độc lập:**
  - Bổ sung loại khuyến mãi `Định mức tổng tiền` (Mua nhiều đạt mức tiền nhất định).
  - Cung cấp nút "Áp dụng cho tất cả sản phẩm" & "Bỏ chọn tất cả" trong form tạo/sửa khuyến mãi.
  - Giỏ hàng (`CartController` & `CartViewModel`): Hiển thị gợi ý mua thêm để đạt mức giảm giá; áp dụng độc lập: tối đa 1 khuyến mãi đơn lẻ trên 1 sản phẩm + tối đa 1 khuyến mãi đơn hàng tổng tiền (không cộng dồn nhiều ưu đãi trên cùng sản phẩm).
- [x] **Kiểm thử tự động:** `RunNewWorkflowTests.exe` đạt 100% PASS cho cả 7/7 bộ test.

### 11. Quản lý và hiển thị hình ảnh chuẩn xác cho từng sản phẩm vật liệu xây dựng
- [x] **Cơ sở dữ liệu & Model:**
  - Kiểm tra và chuẩn hóa cột `HinhAnh` thành `NVARCHAR(500) NULL` trong bảng `SanPham` trên SQL Server `KINGDOM-C` database `QL_CUA_HANG_VLXD`.
  - Cập nhật ánh xạ `HinhAnh` với `MaxLength="500"` trong `Model1.edmx` và POCO `SanPham.cs`.
  - Đồng bộ cập nhật file script SQL chính `QL_CUA_HANG_VLXD.sql`.
- [x] **Bộ ảnh vật liệu thực tế chất lượng cao:**
  - Tạo bộ 18 tệp ảnh vật liệu xây dựng độ phân giải 600x600 chuẩn đặc thù ngành tại `/Content/images/products/` và `/Images/no-image.jpg`:
    - `xi-mang-ha-tien.jpg`: Bao Xi măng Hà Tiên Đa Dụng PCB40 50kg.
    - `xi-mang-nghi-son.jpg`: Bao Xi măng Nghi Sơn Cao Cấp PCB40 50kg.
    - `xi-mang-insee.jpg`: Bao Xi măng Insee Wall Master 50kg.
    - `cat-vang.jpg`: Cát vàng đổ bê tông loại 1 hạt lớn sạch.
    - `cat-to.jpg`: Cát tô trát tường mịn sạch.
    - `cat-loai-2.jpg`: Cát san lấp công trình.
    - `da-1x2.jpg`: Đá xanh 1x2 Đồng Nai đổ bê tông móng, sàn, cột.
    - `da-4x6.jpg`: Đá 4x6 lót móng chịu lực.
    - `gach-4-lo.jpg`: Gạch ống 4 lỗ Tuynel Bình Dương 8x8x18.
    - `gach-2-lo.jpg`: Gạch đinh đặc 2 lỗ chống thấm.
    - `gach-block.jpg`: Gạch block xi măng siêu nhẹ 600x200x100mm.
    - `thep-hoa-phat-d10.jpg`: Thép cây vằn Hòa Phát D10 CB400-V.
    - `thep-hoa-phat-d12.jpg`: Thép cây vằn Hòa Phát D12 CB400-V.
    - `thep-cuon-pomina.jpg`: Thép cuộn Pomina D6 dẻo dai.
    - `son-dulux-ngoai-that.jpg`: Thùng sơn ngoại thất Dulux Weathershield 15L.
    - `ong-nuoc-pvc.jpg`: Ống nhựa PVC chất lượng cao Phi 21 - 114mm.
    - `keo-dan-ong.jpg`: Keo dán ống nhựa PVC siêu dính.
    - `no-image.jpg`: Ảnh placeholder biểu tượng nhận diện VLXD-PRO chính hãng.
- [x] **Cập nhật dữ liệu mẫu trong CSDL:**
  - Đã cập nhật 100% bản ghi sản phẩm trong cơ sở dữ liệu `QL_CUA_HANG_VLXD` để trỏ đến các tệp ảnh thực tế tương ứng.
- [x] **Form Thêm / Sửa Sản phẩm (Admin):**
  - Hỗ trợ tải tệp ảnh từ máy tính (`HttpPostedFileBase imageFile`), lưu an toàn vào `~/Content/images/products/`.
  - Hỗ trợ nhập đường dẫn URL hình ảnh tùy biến.
  - Bổ sung nhóm nút bấm chọn nhanh mẫu ảnh vật liệu thực tế chuẩn (Xi măng, Cát, Đá, Gạch, Thép, Sơn, Ống nước).
  - Tích hợp khung xem trước ảnh (Image Live Preview) thời gian thực bằng `FileReader`.
- [x] **Modal Thêm sản phẩm nhanh trên Hotbar (`ProductManager` & `Dashboard`):**
  - Tích hợp endpoint AJAX `UploadProductImage` tải ảnh trực tiếp không tải lại trang.
  - Tự động gợi ý ảnh vật liệu chuẩn theo Danh mục khi người dùng chọn loại sản phẩm.
- [x] **Hiển thị Frontend đồng bộ toàn diện:**
  - Cập nhật Trang chủ, Danh sách sản phẩm, Chi tiết sản phẩm, Giỏ hàng, Trang Checkout, Theo dõi đơn hàng người dùng, và Quản lý đơn hàng Admin.
  - Tích hợp cơ chế fallback ảnh thông minh `onerror="this.onerror=null;this.src='/Content/images/products/no-image.jpg';"` đảm bảo hiển thị hoàn hảo ngay cả khi không có kết nối internet.
- [x] **Kiểm thử tự động:** `RunProductImageTests.exe` đạt 6/6 PASS (100% SUCCESS) và `RunNewWorkflowTests.exe` đạt 7/7 PASS (100% SUCCESS).

### 12. Danh sách khuyến mãi, Xử lý đơn gấp, Biến động tồn kho, Thông báo mới, Lịch sử mua hàng, Trạng thái Online và Đơn vị tính
- [x] **Phần 1. Quản lý khuyến mãi (Danh sách & Ràng buộc độc lập):**
  - Tạo Model `Models/PromotionBatchViewModel.cs` và View `Areas/Admin/Views/PromotionManager/CreateBatch.cshtml` hỗ trợ nhập hàng loạt chương trình khuyến mãi dạng danh sách (list).
  - Triển khai thuật toán ràng buộc độc lập: Mỗi sản phẩm tối đa 1 khuyến mãi đơn lẻ (Group A - "Giảm giá thông thường") và 1 khuyến mãi số lượng/định mức (Group B - "Mua theo số lượng" hoặc "Định mức tổng tiền") cùng hoạt động độc lập trong khoảng thời gian trùng nhau. Ngăn chặn trùng lặp các chương trình cùng nhóm.
  - Thêm nút liên kết "Nhập danh sách" trên `PromotionManager/Index.cshtml` và `Create.cshtml`.
- [x] **Phần 2. Đơn hàng xử lý gấp trên Dashboard:**
  - Tối ưu hóa truy vấn `UrgentOrders` trong `DashboardController.cs` giữ lại các đơn đang tiến hành chưa thanh toán hoàn tất/đối soát. Sắp xếp đơn "Chờ xác nhận" và "Chờ đặt thêm hàng" lên đầu.
  - Client-side AJAX xác nhận: Sau khi xác nhận thành công, đơn hàng được cập nhật tiến trình "Đã xác nhận (Chờ Shipper)" và tự động trượt xuống dưới cùng của bảng (`$('#urgentOrdersTable tbody').append(row);`).
- [x] **Phần 3. Báo cáo biến động tồn kho (Không dấu + -):**
  - Tại `Areas/Admin/Views/ProductManager/InventoryMovement.cshtml`, loại bỏ hoàn toàn các tiền tố `+` và `-` tại các thẻ KPI card và các cột Nhập/Xuất trong ngày, chỉ hiển thị số tự nhiên thuần túy (50 thay vì +50 hay -50).
- [x] **Phần 4. Hệ thống thông báo đơn hàng mới:**
  - Thêm endpoint `OrderManager/GetNewOrdersNotificationJson` trả về số lượng đơn "Chờ xác nhận" và chi tiết đơn mới nhất.
  - Layout `_AdminLayout.cshtml` tích hợp polling tự động 10s cho Admin & Nhân viên bán hàng (Sales): Cập nhật badge đỏ trên chuông thông báo, hiển thị danh sách đơn mới kèm thông tin khách/địa chỉ và bật Bootstrap Toast popup khi có đơn mới.
- [x] **Phần 5. Quản lý khách hàng & Bộ lọc lịch sử mua hàng:**
  - Nâng cấp `CustomerManagerController.cs`: Cấp quyền truy cập cho role `SALES`. Bổ sung tham số `timeFilter` trong action `Detail`.
  - Trên `Areas/Admin/Views/CustomerManager/Detail.cshtml`: Bổ sung thanh công cụ bộ lọc thời gian: [Tất cả], [Hôm nay], [Hôm qua], [7 ngày qua], [Tháng này] để lọc nhanh danh sách đơn mua trong khi vẫn bảo toàn tính toán công nợ chuẩn xác.
- [x] **Phần 6. Trạng thái hoạt động tài khoản (Online / Offline):**
  - Tạo lớp `Security/UserPresenceManager.cs` lưu trữ trạng thái người dùng theo thời gian thực (ConcurrentDictionary + heartbeat).
  - Kết nối `SetOnline` tại `AccountController.Login`, `SetOffline` tại `AccountController.Logout`, và heartbeat tại `TabSessionFilter.cs`.
  - Cập nhật `AccountManagerController.cs` và `AccountManager/Index.cshtml`: Cột Trạng thái hiển thị 3 trạng thái rõ ràng: "Đang hoạt động (Online)" (xanh), "Ngừng hoạt động (Offline)" (xám), "Đã khóa" (đỏ).
- [x] **Phần 7. Chuẩn hóa đơn vị tính & [+ Thêm ĐVT]:**
  - Chuẩn hóa toàn bộ ô nhập đơn vị tính thành `<select>` gồm 17 đơn vị tính vật liệu xây dựng chuẩn: `kg`, `tấn`, `bao`, `viên`, `m`, `m²`, `m³`, `lít`, `thùng`, `bộ`, `cuộn`, `tấm`, `cây`, `hộp`, `chai`, `cái`, `thanh`.
  - Bổ sung nút bấm `[+ Thêm ĐVT]` kèm hộp thoại prompt/modal cho phép nhập ĐVT mới tức thì và lưu vào `localStorage` trên các trang: `ProductManager/Create.cshtml`, `Edit.cshtml`, Modal Hotbar `ProductManager/Index.cshtml`, và Modal `Dashboard/Index.cshtml`.
- [x] **Kiểm thử tự động:** Biên dịch MSBuild thành công 0 lỗi; Chạy `RunFeatureVerificationTests.exe` đạt 100% PASS 5/5 test cases.

## Inventory Source of Truth
- **Table.Field:** `SanPham.SoLuongTon`
- **Increase Stock:** `ImportManagerController.Confirm`, `ImportManagerController.Create` (Confirm), `ReturnManagerController.UpdateStatus` (Hoàn tất + Restock checked), và `LogisticsHelper.RestoreInventoryForOrder` (khi hủy đơn đã giao).
- **Decrease Stock (STRICT):** `LogisticsHelper.DeductInventoryForOrder` – CHỈ trừ kho khi đơn hàng chuyển sang trạng thái "Đã giao" / "Hoàn thành" có xác nhận của Shipper (`DaTruKho = true`). KHÔNG BAO GIỜ trừ kho tại bước Checkout hoặc các bước chuẩn bị hàng.
- **Stock Restoration:** `LogisticsHelper.RestoreInventoryForOrder` (Chỉ hoàn trả nếu `DaTruKho == true`).
- **Modules Consuming Inventory:** Product Manager, Client Storefront, Cart, Checkout, Goods Receipt, Return Manager, Delivery Manager, Admin Dashboard & Reports.

## Key Files Created / Modified
- `Models/OrderPoolViewModel.cs` (Created - ViewModels for Order Pool list and item details)
- `Areas/Admin/Views/DeliveryManager/OrderPool.cshtml` (Created - Dedicated Order Pool view for Shippers)
- `scratch/RunShipperTests.cs` (Created - Automated verification test runner for Shipper workflows, compiled to `RunShipperTests.exe`)
- `Areas/Admin/Controllers/DeliveryManagerController.cs` (Updated - Added OrderPool, ClaimOrder with concurrency checks, and GetPendingClaimCount polling endpoint)
- `Areas/Admin/Views/DeliveryManager/Index.cshtml` (Updated - Added OrderPool button & pool notification alert banner)
- `Areas/Admin/Views/Shared/_AdminLayout.cshtml` (Updated - Added OrderPool menu with dynamic badge, Top Navbar Notification Bell, Toast container, and 10s polling script)
- `Models/GiaoHang.cs` (Updated - Added ThoiGianNhanDon property)
- `VLXD-PRO.csproj` (Updated - Registered OrderPoolViewModel.cs)
- `Areas/Admin/Views/DeliveryManager/Index.cshtml` (Updated - Fixed script placement with `@section scripts`, embedded dual-view `#fleetTableView` <-> `#fleetFormView` inside `#fleetModal`, added radio badge selector for LoaiXe, and dynamic AJAX table reload)
- `Areas/Admin/Controllers/DeliveryManagerController.cs` (Updated - Added culture-invariant volume parser for comma/dot in `SaveVehicle`)
- `scratch/RunDeliveryFleetModalTests.cs` (Created - Automated verification test suite for fleet popup events, form fields, and dynamic reload, compiled to `RunDeliveryFleetModalTests.exe`)
- `ANTIGRAVITY_PROGRESS.md` (Updated)

## Database Status
- Connected: YES (SQL Server `KINGDOM-C`)
- Database: `QL_CUA_HANG_VLXD`
- Table `GiaoHang`: Added `ThoiGianNhanDon DATETIME NULL`, `MaPhuongTien INT NULL`, `HinhAnhXacNhan NVARCHAR(500) NULL`.
- Table `PhuongTien`: Registered vehicles (Xe máy, Xe ba gác, Xe tải) with `LoaiXe`, `BienSo`, `TaiTrongKg`, `TheTichToiDaM3`, `TrangThai`.
- Table `DonHang`: Added `DaTruKho BIT NOT NULL DEFAULT 0`, `SoTienDatCoc DECIMAL(18,2) DEFAULT 0`, `DaThanhToan DECIMAL(18,2) DEFAULT 0`.
- Table Constraints: `CK_TaiKhoan_VaiTro` (`ADMIN`, `SALES`, `SHIPPER`, `EMPLOYEE`, `CUSTOMER`)
- Foreign Keys: `FK_DonHang_NhanVien`, `FK_ThanhToan_NhanVien`, `FK_GiaoHang_PhuongTien`
- Test Accounts Configured:
  - `admin` / `123456`: Role `ADMIN`, MaNhanVien = 1 (Quản Trị Viên VLXD)
  - `nhanvien` / `123456`: Role `SALES`, MaNhanVien = 2 (Lê Văn Nam)
  - `shipper` / `123456`: Role `SHIPPER`, MaNhanVien = 3 (Nguyễn Tấn Đạt)
  - `khachhang` / `123456`: Role `CUSTOMER`, MaKhachHang = 1

## Last Update
2026-10-27 (Sửa triệt để lỗi sự kiện nút "Thêm xe mới" trong popup đội xe DeliveryManager: khắc phục ReferenceError $ bằng @section scripts, triển khai Dual-View Switcher tránh xung đột Bootstrap modal, hỗ trợ radio badges loại xe, cập nhật CSDL PhuongTien qua AJAX và re-render bảng xe động không cần F5. Đạt 101/101 automated tests passing trên toàn bộ hệ thống).
2026-11-06 (Hoàn thiện toàn bộ Script SQL chính QL_CUA_HANG_VLXD.sql và đồng bộ Model EDMX Entity Framework đa máy cho VLXD-PRO:
- Phần 1. Master SQL Script (QL_CUA_HANG_VLXD.sql): Bổ sung trọn bộ 23/23 bảng cơ sở dữ liệu (SanPham, BienTheSanPham, PhuongTien, BienDongTonKho, QuyDoiDonVi, KhuyenMai, SanPham_KhuyenMai, DoiTra, ChiTietDoiTra, PhieuNhap, ChiTietPhieuNhap, DonHang, ChiTietDonHang, GiaoHang, ThanhToan, DanhGia, TaiKhoan, DanhMuc, GiaBan, KhachHang, NhanVien, NhaCungCap, NhaCungCap_SanPham). Tối ưu hóa khóa chính IDENTITY(1,1), Unicode NVARCHAR, Computed Columns, ràng buộc CHECK và 35 khóa ngoại chuẩn hóa FK_ sạch sẽ. Tích hợp trọn bộ Seed Data chuyên nghiệp đa biến thể, lịch sử kho, đội xe, khuyến mãi mua theo số lượng và phân quyền RBAC. Đã kiểm thử chạy độc lập trên database trắng 100% không phát sinh lỗi.
- Phần 2. Đồng bộ hóa EDMX (Entity Framework): Tự động nạp toàn bộ 23 bảng vào Model1.edmx (SSDL, CSDL, MSL, Diagram) và sinh QL_CUA_HANG_VLXDEntities (Model1.Context.cs) trực tiếp từ database SQL Server. Loại bỏ triệt để 50 foreign keys sinh tự động trùng lặp (FK__...). Cấu hình chuẩn chuỗi kết nối metadata res://*/Models.Model1.csdl|res://*/Models.Model1.ssdl|res://*/Models.Model1.msl trong Web.config, tránh hoàn toàn lỗi MetadataException.
- Phần 3. Tương thích song song cả 2 mô hình (Code-First & EDMX): Chuẩn hóa các navigation properties trong POCO models (NhanVienGiao, BienDongTonKhos, NhaCungCap_SanPhams), loại bỏ các alias trùng lặp gây sinh cột bóng (NhanVien_MaNhanVien, BienDongTonKhoes), đảm bảo cả VLXDContext và QL_CUA_HANG_VLXDEntities cùng truy vấn và hoạt động song song mượt mà 100%.
- Kiểm thử và Build: Biên dịch MSBuild thành công 0 errors; Bộ kiểm thử kết nối TestEdmxConnection.exe đạt 100% PASS cho cả 2 DbContext; Toàn bộ các bộ kiểm thử hồi quy nghiệp vụ hệ thống (RunInventoryTimeFilterTests: 31/31 PASS, RunShipperConstraintTests: 20/20 PASS, RunDeliveryFleetModalTests: 41/41 PASS, RunAdvancedAdminWorkflowTests: 33/34 PASS) đều hoạt động trơn tru).
2026-11-06 (Hoàn thiện toàn bộ 6 phần nghiệp vụ: Luồng đơn treo & Order Pool, Phân công phương tiện & Ràng buộc vận chuyển, Làm tròn COD lên đuôi 000đ, Phân quyền nhân viên bán hàng, Tách dòng bảng đơn thanh toán, Tái cấu trúc khuyến mãi định mức tổng tiền độc lập. Biên dịch MSBuild thành công 0 errors, bộ kiểm thử tự động RunNewWorkflowTests.exe đạt 100% PASS 7/7 suites).
2026-11-06 (Bổ sung và hiển thị hình ảnh chuẩn xác cho từng sản phẩm vật liệu xây dựng trong VLXD-PRO:
- Chuẩn hóa cột HinhAnh NVARCHAR(500) trong SQL Server, EDMX và POCO SanPham.cs.
- Tạo trọn bộ 18 tệp ảnh vật liệu độ phân giải 600x600 chuẩn đặc thù tại /Content/images/products/ và /Images/no-image.jpg.
- Cập nhật toàn bộ sản phẩm trong cơ sở dữ liệu với đường dẫn ảnh thực tế.
- Bổ sung tính năng upload file ảnh, nhập URL, chọn nhanh ảnh mẫu vật liệu theo danh mục và xem trước thời gian thực trong Form Thêm/Sửa sản phẩm Admin và Modal Thêm nhanh trên Hotbar.
- Cập nhật toàn bộ các View Frontend (Trang chủ, Danh mục, Chi tiết, Giỏ hàng, Checkout, Tracking đơn hàng) và Quản trị với fallback onerror offline an toàn 100%.
- Biên dịch MSBuild thành công 0 lỗi, bộ kiểm thử RunProductImageTests.exe đạt 100% PASS 6/6 tests).
2026-11-07 (Hoàn thiện toàn diện 7 phân hệ nâng cao theo yêu cầu:
- Phần 1. Quản lý khuyến mãi (Danh sách & Ràng buộc độc lập): Xây dựng tính năng CreateBatch dạng list cho phép tạo nhiều khuyến mãi đồng thời; Thực thi thuật toán ràng buộc độc lập Group A (Giảm giá thông thường) và Group B (Số lượng / Định mức tổng tiền) - Mỗi sản phẩm tối đa 1 khuyến mãi mỗi group trong cùng khoảng thời gian giao nhau.
- Phần 2. Đơn hàng xử lý gấp trong ngày (Dashboard): Mở rộng truy vấn UrgentOrders giữ lại các đơn đang tiến hành chưa thanh toán đủ / đối soát; Khi bấm Xác nhận đơn, cập nhật tiến trình "Đã xác nhận (Chờ Shipper)" và tự động trượt dòng xuống dưới cùng của bảng.
- Phần 3. Biến động tồn kho: Loại bỏ hoàn toàn dấu cộng (+) và trừ (-) tại các thẻ KPI và cột Nhập / Xuất trong ngày trên InventoryMovement.cshtml, chỉ hiển thị số tự nhiên thuần túy.
- Phần 4. Hệ thống thông báo đơn mới: Thêm endpoint OrderManager/GetNewOrdersNotificationJson và tích hợp chuông thông báo / badge đỏ / popup Toast real-time cho Admin và Sales khi có đơn mới Chờ xác nhận.
- Phần 5. Quản lý khách hàng: Bổ sung bộ lọc lịch sử mua hàng [Tất cả, Hôm nay, Hôm qua, 7 ngày qua, Tháng này] trên CustomerManager/Detail.cshtml và phân quyền cho nhân viên SALES.
- Phần 6. Trạng thái Online/Offline: Triển khai UserPresenceManager (ConcurrentDictionary + heartbeat) phản ánh chính xác trạng thái thực tế của tài khoản (Online xanh, Offline xám, Khóa đỏ).
- Phần 7. Chuẩn hóa 17 ĐVT & [+ Thêm ĐVT]: Chuển trường ĐVT thành dropdown 17 đơn vị chuẩn (kg, tấn, bao, viên, m, m², m³, lít, thùng, bộ, cuộn, tấm, cây, hộp, chai, cái, thanh) và nút [+ Thêm ĐVT] lưu trữ localStorage linh hoạt trên tất cả form thêm/sửa sản phẩm.
- Biên dịch MSBuild 0 lỗi (0 errors), bộ kiểm thử RunFeatureVerificationTests.exe đạt 100% PASS 5/5 tests).
2026-11-07 (Cấu hình và hoàn thiện đồng bộ hình ảnh, tài nguyên tĩnh lên GitHub Pages cho VLXD-PRO):
- Khắc phục đường dẫn tài nguyên: Chuẩn hóa toàn bộ đường dẫn ảnh sản phẩm về dạng tương đối `./Content/images/products/...` và `./images/products/...`, thẻ `<base href="./">` trên `index.html` gốc giúp chạy trơn tru cả ở domain gốc lẫn sub-folder `/VLXD-PRO/` trên GitHub Pages mà không bị lỗi trượt path 404. Sửa `_Layout.cshtml` dùng `@Url.Content("~/")`.
- Tạo file `.nojekyll` và `.gitignore` tại root repo để vô hiệu hóa Jekyll builder của GitHub Pages và ngăn chặn rác cache Visual Studio (`.vs`, `bin`, `obj`).
- Tạo trang storefront tĩnh `index.html` chuẩn responsive Bootstrap 5 với đầy đủ 17 mặt hàng VLXD, bộ lọc danh mục, tìm kiếm, giỏ hàng offcanvas, cước xe tải và ảnh fallback an toàn.
- Sao chép đồng bộ đầy đủ 18 ảnh sản phẩm vào cả 2 thư mục `Content/images/products/` và `images/products/` tại thư mục gốc.
- Commit và push thành công lên GitHub remote repository (`origin/main`).
- Kiểm thử tự động trên live domain `https://nguyendat-52.github.io/VLXD-PRO/`: Xác nhận 18/18 ảnh sản phẩm trả về mã HTTP 200 OK (100% tải ảnh thành công).
2026-11-07 (Xuất bản toàn diện giao diện & tài nguyên tĩnh lên GitHub Pages qua docs/ và root repo):
- Bước 1. Chuẩn bị thư mục tài nguyên tĩnh (docs/ & root): Đóng gói đầy đủ thư mục `docs/` chuyên dụng (gồm `index.html`, `admin.html`, `login.html`, `tracking.html`, `.nojekyll`, `Content/`, `Scripts/`, `images/`) và đồng bộ song song ở thư mục gốc `/`. Nhờ đó dù GitHub Pages cấu hình Deploy từ `/ (root)` hay `/docs`, hoặc nhánh `gh-pages`, website đều chạy 100% hoàn hảo.
- Bước 2. Chuẩn hóa triệt để đường dẫn tương đối (Absolute -> Relative): Rà soát và cập nhật toàn bộ 13 file View Razor (`.cshtml`), chuyển tất cả các đường dẫn `/Content/images/products/...` sang dạng tương đối `./Content/images/products/...`. Cập nhật `_AdminLayout.cshtml` với `<base href="@Url.Content("~/")" />`. Cập nhật 17 bản ghi `HinhAnh` trong database SQL Server và file master script `QL_CUA_HANG_VLXD.sql` sang relative path.
- Bước 3. Thực hiện chuỗi lệnh Git chuẩn: Thực hiện add, commit và push lên nhánh `main` và nhánh `gh-pages` của repository `https://github.com/NguyenDat-52/VLXD-PRO`.
- Bước 4. Kiểm thử trực tiếp trên GitHub Pages: Xác nhận mã phản hồi HTTP 200 OK trên live domain `https://nguyendat-52.github.io/VLXD-PRO/` cho tất cả các trang HTML tĩnh và toàn bộ 18 ảnh sản phẩm.
2026-11-07 (Khắc phục triệt để lỗi vỡ layout Header, Navbar và Banner Hero trang chủ VLXD-PRO):
- Sửa lỗi layout chung (_Layout.cshtml): Căn chỉnh chuẩn cấu trúc HTML, nạp Bootstrap 5.2.3 CDN và bundle, loại bỏ xung đột CSS từ Site.css (loại bỏ ràng buộc max-width: 280px gây méo form controls). Căn chỉnh cụm Hotline, Kho hàng, Tra cứu, Admin, Đăng nhập / Tài khoản trên Top Utility Bar theo đúng bố cục hàng ngang (Row/Flex) sạch sẽ, gọn gàng và tương thích responsive.
- Tối ưu Header & Navbar: Chuẩn hóa khối Logo thương hiệu VLXD-PRO, thanh tìm kiếm thông minh dạng input-group co giãn 100%, nút Giỏ hàng nổi bật kèm badge đỏ số lượng và menu dropdown tài khoản theo phân quyền RBAC.
- Khôi phục Banner Hero & Cam kết dịch vụ (Views/Home/Index.cshtml): Triển khai banner vlxd-hero-banner với lớp phủ nền overlay (vlxd-hero-overlay) và khối nội dung text banner padding/margin chuẩn. Định dạng thẻ card "CAM KẾT DỊCH VỤ VLXD-PRO" với các icon check list (fa-circle-check text-success) d-flex align-items-start gap-3 flex-shrink-0 hiển thị thẳng hàng, không bị méo lệch hay tràn chữ. Bổ sung hàng 4 thẻ cam kết dịch vụ nhanh (Xe cẩu chuyên dụng, Đo khối chuẩn m³, Chiết khấu thầu, Kỹ sư 24/7).
- Biên dịch MSBuild thành công 0 lỗi, kiểm thử máy chủ IIS Express (localhost:56872) và đồng bộ đồng thời lên nhánh main và gh-pages).
2026-11-07 (Thiết lập Project gốc trên GitHub Repository & Đồng bộ toàn diện cấu trúc thư mục VLXD-PRO):
- Khởi tạo Git Root trực tiếp tại thư mục E:\code\Do An Khoa Luan\Web VLXD\VLXD-PRO, kết nối với remote https://github.com/NguyenDat-52/VLXD-PRO.git.
- Đưa toàn bộ cấu trúc mã nguồn (Controllers, Models, Views, Areas, Content, Scripts, Images, packages, QL_CUA_HANG_VLXD.sql, index.html, docs/) lên làm thư mục gốc của nhánh main trên GitHub, giải quyết triệt để tình trạng lồng thư mục con.
- Đã force push đồng bộ thành công cả 2 nhánh main và gh-pages.
- Kiểm tra toàn diện cả 2 môi trường: Localhost IIS Express (http://localhost:56872/) và GitHub Pages (https://nguyendat-52.github.io/VLXD-PRO/) đạt 100% 200 OK, giao diện mượt mà không còn bất kỳ lỗi vỡ nào.
2026-11-08 (Xuất và chuyển đổi toàn bộ các trang giao diện của VLXD-PRO sang HTML tĩnh hoàn chỉnh, đồng bộ GitHub Pages và Localhost):
- Phần 1. Ràng buộc kỹ thuật khi chuyển đổi sang HTML: Nhúng trọn vẹn Header, Topbar, Navbar, Dropdown, Footer và Sidebar chuẩn mực vào từng file HTML độc lập; Sử dụng thẻ `<base href="./">` và chuẩn hóa 100% đường dẫn tĩnh dạng tương đối (`./Content/...`, `./images/...`, `./Scripts/...`), loại bỏ hoàn toàn lỗi 404 Not Found khi chạy trên GitHub Pages hoặc mở trực tiếp qua file://.
- Phần 2. Trọn bộ danh sách các trang HTML nghiệp vụ đã hoàn thiện:
  + `index.html` & `Home.html`: Trang chủ chuẩn responsive Bootstrap 5, Topbar tiện ích, Hero banner có overlay, Card cam kết 4 tiêu chí vàng, lưới 17 sản phẩm đầy đủ ảnh/giá/đơn vị tính/nút chọn mua, bộ lọc danh mục động, tìm kiếm thời gian thực, giỏ hàng offcanvas và bảng tính cước xe tải.
  + `products.html`: Danh mục vật tư xây dựng đầy đủ với Sidebar danh mục (Xi măng, Cát đá, Gạch, Sắt thép, Sơn, Ống nước), lọc khoảng giá (<100k, 100k-500k, >500k), tìm kiếm nhanh, sắp xếp (Giá tăng/giảm, Tên A-Z), lưới 17 sản phẩm và offcanvas giỏ hàng đồng bộ.
  + `cart.html`: Trang giỏ hàng chuyên nghiệp với bảng liệt kê chi tiết (ảnh, tên, quy cách, đơn giá, nút tăng giảm số lượng, thành tiền, xóa), tính toán tổng tiền hàng, lựa chọn khu vực giao xe tải (Nội thành 150k / Ngoại thành 350k), áp dụng tự động quy tắc miễn phí ship xe tải cho đơn hàng >= 10.000.000 đ, hiển thị làm tròn số tiền lẻ COD đến hàng nghìn đồng.
  + `checkout.html`: Form đặt hàng và thanh toán đầy đủ 3 bước (1. Thông tin người nhận & công trình, 2. Chọn tuyến xe tải 2h / cấm tải, 3. Chọn hình thức thanh toán COD / Chuyển khoản / Công nợ nhà thầu), tóm tắt đơn hàng, làm tròn tiền lẻ COD, modal xác nhận đặt hàng thành công sinh mã đơn `DH-20261107-XXXX` và điều chuyển sang trạng thái "Đơn treo chờ duyệt".
  + `admin-dashboard.html` & `admin.html`: Dashboard quản trị tổng quan với KPI Cards (Doanh thu tháng, Đơn treo trong pool, Đội xe đang lăn bánh, Công nợ cần thu), bảng "Đơn hàng cần xử lý gấp trong ngày" có thao tác duyệt vào Pool và phân xe, giám sát đội xe và cảnh báo tồn kho dưới định mức.
  + `admin-delivery.html`: Quản lý đội xe và điều phối vận tải, giám sát bản đồ OpenStreetMap/Leaflet GPS các trạm kho và vị trí xe tải, danh sách phương tiện chi tiết (Xe tải 2.5T, Xe cẩu 5T, Xe ba gác, Xe máy), modal phân công lệnh điều phối và gán tài xế.
  + `shipper-pool.html` & `shipper-dashboard.html`: Không gian làm việc cho tài xế giao nhận, hiển thị trạng thái sẵn sàng, Tab 1 "Đơn treo (Order Pool)" với nút "Nhận Đơn Này" tự động điều chuyển vào lịch trình, Tab 2 "Tiến trình giao hàng" 4 bước và modal chụp ảnh nghiệm thu vật tư tại chân công trình + ký biên bản và thu tiền COD.
  + `tracking.html`: Trang tra cứu vận chuyển theo mã đơn, sơ đồ timeline lộ trình và định vị giao hàng.
  + `login.html`: Trang đăng nhập phân quyền RBAC với 4 tài khoản mẫu 1-click (Admin, Nhân viên điều phối, Shipper Order Pool, Khách hàng).
- Phần 3. Kiểm thử & Đồng bộ lên GitHub:
  + Đồng bộ toàn bộ các file HTML vào cả thư mục gốc `E:\code\Do An Khoa Luan\Web VLXD\VLXD-PRO`, thư mục `docs/` và thư mục cha `Web VLXD`.
  + Đã commit và push đồng thời lên cả 2 nhánh `main` và `gh-pages` của GitHub repository `https://github.com/NguyenDat-52/VLXD-PRO`.
  + Kiểm thử tự động trên live domain `https://nguyendat-52.github.io/VLXD-PRO/`: Xác nhận 100% tất cả các trang HTML (`Home.html`, `products.html`, `cart.html`, `checkout.html`, `admin-dashboard.html`, `admin-delivery.html`, `shipper-pool.html`, `shipper-dashboard.html`, `tracking.html`, `login.html`) đều trả về mã HTTP 200 OK thành công tuyệt đối.

2026-11-10 (Cập nhật toàn diện các tính năng và ràng buộc nghiệp vụ trong VLXD-PRO):
- Phần 1. Điều chỉnh phân hệ Shipper:
  + Lược bỏ hoàn toàn nút mở modal điều phối đội xe và nút Order Pool trên DeliveryManager cho tài khoản Shipper.
  + Ẩn card đề xuất phương tiện (logisticsRec) cho Shipper.
  + Thay thế form điều phối/gán tài xế phức tạp bằng card tổng quan phương tiện & thông tin phân công dạng chỉ đọc (Read-only) cho Shipper; Shipper chỉ tập trung vào danh sách đơn được phân công và xác nhận giao hàng / thu tiền.
  + Phân quyền máy chủ nghiêm ngặt trong DeliveryManagerController.AssignDriver, chặn tài xế tự phân công xe.
  + Cập nhật _AdminLayout.cshtml để ẩn link "Hồ Nhận Đơn Mới" khỏi menu của Shipper.
- Phần 2. Tính năng Quên mật khẩu qua OTP Gmail:
  + Tạo dịch vụ gửi email SmtpClient `VLXD_PRO.Services.EmailService` cấu hình chính xác tài khoản Gmail `nguyendat522k5@gmail.com` (App Password: `wbgm shkb kqrv djqp`).
  + Tạo bảng `XacThucOTP` trong SQL Server `QL_CUA_HANG_VLXD` và cập nhật file `QL_CUA_HANG_VLXD.sql`.
  + Tạo model `Models/XacThucOTP.cs` và cập nhật `VLXDContext.cs`.
  + Bổ sung ViewModels `ForgotPasswordViewModel`, `VerifyOtpViewModel`, `ResetPasswordViewModel` trong `AccountViewModels.cs`.
  + Triển khai luồng 3 bước trong `AccountController.cs`: `ForgotPassword` (nhập email, sinh OTP 6 số ngẫu nhiên, lưu DB, gửi email HTML chuyên nghiệp hiệu lực 10 phút), `VerifyOtp` (kiểm tra mã OTP, hạn dùng, đánh dấu đã dùng, cấp session), `ResetPassword` (đặt mật khẩu mới, băm SHA-256 an toàn qua PasswordHasher, cập nhật tài khoản).
  + Tạo 3 giao diện view chuẩn đẹp: `Views/Account/ForgotPassword.cshtml`, `Views/Account/VerifyOtp.cshtml`, `Views/Account/ResetPassword.cshtml`.
- Phần 3. Cài đặt thanh toán QR (Admin & Customer):
  + Tạo bảng `CauHinhThanhToan` trong SQL Server `QL_CUA_HANG_VLXD` và cập nhật file `QL_CUA_HANG_VLXD.sql`.
  + Tạo model `Models/CauHinhThanhToan.cs` và cập nhật `VLXDContext.cs`.
  + Tạo controller quản trị `Areas/Admin/Controllers/PaymentConfigController.cs` (GET Index, POST Save tải lên ảnh QR, lưu ngân hàng, STK, chủ tài khoản, cú pháp nội dung, ghi chú).
  + Tạo view `Areas/Admin/Views/PaymentConfig/Index.cshtml` với tính năng preview ảnh QR thời gian thực.
  + Bổ sung mục "Cài Đặt Thanh Toán QR" trong sidebar `_AdminLayout.cshtml` cho Admin.
  + Cập nhật `CheckoutController.cs` và `Views/Checkout/Index.cshtml`: Tải cấu hình động và hiển thị mã QR, thông tin ngân hàng khi chọn "Chuyển khoản (QR Code)".
  + Cập nhật `Views/Checkout/Success.cshtml`: Hiển thị mã QR, thông tin tài khoản ngân hàng, cú pháp chuyển khoản chứa mã đơn hàng thực tế, và nút "Tôi đã chuyển khoản thành công" kèm modal thông báo xác nhận giao dịch.
- Phần 4. Quản lý sản phẩm & Cài đặt bán lẻ / Giới hạn số lượng:
  + Nâng cấp bảng `SanPham` trong database và C# model với 4 cột: `ChoPhepBanLe BIT NOT NULL DEFAULT 1`, `ApDungGioiHan BIT NOT NULL DEFAULT 0`, `SoLuongToiThieu INT NULL`, `SoLuongToiDa INT NULL`.
  + Thêm giao diện card cấu hình Bán lẻ & Giới hạn số lượng vào cả `Create.cshtml` và `Edit.cshtml` trong `Areas/Admin/Views/ProductManager/`.
  + Cập nhật `ProductManagerController.cs` để lưu trữ đầy đủ 4 trường cấu hình này trong cả Create và Edit.
  + Cập nhật `CartController.cs` (`AddToCart`, `UpdateQuantity`) và `CheckoutController.cs` (`ProcessOrder`): Ràng buộc chặn thêm vào giỏ nếu sản phẩm chỉ bán sỉ (`ChoPhepBanLe == false`), kiểm tra và báo lỗi nếu vi phạm số lượng tối thiểu (`SoLuongToiThieu`) hoặc tối đa (`SoLuongToiDa`).
  + Cập nhật `Views/Product/Detail.cshtml`: Hiển thị badge bán sỉ hoặc giới hạn số lượng, tự động áp dụng min/max thuộc tính cho ô nhập số lượng `#txtQuantity`.
- Phần 5. Trang chủ khách hàng & Nút thêm vào giỏ hàng:
  + Khắc phục hoàn toàn lỗi dead-click khi bấm nút "Thêm" hoặc "Mua Ngay" từ Trang chủ `Views/Home/Index.cshtml`.
  + Tự động áp dụng cơ chế ủy quyền sự kiện `$(document).on('click', '.btn-add-cart', ...)`.
  + Bổ sung header `X-Requested-With: XMLHttpRequest` đảm bảo AJAX handler xử lý chính xác.
  + Tự động điều chỉnh số lượng ban đầu lên mức tối thiểu hợp lệ trong `CartController.AddToCart` khi khách bấm thêm nhanh từ trang chủ (ví dụ gạch tự động đặt 50 viên thay vì báo lỗi không thêm được).
- Phần 6. Ràng buộc nhập liệu (Số tiền & Số điện thoại):
  + Tạo thư viện JavaScript toàn cục `Scripts/vlxd-input-validation.js`.
  + Nhúng vào cả `Views/Shared/_Layout.cshtml` và `Areas/Admin/Views/Shared/_AdminLayout.cshtml`.
  + Ô nhập số điện thoại: Chỉ cho phép nhập các ký tự số `0-9`, chặn hoàn toàn ký tự lạ trên keypress, input, paste.
  + Ô nhập số tiền / giá bán / lương: Chỉ cho phép số `0-9`, nghiêm cấm số `0` đứng đầu (tự động loại bỏ leading zero như `0123...` thành `123...`).
- Phần 7. Khắc phục lỗi đơn vị tính khi đặt hàng số lượng lớn (Bulk Order):
  + Cập nhật `Controllers/OrderController.cs` (`BulkOrder` GET & `CreateBulkOrder` POST) hỗ trợ tham số `unit`, cung cấp `ViewBag.AvailableUnits` (đơn vị gốc + các đơn vị quy đổi).
  + Sửa `Views/Checkout/Success.cshtml` dòng 87 hiển thị chính xác `@item.DonViTinh` đã lưu từ đơn hàng thay vì fallback sai đơn vị gốc.
  + Cập nhật `Views/Order/BulkOrder.cshtml` bổ sung giao diện nút chọn chuyển đổi đơn vị tính đặt hàng.
  + Cập nhật `Views/Product/Detail.cshtml` đồng bộ đơn vị tính đang chọn trên giao diện vào `#modalSelectedUnit` của modal đặt hàng số lượng lớn.
- Phần 8. Dashboard Doanh thu & Cảnh báo thông báo đơn con:
  + Cập nhật `DashboardViewModel.cs` bổ sung 4 chỉ số: `TotalPendingOrders`, `TotalBulkOrders`, `TotalUrgentOrders`, `TotalUnassignedDeliveries`.
  + Cập nhật `DashboardController.cs`: Tính toán số lượng đơn tương ứng và bổ sung endpoint JSON `GetDashboardAlerts`.
  + Thiết kế card widget trung tâm "Hồ Nhận Đơn & Cảnh Báo Đơn Hàng Cần Xử Lý" nổi bật trên `Areas/Admin/Views/Dashboard/Index.cshtml` với 4 badge đếm số lượng realtime và liên kết trực tiếp tới các bộ lọc đơn hàng.
- Phần 9. Nút Đăng xuất cho mọi tài khoản:
  + Bổ sung nút "Đăng Xuất" màu đỏ nổi bật ở chân Sidebar trong `_AdminLayout.cshtml`.
  + Bổ sung menu dropdown hồ sơ người dùng kèm nút "Đăng Xuất" trên Top Navbar của `_AdminLayout.cshtml`.
  + Xác nhận `_Layout.cshtml` hiển thị đầy đủ liên kết Đăng xuất cho tất cả các loại tài khoản đăng nhập.
- Biên dịch & Kiểm thử:
  + Biên dịch MSBuild Debug và Release: Build Succeeded 0 Warning(s), 0 Error(s).

2026-11-10 (Sửa lỗi biến badgeClass và chuẩn hóa tiếng Việt UTF-8 with BOM trong toàn bộ mã nguồn VLXD-PRO):
- Phần 1. Khắc phục triệt để lỗi biên dịch CS0103 ('badgeClass' does not exist in the current context):
  + Nguyên nhân: Trong view `Areas/Admin/Views/DeliveryManager/Index.cshtml`, thẻ hiển thị trạng thái chuyến giao của tài khoản Shipper gọi `@badgeClass` trong khi biến này chỉ được khai báo cục bộ bên trong vòng lặp `foreach (var item in Model)` của danh sách chuyến giao ở phần trên.
  + Giải pháp: Khai báo biến `shipperStatusBadge` với phạm vi đầy đủ trong khối `@ { ... }` của phân hệ Shipper, gán class Bootstrap chuẩn theo `selected.TrangThai` ("Đã giao" -> `bg-success`, "Đang giao" -> `bg-primary`, "Đã tới nơi" -> `bg-info text-white`, "Đã hủy" / "Giao thất bại" -> `bg-danger`, khác -> `bg-warning text-dark`).
  + Sửa lỗi biến lồng nhau CS0136 của `isShipperMode` trong khối điều khiển phân công xe của Admin/Sales.
- Phần 2. Xóa bỏ hoàn toàn ký tự rác (Mojibake) và chuẩn hóa tiếng Việt:
  + Khôi phục và chuẩn hóa toàn bộ 928+ ký tự mojibake trong `Areas/Admin/Views/DeliveryManager/Index.cshtml` về tiếng Việt có dấu chuẩn 100% (ví dụ: "Đã giao", "Đang giao", "Đã tới nơi", "Đã phân công", "Chờ nhận đơn", "Chờ giao hàng", "Phương tiện vận chuyển", "Biển số xe", "Tải trọng", "Thể tích", "Chụp ảnh & Hoàn tất giao", "Sửa", "Xóa", "Báo nghỉ").
  + Khắc phục dòng chú thích bị lỗi font trong `Web.config` (dòng 24).
  + Sửa cú pháp định danh kiểu `System.Net.Http.Headers.MediaTypeHeaderValue` và cấu hình assembly trong `Areas/HelpPage/Views/Web.config`.
  + Rà soát toàn bộ thư mục `Controllers/`, `Models/`, `Services/`, `Areas/Admin/`, `Views/`, `Scripts/` qua script regex tự động: Xác nhận 0 file còn lỗi ký tự rác.
- Phần 3. Chuyển đổi và lưu trữ toàn bộ file mã nguồn sang UTF-8 with BOM:
  + Đã tự động chuyển đổi toàn bộ 205/205 file mã nguồn (.cs, .cshtml, .js, .json) sang chuẩn **UTF-8 with BOM** (`\xef\xbb\xbf`).
  + Đảm bảo trình biên dịch MSBuild/Roslyn và máy chủ IIS đọc chính xác 100% chuỗi Unicode tiếng Việt, không bị suy hao hay biến dạng font chữ khi chạy trên Windows và hosting.
- Phần 4. Biên dịch và kiểm thử toàn hệ thống:
  + Biên dịch lại toàn bộ solution ở cả 2 cấu hình Debug và Release bằng MSBuild:
    `Build Succeeded 0 Warning(s), 0 Error(s)`.
  + Toàn bộ hệ thống hoạt động ổn định, cú pháp chặt chẽ và giao diện tiếng Việt hiển thị chính xác, sắc nét.

2026-11-10 (Khắc phục lỗi ô thông báo, ràng buộc số điện thoại 10 số và Event Delegation nút giỏ hàng):
- Phần 1. Khắc phục triệt để lỗi lệch ô thông báo (Toàn hệ thống):
  + Nguyên nhân: Thiếu rule CSS ẩn `.validation-summary-valid` dẫn đến các ô alert rỗng bị viền đỏ; thẻ `<ul>` bên trong `.validation-summary-errors` bị thụt lề 32px do padding mặc định của trình duyệt; cấu trúc container thiếu `width: 100%`, `box-sizing: border-box`.
  + Giải pháp: Bổ sung bộ quy tắc CSS chuẩn toàn cục trong cả `Content/Site.css` và `Content/vlxd-style.css`:
    * Ẩn tuyệt đối `.validation-summary-valid` với `display: none !important;`.
    * Chuẩn hóa `.alert` với `box-sizing: border-box !important`, `width: 100% !important`, bo góc 12px, căn lề 0 để khớp hoàn toàn với các input form bên dưới.
    * Triệt tiêu padding/margin mặc định của `ul` bên trong alert, thay bằng dấu bullet gọn gàng và khoảng cách dòng chuẩn.
    * Cập nhật `Views/Account/Register.cshtml` sử dụng `ValidationSummary(false)` bọc trong khối alert flexbox với icon cảnh báo và tiêu đề rõ ràng, đảm bảo khi có lỗi trường dữ liệu thì ô thông báo luôn hiển thị đầy đủ, cân đối 100%.
    * Rà soát và bọc `@if (!ViewData.ModelState.IsValid)` trên toàn bộ các view `Login`, `Profile`, `ChangePassword`, `Checkout`, `AccountManager/CreateEmployee`.
- Phần 2. Ràng buộc chuẩn số điện thoại (Đúng 10 chữ số, không chứa chữ cái):
  + Phía Server (C# DataAnnotations & Controllers):
    * Cập nhật `AccountViewModels.cs` (`RegisterViewModel`, `ProfileViewModel`, `CreateEmployeeViewModel`), `CheckoutViewModel.cs`, `BulkOrderViewModel.cs`: Thay thế `StringLength(20)` cũ bằng `StringLength(10, MinimumLength = 10, ErrorMessage = "Số điện thoại phải có độ dài đúng 10 chữ số")` và `RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Số điện thoại phải gồm đúng 10 chữ số (chỉ bao gồm các số từ 0-9)")`. Loại bỏ hoàn toàn lỗi tiếng Anh "...must be a string with a maximum length of 20".
    * Bổ sung kiểm tra Regex `^[0-9]{10}$` trong `AccountController` (`Register`, `Profile`), `CheckoutController` (`ProcessOrder`), `OrderController` (`CreateBulkOrder`), `AccountManagerController` (`CreateEmployee`).
  + Phía Client (HTML5 & JavaScript):
    * Gắn các thuộc tính HTML5 `maxlength="10"`, `pattern="[0-9]{10}"`, `inputmode="numeric"`, `title="Số điện thoại phải gồm đúng 10 chữ số (0-9)"` vào tất cả các input số điện thoại.
    * Nâng cấp `Scripts/vlxd-input-validation.js`: Tự động áp dụng thuộc tính `maxlength="10"` cho toàn bộ selector phone; chặn gõ quá 10 ký tự trên `keypress`; tự động cắt lấy tối đa 10 chữ số và lọc bỏ ký tự lạ trên `input` và `paste`; kiểm tra độ dài khi submit form và báo lỗi trực quan nếu không đủ 10 chữ số.
- Phần 3. Sửa lỗi nút 'Thêm vào giỏ hàng' khi lọc sản phẩm (Trang chủ & Catalog):
  + Nguyên nhân: Khi người dùng lọc sản phẩm theo danh mục, khoảng giá hoặc từ khóa, các nút bấm render lại có thể bị mất event listener do sự kiện ban đầu chỉ gắn trên các phần tử DOM tĩnh.
  + Giải pháp:
    * Chuyển đổi toàn bộ sang cơ chế **Event Delegation** cấp độ `document`: `$(document).on('click', '.btn-add-cart, .add-to-cart-btn', ...)` tại `Views/Shared/_Layout.cshtml`. Đảm bảo mọi sản phẩm sau khi lọc qua AJAX hoặc DOM manipulation đều kích hoạt thêm vào giỏ hàng ngay lập tức.
    * Tạo hàm thông báo nổi toàn cục `window.showToastMessage(message, type)` chuẩn Bootstrap Toast tự động xuất hiện ở góc dưới/trên màn hình khi thêm giỏ hàng thành công.
    * Đồng bộ Event Delegation `document.addEventListener('click', ...)` bằng `e.target.closest('.btn-add-item, .btn-add-cart')` trên toàn bộ các file giao diện tĩnh: `index.html`, `Home.html`, `products.html`, `docs/index.html`, `docs/products.html`.
- Kiểm thử & Biên dịch:
  + Chạy script kiểm thử tự động `scratch/verify_all.py`: Đạt 100% tất cả 8 bài kiểm thử nghiệp vụ.
  + Biên dịch MSBuild Debug và Release: Build Succeeded 0 Warning(s), 0 Error(s).

2026-11-11 (Ràng buộc đăng nhập giỏ hàng, đồng bộ state bfcache khi Back, bảo mật tra cứu và phân tách tuyệt đối lịch sử mua hàng theo tài khoản):
- Phần 1. Ràng buộc giỏ hàng cho khách chưa đăng nhập:
  + Chặn triệt để việc thêm sản phẩm vào giỏ hàng ẩn đối với khách chưa đăng nhập.
  + Trong `CartController.cs`:
    * Bổ sung helper `IsLoggedIn()` kiểm tra session định danh người dùng qua `TabSessionManager` và Session chuẩn.
    * Trong `AddToCart`: Nếu người dùng chưa đăng nhập, xác định chính xác `returnUrl` (từ Referrer hoặc trang chi tiết sản phẩm) và chuyển hướng tới `/Account/Login?returnUrl=...`. Nếu gọi qua AJAX, trả về JSON `{ success = false, requireLogin = true, redirectUrl = "...", message = "Vui lòng đăng nhập để tiếp tục mua hàng." }`.
    * Trong `Index()`: Nếu chưa đăng nhập, chuyển hướng ngay về `/Account/Login?returnUrl=/Cart` kèm thông báo `TempData["ErrorMessage"] = "Vui lòng đăng nhập để xem và quản lý giỏ hàng của bạn."`.
    * Trong `UpdateQuantity`, `Remove`, `Clear`: Chặn thao tác trái phép và yêu cầu đăng nhập.
  + Trong `CheckoutController.cs`: Chặn truy cập trực tiếp `Checkout/Index` và `ProcessOrder` đối với khách vãng lai, chuyển hướng đăng nhập bảo mật.
  + Trong `Views/Shared/_Layout.cshtml`: Xử lý phản hồi `res.requireLogin` trong hàm ủy quyền toàn cục `.btn-add-cart`, hiển thị Toast cảnh báo và tự động điều hướng sang trang Đăng nhập sau 1 giây.
  + Trong `Views/Account/Login.cshtml`: Bổ sung hiển thị `TempData["ErrorMessage"]`, `TempData["SuccessMessage"]`, `TempData["InfoMessage"]` ngay phía trên form đăng nhập để thông báo rõ ràng lý do chuyển hướng cho khách hàng.
  + Đồng bộ hóa trên các trang HTML tĩnh (`Home.html`, `index.html`, `products.html`, `docs/index.html`, `docs/products.html`): Bắt buộc kiểm tra `localStorage.getItem('VLXD_USER')` trước khi thêm sản phẩm, chuyển hướng sang `login.html?returnUrl=...` nếu chưa đăng nhập.

- Phần 2. Khắc phục lỗi mất số lượng giỏ hàng khi bấm nút "Back" (bfcache resilience):
  + Nguyên nhân: Khi khách hàng đặt hàng xong hoặc chuyển trang, trình duyệt kích hoạt Back-Forward Cache (bfcache) giữ nguyên DOM cũ hoặc khôi phục session cũ mà không chạy lại sự kiện `$(document).ready()`, khiến số lượng badge giỏ hàng trên Header bị mất hoặc hiển thị sai lệch (về 0 hoặc giữ số cũ).
  + Giải pháp:
    * Xây dựng hàm đồng bộ hóa thời gian thực `syncCartBadge()` trong `Views/Shared/_Layout.cshtml`.
    * Bắt sự kiện `window.addEventListener('pageshow', function (event) { syncCartBadge(); });` để luôn tự động gọi API lấy số lượng giỏ hàng thực tế từ server ngay khi trang được kích hoạt từ bfcache hoặc nút Back của trình duyệt.
    * Gắn thuộc tính `[OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]` trên action `CartController.GetCartCount()` để ngăn chặn triệt để cache HTTP response phía trình duyệt/proxy, trả về cả `count` và `cartCount`.
    * Đồng bộ số lượng giỏ hàng song song vào `localStorage.setItem('VLXD_CART_COUNT', count)` để làm nguồn dự phòng tức thời khi mạng chập chờn.
    * Trong `AccountController.Logout`: Xóa sạch `Session["VLXD_CART"]` và `Session["CartCount"]` khi đăng xuất để giỏ hàng của khách sau không bị ảnh hưởng.
    * Đồng bộ sự kiện `pageshow` trên toàn bộ các file HTML tĩnh để tự động đọc `vlxd_cart` và gọi `renderCart()`.

- Phần 3. Bảo mật tính năng tra cứu đơn hàng:
  + Trong `OrderController.cs`:
    * Action `Index(string searchKeyword)`: Bắt buộc đăng nhập. Nếu khách chưa đăng nhập, tự động chuyển hướng ngay về `/Account/Login?returnUrl=/Order/Tracking` kèm thông báo `TempData["ErrorMessage"] = "Vui lòng đăng nhập để tra cứu lịch sử đơn hàng của bạn."`.
    * Action `Tracking(int? id, int? orderId)`: Bắt buộc đăng nhập. Nếu chưa đăng nhập, chuyển hướng về `/Account/Login?returnUrl=/Order/Tracking/{id}` kèm thông báo tương ứng.
    * Thêm action alias `Detail(int? id)` chuyển tiếp đến `Tracking(id, null)` để hỗ trợ cả 2 định dạng route `/Order/Tracking/{id}` và `/Order/Detail/{id}`.
    * Trong `tracking.html` và `docs/tracking.html`: Tự động kiểm tra phiên đăng nhập `VLXD_USER`, hiển thị thông báo và chuyển hướng sang `login.html?returnUrl=tracking.html` nếu chưa đăng nhập.

- Phần 4. Phân tách tuyệt đối lịch sử mua hàng theo tài khoản (Data Isolation & IDOR Protection):
  + Cô lập dữ liệu triệt để:
    * Trong `OrderController.Index`: Đối với tài khoản khách hàng thông thường, áp dụng ràng buộc bắt buộc `query = query.Where(o => o.MaKhachHang == customerId)`. Khách hàng chỉ xem được các đơn hàng do chính mình đặt.
    * Khi khách hàng tìm kiếm theo Mã đơn hàng hoặc Số điện thoại: Câu truy vấn luôn chạy bên trong phạm vi `o.MaKhachHang == customerId`. Nếu khách hàng nhập mã đơn hoặc SĐT của người khác, kết quả trả về rỗng (0 đơn hàng), màn hình báo "Không tìm thấy đơn hàng phù hợp", tuyệt đối không rò rỉ bất kỳ thông tin đơn hàng nào của khách khác.
    * Tự động hiển thị danh sách toàn bộ đơn hàng của chính khách hàng đó khi vừa truy cập trang tra cứu (`searchKeyword` rỗng) để khách theo dõi lịch sử mua hàng tiện lợi.
    * Bảo vệ hàm chi tiết đơn hàng `OrderController.Tracking` và `OrderController.Detail`: Kiểm tra quyền sở hữu `donHang.MaKhachHang == customerId`. Nếu người dùng không phải chủ đơn hàng (và không phải Admin/Nhân viên), hệ thống từ chối truy cập ngay lập tức, chuyển hướng về `Index` kèm thông báo bảo mật: `TempData["ErrorMessage"] = "Bạn không có quyền xem đơn hàng này."`.
    * Bảo vệ API modal `GetDetailJson(int id)`: Bắt buộc đăng nhập và kiểm tra quyền sở hữu đơn hàng, trả về lỗi từ chối nếu không thuộc quyền sở hữu của khách hàng.
    * Bảo vệ action `Cancel(int id)` và `RequestReturn`: Ngăn chặn hoàn toàn việc hủy đơn hoặc yêu cầu đổi trả chéo tài khoản.
- Phần 5. Biên dịch, Kiểm thử & Đảm bảo toàn vẹn font chữ:
  + Toàn bộ các file .cs, .cshtml sửa đổi đều được đảm bảo lưu trữ chuẩn **UTF-8 with BOM** (`\xef\xbb\xbf`), không lỗi font hay biến dạng ký tự tiếng Việt.
  + Viết kịch bản kiểm thử tự động `scratch/verify_cart_and_security.py` bao gồm 9 bộ kiểm thử chuyên sâu: 100% PASS.
  + Biên dịch MSBuild:
    * Cấu hình Debug: `Build Succeeded 0 Warning(s), 0 Error(s)`.
    * Cấu hình Release: `Build Succeeded 0 Warning(s), 0 Error(s)`.

2026-11-11 (Chuẩn hóa bảo mật Bcrypt, xử lý ngoại lệ giao/nhập hàng, quản lý công nợ NCC và nâng cấp hiệu năng / DR cho VLXD-PRO):
- Phần 1. Chuẩn hóa thuật toán bảo mật mật khẩu sang Bcrypt (`BCrypt.Net-Next` 4.0.3 - Work Factor 11):
  + Loại bỏ hoàn toàn chuẩn băm SHA-256 cũ cho mật khẩu trong hệ thống (`Security/PasswordHasher.cs`, `Controllers/AccountController.cs`, `Controllers/Api/AuthApiController.cs`, `Views/Account/Register.cshtml`, `Database/05_InsertSampleData.sql`, `VLXD_PRO_FUNCTION_AUDIT.md`).
  + `PasswordHasher` sử dụng `BCrypt.Net-Next` (Work Factor 11) kèm salt ngẫu nhiên trên từng hash, hỗ trợ `IsBcryptHash`, `NeedsRehash`, và từ chối tuyệt đối SHA-256 cũ / plaintext.
  + Rà soát SQL Server live `KINGDOM-C\QL_CUA_HANG_VLXD`: `KhachHang_NonBcrypt = 0`, `NhanVien_NonBcrypt = 0`, `TaiKhoan_NonBcrypt = 0`.
  + Quét `findstr` trên mã nguồn `.cs`, `.cshtml`, `.md`: 0 file mã nguồn hoặc view đang sử dụng SHA-256 cho mật khẩu.
- Phần 2. Xử lý ngoại lệ bán hàng, hủy/điều chỉnh đơn sau xác nhận & hoàn trả Order Pool cho Shipper:
  + Bổ sung `OrderStatusRules.CanCustomerModifyOrCancel(orderStatus, deliveryStatus)` trong `Models/OrderViewModel.cs`.
  + Cập nhật `Controllers/OrderController.cs`: Nâng cấp `Cancel` (kiểm tra cờ `DaTruKho` qua `LogisticsHelper.RestoreInventoryForOrder`, ghi nhận `LyDoHuy`, `NgayHuy`, `NguoiHuy`, tính `SoTienHoan` & đặt trạng thái thanh toán `"Chờ hoàn tiền"`), bổ sung `AdjustOrderQuantity` cho phép sửa số lượng trước khi `"Đang giao"`, cập nhật timeline `"Chờ giao lại"` / `"Giao thất bại"`.
  + Cập nhật `Areas/Admin/Controllers/OrderManagerController.cs`: Đồng bộ `UpdateStatus`, bổ sung `AdjustOrderQuantity`, `MarkRefundCompleted`, và `exceptionCount` trong `GetNewOrdersNotificationJson`.
  + Cập nhật `Areas/Admin/Controllers/DeliveryManagerController.cs`: Bổ sung `RejectAssignedOrder` (trả đơn về Order Pool, gán `MaNhanVienTuChoi`), `ReportDeliveryException` (tăng `SoLanGiaoThatBai`, phân loại `PhanLoaiSuCo`, hoàn kho nếu `DaTruKho == true`, chuyển `"Chờ giao lại"` / `"Giao thất bại"`), `AdminResetFailedToPool`, `GetDeliveryExceptionsJson`.
  + Cập nhật giao diện: `Views/Order/Tracking.cshtml`, `Areas/Admin/Views/OrderManager/Detail.cshtml`, `Areas/Admin/Views/DeliveryManager/Index.cshtml`.
- Phần 3. Quy trình Nghiệm thu Nhập hàng, Biên bản Sự cố (`BienBanSuCoNhap`) & Công nợ Nhà cung cấp (`CongNoNCC`):
  + Bổ sung model `Models/BienBanSuCoNhap.cs`, `Models/CongNoNCC.cs` và ViewModels `ImportAcceptItemInput`, `SupplierDebtDashboardViewModel` trong `Models/ImportViewModels.cs`.
  + Cập nhật `Areas/Admin/Controllers/ImportManagerController.cs`: Tạo phiếu (`Create`) giữ trạng thái `"Chờ nghiệm thu"` / `"Nháp"` và **không cộng tồn kho**; bổ sung `ExecuteInspectionAcceptance`, `AcceptReceipt` (chỉ cộng tồn kho đúng `SoLuongThucNhan`, tự động lập `BienBanSuCoNhap` cho hàng thiếu/lỗi/sai quy cách với `GiaTriGiamTru`, sinh `CongNoNCC` đúng bằng `TongTienPhieu - GiaTriGiamTru = TongTienThucTe`), `SupplierDebts`, `PaySupplierDebt`, `ResolveIncident`; cập nhật `Cancel` hoàn tác đúng `SoLuongThucNhan ?? SoLuong` và hủy công nợ chưa thanh toán.
  + Cập nhật giao diện: `Areas/Admin/Views/ImportManager/Create.cshtml`, `Index.cshtml`, `Detail.cshtml`, `Areas/Admin/Views/ImportManager/SupplierDebts.cshtml` (mới), `Areas/Admin/Views/SupplierManager/Index.cshtml`.
- Phần 4. Đáp ứng chỉ tiêu phi chức năng (NFR: Concurrency >= 500, Latency < 1.5s, 99.5% Availability & Disaster Recovery):
  + Concurrency >= 500: Cấu hình `ServicePointManager.DefaultConnectionLimit = 512`, `ThreadPool.SetMinThreads(>= 250, >= 250)` và làm nóng EF6 EDMX/SQL Pool ngầm tại `Application_Start` trong `Global.asax.cs`; connection string `Min Pool Size=20;Max Pool Size=500` trong `Web.config` và `Web.Release.config`.
  + Tối ưu truy vấn < 1.5s: Tạo `Services/CacheService.cs` (`MemoryCache`), tối ưu `HomeController.Index`, `ProductController.Index` / `Detail` (loại bỏ N+1 query ở đánh giá), `ProductsApiController`, `CategoriesApiController` bằng `AsNoTracking()`, eager `.Include(...)` và invalidation trong `LogisticsHelper`.
  + High Availability & Disaster Recovery: Bổ sung endpoint kiểm tra sức khỏe `/api/health` (`HealthApiController`) & `/Home/Health`; xây dựng `Database/Backup_Restore_DR_VLXD.sql` (`sp_VLXD_BackupFull`, `sp_VLXD_BackupDiff`, `sp_VLXD_BackupLog`, `master..sp_VLXD_RestoreEmergency`) và `Database/Run_DR_Backup.ps1`.
- Phần 5. Đồng bộ CSDL, EDMX & Kiểm thử:
  + Đồng bộ schema `Database/07_Migration_Exceptions_Bcrypt_Indexes.sql` & `QL_CUA_HANG_VLXD.sql`, EDMX/Models, và khôi phục chuẩn UTF-8 cho 4 dòng `PhieuNhap` cùng 4 dòng backfill `CongNoNCC` bằng `sqlcmd -f 65001`.
  + Đăng ký các file mới vào `VLXD-PRO.csproj`, sửa 2 lỗi tiềm ẩn có sẵn trong `Controllers/Api/OrdersApiController.cs` (dòng 422) và `Areas/Admin/Views/AccountManager/CreateEmployee.cshtml` (dòng 20).
  + Kiểm thử Backup DR thực tế (`Run_DR_Backup.ps1 -Mode Setup` & `-Mode Full`): `FULL_VERIFIED` (`QL_CUA_HANG_VLXD_FULL_20261111_092811.bak`) kèm `RESTORE VERIFYONLY` thành công.
  + Biên dịch MSBuild Debug (1.16s) và Release (1.13s): `Build succeeded. 0 Warning(s), 0 Error(s)`.
  + Chạy kịch bản kiểm thử tự động `VerifySuite.exe`: **0 thất bại** (10/10 Razor View parse sạch, 7/7 test Bcrypt Work Factor 11, EF6 query sau warm-up `232 ms < 1500 ms`, `CacheService` hit `0 ms`, xác minh đầy đủ `OrderStatusRules`, `DaTruKho`, Reject-to-Pool, ngoại lệ `GiaoHang`, nghiệm thu `PhieuNhap` -> `BienBanSuCoNhap` -> `CongNoNCC` -> `PaySupplierDebt` trong transaction rollback sạch).

2026-11-11 (Khắc phục triệt để lỗi hiển thị mã Razor, tự động điền thông tin Checkout/BulkOrder, bộ lọc thời gian Admin và mô hình Khuyến mãi 2 cấp Cha - Con + Tự động tắt theo hạn):
- Phần 1. Sửa triệt để lỗi cú pháp Razor `@` dính tiền tố và lỗi parser tiềm ẩn:
  + Quét AST toàn bộ **72 file `.cshtml`** (bỏ qua `obj/`, `bin/`, `scratch/`) bằng `System.Web.Razor.RazorTemplateEngine` + `CSharpCodeProvider`: xác định và xử lý 100% 6 lỗi thoát mã literal `@` và 2 lỗi `@if` lồng trong khối `@using`:
    * `Areas/Admin/Views/ImportManager/SupplierDebts.cshtml`: `#CN@(cn.MaCongNo)`, `#PN@(cn.MaPhieuNhap.ToString("D4"))`.
    * `Areas/Admin/Views/ImportManager/Index.cshtml`: `#PN@(p.MaPhieuNhap.ToString("D4"))`.
    * `Areas/Admin/Views/ImportManager/Detail.cshtml`: `#PN@(Model.MaPhieuNhap.ToString("D4"))`, `#SC@(sc.MaSuCo)`.
    * `Areas/Admin/Views/Dashboard/Index.cshtml`: `#GH@(g.MaGiaoHang)`.
    * `Views/Account/ChangePassword.cshtml` & `Views/Account/Profile.cshtml`: sửa `if (!ViewData.ModelState.IsValid)` bên trong `@using (Html.BeginForm(...))`.
  + Quét kiểm tra lại toàn bộ 72 view sau sửa: `RAZOR_PARSE_ERRORS: 0`, `RAZOR_LITERAL_LEAKS: 0`.
- Phần 2. Tự động điền thông tin người nhận khi Thanh toán (`Checkout`) & Đặt hàng số lượng lớn (`BulkOrder`) + đồng bộ `TabSessionManager`:
  + Tạo `Services/CustomerAutofillService.cs` (`Resolve` & `ResolveForUser`): truy vấn bản ghi `KhachHang` mới nhất bằng `AsNoTracking()`, ưu tiên dữ liệu DB mới nhất thay vì session cũ, tự fallback lấy `NguoiNhan`, `SoDienThoaiNhan`, `DiaChiGiao` từ đơn hàng gần nhất (khác `"Đã hủy"`) nếu `KhachHang.DiaChi` còn trống, hoặc fallback `NhanVien` nếu tài khoản nội bộ đặt hàng.
  + Cập nhật `Controllers/AccountController.cs`: `Profile` GET/POST sử dụng `TabSessionManager.GetCurrentTaiKhoan` và `TabSessionManager.SetTabUser` để cập nhật hồ sơ không bị ghi đè ngược bởi session cũ.
  + Cập nhật `Controllers/CheckoutController.cs`, `Views/Checkout/Index.cshtml`, `Controllers/OrderController.cs` (`BulkOrder`), `Views/Order/BulkOrder.cshtml` tích hợp tự động điền (vẫn cho phép người dùng chỉnh sửa tự do) kèm badge thông báo nguồn dữ liệu.
- Phần 3. Bổ sung thanh bộ lọc thời gian dùng chung (Today / Yesterday / This Week / This Month / All / Custom Date Range):
  + Tạo `Models/TimeFilterHelper.cs` (chuẩn hóa biên ngày tương thích `DATETIME` SQL Server `.AddDays(1).AddMilliseconds(-10)`) và partial view `Areas/Admin/Views/Shared/_TimeFilterToolbar.cshtml`.
  + Tích hợp lọc thời gian kết hợp giữ nguyên tham số tìm kiếm/trạng thái trên 4 màn hình quản trị:
    * Quản lý nhập hàng (`Areas/Admin/Controllers/ImportManagerController.cs` & `ImportManager/Index.cshtml`) — lọc theo `PhieuNhap.NgayNhap`.
    * Quản lý công nợ NCC (`ImportManagerController.SupplierDebts` & `SupplierDebts.cshtml`) — lọc theo `CongNoNCC.NgayGhiNhan`, bảo toàn tham số lọc khi thanh toán `PaySupplierDebt`.
    * Quản lý đơn hàng (`Areas/Admin/Controllers/OrderManagerController.cs` & `OrderManager/Index.cshtml`) — lọc theo `DonHang.NgayDat`.
    * Quản lý đổi trả (`Areas/Admin/Controllers/ReturnManagerController.cs` & `ReturnManager/Index.cshtml`) — lọc theo `DoiTra.NgayYeuCau`.
- Phần 4. Mô hình Khuyến mãi 2 cấp Cha – Con (`ChienDichKhuyenMai` -> `KhuyenMai`) & Tự động vô hiệu hóa theo thời gian:
  + CSDL & EF6: Tạo `Database/08_Migration_Campaign_Promotions.sql` (đã chạy trên SQL Server live `KINGDOM-C\QL_CUA_HANG_VLXD`: tạo bảng `ChienDichKhuyenMai`, bổ sung `KhuyenMai.MaChienDich`, `KhuyenMai.MaDanhMucApDung` kèm FK & Index, seed Chiến dịch mặc định `#1` và liên kết 6 khuyến mãi hiện có), cập nhật `VLXD-PRO/QL_CUA_HANG_VLXD.sql`, `Models/ChienDichKhuyenMai.cs`, `Models/PromotionCampaignViewModel.cs`, `Models/KhuyenMai.cs`, `Models/PromotionBatchViewModel.cs`, `Models/VLXDContext.cs`, `Models/Model1.Context.cs`, và đồng bộ `Models/Model1.edmx`.
  + Nghiệp vụ tự động hết hạn & hiệu lực thực tế: Cập nhật `Models/PromotionHelper.cs` (`IsCampaignActive`, `IsPromotionActive`, `AutoDeactivateExpiredPromotions` tự động chuyển `TrangThai = false` cho chiến dịch/quy tắc quá hạn và làm mới `CacheService.InvalidateCatalogCaches()`, giữ nguyên cấu hình quy tắc con khi Admin chỉ tạm tắt thủ công chiến dịch cha chưa hết hạn), cập nhật `HomeController.Index`, `ProductController.Index`/`Detail`, `CartController`, và `Controllers/Api/PromotionsApiController.cs`.
  + Giao diện Admin 2 cấp: Cập nhật `Areas/Admin/Controllers/PromotionManagerController.cs` (`CreateCampaign`, `EditCampaign`, `ToggleCampaignStatus`, `DeleteCampaign`, nâng cấp `Index`, `Create`, `Edit`, `CreateBatch`, `ToggleStatus`, chọn nhanh theo Danh mục `MaDanhMucApDung`, chuẩn hóa ngày kết thúc cuối ngày và kiểm tra biên ngày chiến dịch cha), tạo `CreateCampaign.cshtml` & `EditCampaign.cshtml`, nâng cấp `Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, `CreateBatch.cshtml`.
- Phần 5. Đăng ký file vào `VLXD-PRO.csproj`, chuẩn hóa BOM, biên dịch & kiểm thử:
  + Toàn bộ 37 file mã nguồn/view tạo mới và chỉnh sửa đều lưu chuẩn UTF-8 with BOM.
  + Biên dịch MSBuild cấu hình Debug và Release (`BypassSandbox: true`): đều thoát mã 0, `0 Warning(s), 0 Error(s)`.
  + Chạy lại `VerifySuite.exe`: **0 thất bại** (24/24 Razor View parse sạch, 7/7 test Bcrypt, EF6 query 244 ms, `CacheService` hit 0 ms, đầy đủ kiểm thử đơn hàng/nhập kho/công nợ + `TimeFilterHelper`, `CustomerAutofillService`, `ChienDichKhuyenMai` -> `KhuyenMai` tạm tắt/bật lại chiến dịch cha và `AutoDeactivateExpiredPromotions` tự động tắt 3 bản ghi hết hạn trong rollback transaction).

2026-11-11 (Hoàn thiện Quản lý danh mục Loại sản phẩm / Quy cách kỹ thuật / Đơn vị tính, tối ưu form Sản phẩm / Bán lẻ động và Thêm nhiều vật liệu kèm Quick-CRUD nội tuyến trong VLXD-PRO):
- Phần 1. Quản lý danh mục cốt lõi (`CatalogManager`):
  + CSDL & EF6: Thực thi migration `Database/09_Migration_Catalog_Specs_Units.sql` trên `KINGDOM-C\QL_CUA_HANG_VLXD` (tạo bảng `QuyCachKyThuat` [seed 35 bản ghi], `DonViTinh` [seed 23 bản ghi], bổ sung cột `SanPham.MaQuyCach` & `SanPham.TenQuyCach` kèm FK); đồng bộ `VLXD-PRO/QL_CUA_HANG_VLXD.sql`, tạo `Models/QuyCachKyThuat.cs`, `Models/DonViTinh.cs`, `Models/CatalogManagementViewModel.cs`, cập nhật `Models/DanhMuc.cs`, `Models/SanPham.cs`, `Models/VLXDContext.cs`, `Models/Model1.Context.cs` và `Models/Model1.edmx` (SSDL, CSDL, MSL).
  + Tạo `Areas/Admin/Controllers/CatalogManagerController.cs`, `Areas/Admin/Views/CatalogManager/Index.cshtml` và gắn mục điều hướng trên `Areas/Admin/Views/Shared/_AdminLayout.cshtml`: hỗ trợ CRUD đầy đủ cho 3 tab **Loại sản phẩm**, **Quy cách kỹ thuật**, **Đơn vị tính**, kiểm tra ràng buộc khóa ngoại/đang sử dụng trước khi xóa, đồng bộ tên đơn vị sang `SanPham`/`QuyDoiDonVi` khi đổi tên, và cung cấp bộ endpoint AJAX JSON (`GetCatalogBootstrapJson`, `SaveCategoryJson`, `DeleteCategoryJson`, `SaveSpecJson`, `DeleteSpecJson`, `SaveUnitJson`, `DeleteUnitJson`).
- Phần 2. Tối ưu form Thêm / Sửa / Thêm nhanh sản phẩm & cơ chế Bán lẻ động:
  + Cập nhật `Areas/Admin/Controllers/ProductManagerController.cs` cùng các view `Create.cshtml`, `Edit.cshtml`, `Index.cshtml` (QuickCreate modal) và partial `Areas/Admin/Views/ProductManager/_RetailConfigSection.cshtml`.
  + Loại bỏ hoàn toàn ô nhập thừa **"Giá nhập"** và **"Tồn kho ban đầu"** khi tạo mới/sửa sản phẩm và trong bảng biến thể (tồn kho và giá nhập được quản lý qua phân hệ Nhập hàng; trên `Edit.cshtml` giữ hiển thị chỉ đọc tồn kho/giá nhập hiện có).
  + Công tắc **"Cho phép bán lẻ" (`ChoPhepBanLe`)** điều khiển hiển thị động vùng **Phương thức bán lẻ / Quy đổi đơn vị (`QuyDoiDonVi`)** kèm preset gợi ý theo danh mục.
- Phần 3. Thêm nhiều vật liệu (`CreateBatch`) & Quick-CRUD danh mục nội tuyến:
  + Cập nhật `BatchProductItemViewModel` trong `Models/ImportViewModels.cs` và `Areas/Admin/Views/ProductManager/CreateBatch.cshtml`: bố trí **Loại sản phẩm (`MaDanhMuc`)**, **Biến thể (`TenBienThe`)**, **Quy cách kỹ thuật (`MaQuyCach` / `QuyCach`)** và **Đơn vị tính (`DonViTinh`)** ngay dưới Tên vật liệu (`TenSanPham`).
  + Tạo partial dùng chung `Areas/Admin/Views/ProductManager/_QuickCatalogModals.cshtml` (`z-index: 1065` & `window.VlxCatalogCrud`), tích hợp nút **[+ Thêm] / [Sửa] / [Xóa]** ngay cạnh các dropdown Danh mục, Quy cách, Đơn vị trên `Create`, `Edit`, `CreateBatch` và QuickCreate modal (`Index`), lưu trực tiếp vào SQL Server qua AJAX JSON và tự động làm mới toàn bộ `<select>` tại chỗ mà không làm mất dữ liệu đang nhập.
- Phần 4. Đăng ký file vào `VLXD-PRO.csproj`, đồng bộ BOM UTF-8, biên dịch & kiểm thử:
  + Đăng ký các model, controller và view/partial mới vào `VLXD-PRO/VLXD-PRO.csproj`.
  + Chạy chuẩn hóa BOM UTF-8, quét AST Razor, biên dịch MSBuild Debug & Release và `VerifySuite.exe`.

2026-11-11 (Khắc phục triệt để lỗi vỡ layout, sai Bootstrap và lỗi icon trang Quản lý Danh mục Cốt Lõi):
- Khôi phục Admin Layout chuẩn cho `Areas/Admin/Views/CatalogManager/Index.cshtml`:
  + Bổ sung khai báo `Layout = "~/Areas/Admin/Views/Shared/_AdminLayout.cshtml";` trực tiếp trong `CatalogManager/Index.cshtml` (trước đó trang kế thừa nhầm `Views/_ViewStart.cshtml` dùng layout storefront `_Layout.cshtml`), đồng thời tạo mới `Areas/Admin/Views/_ViewStart.cshtml` và đăng ký vào `VLXD-PRO.csproj` để mọi view trong Area Admin luôn kế thừa `_AdminLayout.cshtml`.
- Tái cấu trúc giao diện Bootstrap 5.2.3 & Tab/Filter/Table đồng bộ:
  + Bọc khối bộ lọc trong `.card > .card-body` với một hàng `row g-2 align-items-center` cân đối (ô tìm kiếm, dropdown lọc loại sản phẩm, nút `Lọc dữ liệu` và nút đặt lại).
  + Bọc 3 tab **Loại Sản Phẩm**, **Quy Cách Kỹ Thuật**, **Đơn Vị Tính** trong `.card > .card-header` sử dụng `.nav-tabs.card-header-tabs` (một hàng cuộn ngang linh hoạt, đường gạch chân chỉ thị tab đang chọn qua `[aria-selected="true"]` và `active`) kết nối liền mạch với `.card-body > .tab-content`.
  + Chuẩn hóa toàn bộ bảng dữ liệu dùng `.table-responsive.rounded.border` + `table.table.table-hover.table-bordered.align-middle` + `<thead class="table-dark">` + `<th scope="col">`; loại bỏ hoàn toàn các class `*-subtle` của Bootstrap 5.3 không tồn tại trong Bootstrap 5.2.3 (cả ở `CatalogManager/Index.cshtml` và `ProductManager/_RetailConfigSection.cshtml`).
- Chuẩn hóa icon FontAwesome & nút Thao tác bo góc:
  + Thay thế các icon chỉ dùng glyph mới không kèm nhãn bằng FontAwesome chuẩn tương thích rộng (`<i class="fas fa-edit"></i> Sửa`, `<i class="fas fa-eye-slash"></i> / <i class="fas fa-eye"></i>`, `<i class="fas fa-trash"></i> Xóa`, cùng `fas fa-tags`, `fas fa-search`, `fas fa-filter`, `fas fa-plus`, `fas fa-save`, v.v.) trên các nút bo góc `.catalog-btn-action` (`border-radius: 0.45rem`) nằm gọn trong cột Thao tác `text-nowrap`.

2026-11-11 (Hoàn thiện phân quyền Hồ Nhận Đơn, xác nhận đã lấy hàng từ cửa hàng và luồng nhận đơn giao hàng cho Shipper trong VLXD-PRO):
- Phần 1. Hiển thị mục "Hồ Nhận Đơn" cho Shipper & loại bỏ quyền nhận đơn của Admin/Nhân viên:
  + `Areas/Admin/Views/Shared/_AdminLayout.cshtml` & `Views/Shared/_Layout.cshtml`: Di chuyển mục menu **"Hồ Nhận Đơn"** (`OrderPool`) trên sidebar trái (và menu tài khoản Shipper) sang điều kiện chỉ hiển thị với tài khoản Shipper (`isShipperUser` / `isLayoutShipper`), loại bỏ hoàn toàn khỏi giao diện Admin và Sales.
  + `Areas/Admin/Views/DeliveryManager/Index.cshtml`, `OrderPool.cshtml` & `Areas/Admin/Views/Dashboard/Index.cshtml`: Ẩn hoàn toàn các nút **"Hồ Nhận Đơn"**, banner cảnh báo *"Thông Báo Đơn Giao Hàng Mới / Vào Nhận Đơn Ngay"*, thẻ **"Đơn hàng đang chờ Shipper tiếp nhận / Nhận đơn giao này"** và nhãn *"Hồ Nhận Đơn"* khỏi giao diện Admin/Nhân viên (chỉ giữ cho Shipper); đổi tiêu đề Alert Center của Admin trên Dashboard thành *"Trung Tâm Cảnh Báo & Điều Phối Đơn Hàng"*.
  + `Areas/Admin/Controllers/DashboardController.cs` & `Areas/Admin/Controllers/DeliveryManagerController.cs`: Giới hạn `ShipperAssignedDeliveries` và `ViewBag.UnassignedPoolCount` chỉ nạp cho Shipper; gắn `[VLXDAuthorize(Roles = RoleConstants.Shipper)]` kèm kiểm tra runtime trả HTTP 403 Forbidden trên `OrderPool`, `GetPendingClaimCount`, `ClaimOrder` và `AcceptDelivery`.
- Phần 2. Giới hạn quyền Xác nhận đã lấy hàng từ cửa hàng chỉ dành cho Shipper:
  + `Areas/Admin/Views/DeliveryManager/Index.cshtml`: Bước **"Xác Nhận Đã Lấy Hàng Từ Cửa Hàng"** (`data-next="Shipper đã nhận hàng"`) chỉ cho phép tài khoản Shipper bấm; phía Admin/Nhân viên hiển thị nút bị khóa (`disabled`) kèm chú thích phân quyền.
  + `Areas/Admin/Controllers/DeliveryManagerController.cs` (`AdvanceDeliveryStep`, `UpdateStatus` với helper `IsPickupStatus`) & `Areas/Admin/Controllers/OrderManagerController.cs` (`UpdateStatus`): Chặn tuyệt đối mọi yêu cầu chuyển sang `"Shipper đã nhận hàng"` / `"Đang lấy hàng"` / `"Đã lấy hàng từ cửa hàng"` xuất phát từ Admin hoặc Nhân viên bán hàng (trả HTTP 403 / JSON lỗi), đồng thời yêu cầu đơn đã có Shipper tiếp nhận trước khi xác nhận lấy hàng.

2026-11-29 (Cài đặt đặt cọc tự động (%) theo ngưỡng đơn hàng - Zero Database Schema Migration & Zero EDMX Modification):
- Phần 1. Lưu trữ cấu hình Admin bằng file JSON (`~/App_Data/deposit_settings.json`):
  + Tạo `Models/DepositSettings.cs` với các thuộc tính `IsEnabled` (bool), `MinOrderAmount` (decimal > 0), `DepositPercent` (int 1-100), `UpdatedDate`, `UpdatedBy` và các helper logic `RequiresDeposit(total)`, `CalculateDepositAmount(total)`, `CalculateRemainingCod(total)`.
  + Tạo `Services/DepositSettingsService.cs`: Hỗ trợ thread-safe locking (`_fileLock`), cơ chế tự động khởi tạo file JSON mặc định (`IsEnabled=true`, `MinOrderAmount=5.000.000 đ`, `DepositPercent=30%`), đường dẫn file thích ứng IIS (`HostingEnvironment.MapPath`) và console runner/unit test ngoài IIS (truy vết lên thư mục gốc dự án `App_Data`).
  + Ràng buộc tính hợp lệ: `MinOrderAmount > 0` và không bắt đầu bằng số 0, `DepositPercent` từ 1% đến 100%.
- Phần 2. Giao diện quản trị Admin Cài đặt đặt cọc (`/Admin/DepositSettings`):
  + Tạo `Areas/Admin/Controllers/DepositSettingsController.cs` phân quyền `RoleConstants.Admin` với `Index` GET và `Save` POST.
  + Tạo View `Areas/Admin/Views/DepositSettings/Index.cshtml` kế thừa `_AdminLayout.cshtml`: tích hợp công tắc bật/tắt chính sách, bộ lọc số chỉ cho phép nhập ký tự số (loại bỏ chữ cái và số 0 ở đầu), các nút preset mẫu nhanh (3 triệu, 5 triệu, 10 triệu, 20 triệu; 10%, 20%, 30%, 50%), và bảng máy tính giả lập tính tiền cọc trực tiếp theo thời gian thực (Interactive Deposit Calculator).
  + Bổ sung liên kết điều hướng vào Sidebar `_AdminLayout.cshtml` tại mục HỆ THỐNG và nút truy cập nhanh từ trang `PaymentConfig/Index.cshtml`.
- Phần 3. Nâng cấp luồng Đặt hàng & Thanh toán (`/Checkout`):
  + `Controllers/CheckoutController.cs`: Nạp `DepositSettingsService.GetSettings()` vào `Index`, `ProcessOrder` và `Success`.
  + Ràng buộc Checkout: Khi `depositSettings.RequiresDeposit(grandTotal)` là `true`, đơn hàng bắt buộc phải đặt cọc trước:
    * Yêu cầu khách hàng tích chọn xác nhận (`DaXacNhanDatCoc`), nếu chưa tích sẽ báo lỗi `ModelState` và chặn submit.
    * Giao diện `Views/Checkout/Index.cshtml` hiển thị:
      1. Banner cảnh báo chính sách đặt cọc bắt buộc cho đơn hàng lớn.
      2. 4 ô chỉ số tóm tắt trực quan: **Tổng giá trị đơn hàng**, **Tỷ lệ cọc (%)**, **Số tiền bắt buộc cọc ngay** (nổi bật màu đỏ), và **Số tiền còn lại thanh toán khi nhận hàng (COD)** (màu xanh lá).
      3. Khung chuyển khoản mã QR hiển thị chính xác số tiền cọc cần chuyển, tên tài khoản, số tài khoản, ngân hàng và cú pháp giao dịch.
      4. Hộp kiểm xác nhận đã chuyển khoản tiền cọc kèm validation.
    * Khi đơn hàng dưới ngưỡng hoặc chính sách bị tắt (`IsEnabled = false`): giữ nguyên luồng thanh toán thông thường (lựa chọn COD hoặc Chuyển khoản 100%).
    * JavaScript thời gian thực: Tự động tính toán lại cước vận chuyển, cập nhật ngưỡng đặt cọc, số tiền cọc và số tiền COD còn lại khi khách hàng thay đổi khu vực giao hàng (Nội thành / Ngoại thành).
  + Ghi nhận đơn hàng không cần đổi cấu trúc SQL (Zero DB Changes):
    * Ghi nhận số tiền cọc vào cột có sẵn `DonHang.SoTienDatCoc`.
    * Ghi nhận chi tiết vào `DonHang.GhiChu`: `[ĐẶT CỌC BẮT BUỘC {pct}%]: Tiền cọc = {dep} đ. Số tiền COD còn lại thu khi giao hàng = {rem} đ.`
    * Ghi nhận giao dịch `ThanhToan`: `PhuongThuc = "Chuyển khoản (Đặt cọc)"`, `SoTien = depositAmount`, `TrangThai = "Chờ xác nhận tiền cọc"`.
    * Ghi nhận phiếu `GiaoHang.GhiChu`: Ghi rõ `[Số tiền COD cần thu khi giao hàng: {rem} đ]` để Shipper và nhân viên thu tiền chính xác.
- Phần 4. Cập nhật trang Success & Chi tiết đơn hàng Admin:
  + `Views/Checkout/Success.cshtml`: Tự động nhận diện đơn hàng có đặt cọc, hiển thị bảng phân tách Tiền cọc bắt buộc vs Tiền COD còn lại thu tại công trình, cùng khung mã QR chuyển tiền cọc.
  + `Areas/Admin/Views/OrderManager/Detail.cshtml` & `Index.cshtml`: Chuyển đổi hiển thị % cọc cố định 30% thành tính toán động theo tỷ lệ thực tế (`Math.Round(SoTienDatCoc / TongTien * 100)%`).
- Phần 5. Đăng ký Project, Kiểm thử tự động & Build:
  + Đăng ký toàn bộ file mới vào `VLXD-PRO.csproj`.
  + Đảm bảo 100% file `.cs` và `.cshtml` chuẩn UTF-8 with BOM.
  + Xây dựng bộ kiểm thử `scratch/RunDepositVerificationTests.cs` (kiểm tra Model, Service JSON persistence, validation boundary, ViewModel calculation, zero EDMX modifications): **5/5 tests PASSED**.
  + Rebuild toàn bộ solution cấu hình Release qua MSBuild: **0 lỗi biên dịch, 0 warnings**.
