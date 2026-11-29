-- ===============================================================================
-- HỆ THỐNG QUẢN LÝ CỬA HÀNG VẬT LIỆU XÂY DỰNG: VLXD-PRO
-- TÊN CƠ SỞ DỮ LIỆU: QL_CUA_HANG_VLXD
-- PHIÊN BẢN HỢP NHẤT TOÀN DIỆN (COMPLETE CONSOLIDATED RELEASE 2026)
-- ĐỒNG BỘ: WEB ASP.NET MVC (.NET FRAMEWORK 4.7.2 / EF6) & MOBILE APP FLUTTER
-- TÍNH NĂNG:
--   1. Đầy đủ trọn bộ 30 bảng nghiệp vụ chuẩn hóa, khóa chính, khóa ngoại, default, check constraints.
--   2. Tính Idempotent: An toàn tuyệt đối khi chạy lần đầu (fresh install) hoặc chạy lại nhiều lần (patch/upgrade).
--   3. Đồng bộ toàn bộ các bản vá:
--      - 07_Migration_Exceptions_Bcrypt_Indexes (Mật khẩu Bcrypt, Nghiệm thu phiếu nhập, Sự cố giao vận, Công nợ NCC, Hủy đơn).
--      - 08_Migration_Campaign_Promotions (Mô hình chiến dịch khuyến mãi cha - con).
--      - 09_Migration_Catalog_Specs_Units (Danh mục chuẩn hóa Quy cách kỹ thuật & Đơn vị tính).
--      - Cập nhật các trường EF Model: ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa.
--   4. Bộ chỉ mục hiệu năng cao (Nonclustered / Filtered / Covered Indexes) đáp ứng NFR thời gian phản hồi < 1.5s.
--   5. Dữ liệu mẫu khởi tạo (Seed Data) đầy đủ, chuẩn ngữ nghĩa tiếng Việt có dấu Unicode, mật khẩu Bcrypt '123456'.
--   6. Tích hợp bộ thủ tục lưu trữ tự động hóa sao lưu & phục hồi thảm họa (Disaster Recovery RTO < 30m, RPO <= 15m).
-- ===============================================================================

USE master;
GO

-- 1. KHỞI TẠO CƠ SỞ DỮ LIỆU NẾU CHƯA CÓ
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = N'QL_CUA_HANG_VLXD')
BEGIN
    CREATE DATABASE QL_CUA_HANG_VLXD
    COLLATE Vietnamese_CI_AS;
    PRINT N'[INFO] Đã tạo cơ sở dữ liệu QL_CUA_HANG_VLXD thành công.';
END
ELSE
BEGIN
    PRINT N'[INFO] Cơ sở dữ liệu QL_CUA_HANG_VLXD đã tồn tại. Tiến hành kiểm tra và đồng bộ schema...';
END
GO

USE QL_CUA_HANG_VLXD;
GO

-- Đảm bảo chế độ khôi phục FULL cho sao lưu phục hồi thảm họa
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'QL_CUA_HANG_VLXD' AND recovery_model_desc <> N'FULL')
BEGIN
    ALTER DATABASE [QL_CUA_HANG_VLXD] SET RECOVERY FULL WITH NO_WAIT;
    PRINT N'[INFO] Đã cấu hình RECOVERY MODEL = FULL.';
END
GO

-- ===============================================================================
-- PHẦN 1: TẠO VÀ CHUẨN HÓA CẤU TRÚC 30 BẢNG NGHIỆP VỤ (IDEMPOTENT DDL)
-- ===============================================================================

-- 1.1. BẢNG DanhMuc (Danh mục sản phẩm cốt lõi)
IF OBJECT_ID('DanhMuc', 'U') IS NULL
BEGIN
    CREATE TABLE DanhMuc (
        MaDanhMuc INT IDENTITY(1,1) PRIMARY KEY,
        TenDanhMuc NVARCHAR(100) NOT NULL,
        MoTa NVARCHAR(500) NULL,
        HinhAnh NVARCHAR(500) NULL,
        TrangThai BIT NOT NULL DEFAULT 1
    );
    PRINT N'[TABLE] Đã tạo bảng DanhMuc.';
END
ELSE
BEGIN
    IF COL_LENGTH('DanhMuc', 'MoTa') IS NOT NULL
        ALTER TABLE DanhMuc ALTER COLUMN MoTa NVARCHAR(500) NULL;
    IF COL_LENGTH('DanhMuc', 'HinhAnh') IS NULL
        ALTER TABLE DanhMuc ADD HinhAnh NVARCHAR(500) NULL;
END
GO

-- 1.2. BẢNG DonViTinh (Đơn vị tính chuẩn hóa)
IF OBJECT_ID('DonViTinh', 'U') IS NULL
BEGIN
    CREATE TABLE DonViTinh (
        MaDonVi INT IDENTITY(1,1) PRIMARY KEY,
        TenDonVi NVARCHAR(50) NOT NULL,
        MoTa NVARCHAR(200) NULL,
        LaMacDinh BIT NOT NULL DEFAULT 0,
        TrangThai BIT NOT NULL DEFAULT 1,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT UQ_DonViTinh_TenDonVi UNIQUE (TenDonVi)
    );
    PRINT N'[TABLE] Đã tạo bảng DonViTinh.';
END
GO

-- 1.3. BẢNG QuyCachKyThuat (Quy cách kỹ thuật theo danh mục)
IF OBJECT_ID('QuyCachKyThuat', 'U') IS NULL
BEGIN
    CREATE TABLE QuyCachKyThuat (
        MaQuyCach INT IDENTITY(1,1) PRIMARY KEY,
        MaDanhMuc INT NULL,
        TenQuyCach NVARCHAR(150) NOT NULL,
        MoTa NVARCHAR(300) NULL,
        TrangThai BIT NOT NULL DEFAULT 1,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT N'[TABLE] Đã tạo bảng QuyCachKyThuat.';
END
GO

-- 1.4. BẢNG ChienDichKhuyenMai (Chiến dịch khuyến mãi cha)
IF OBJECT_ID('ChienDichKhuyenMai', 'U') IS NULL
BEGIN
    CREATE TABLE ChienDichKhuyenMai (
        MaChienDich INT IDENTITY(1,1) PRIMARY KEY,
        TenChienDich NVARCHAR(200) NOT NULL,
        MoTa NVARCHAR(500) NULL,
        NgayBatDau DATETIME NOT NULL,
        NgayKetThuc DATETIME NOT NULL,
        TrangThai BIT NOT NULL DEFAULT 1,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT N'[TABLE] Đã tạo bảng ChienDichKhuyenMai.';
END
GO

-- 1.5. BẢNG SanPham (Sản phẩm vật liệu xây dựng)
IF OBJECT_ID('SanPham', 'U') IS NULL
BEGIN
    CREATE TABLE SanPham (
        MaSanPham INT IDENTITY(1,1) PRIMARY KEY,
        MaDanhMuc INT NOT NULL,
        TenSanPham NVARCHAR(200) NOT NULL,
        DonViTinh NVARCHAR(50) NOT NULL,
        MaQuyCach INT NULL,
        TenQuyCach NVARCHAR(150) NULL,
        MoTa NVARCHAR(MAX) NULL,
        HinhAnh NVARCHAR(500) NULL,
        SoLuongTon INT NOT NULL DEFAULT 0,
        TrangThai BIT NOT NULL DEFAULT 1,
        ChoPhepBanLe BIT NOT NULL DEFAULT 1,
        ApDungGioiHan BIT NOT NULL DEFAULT 0,
        SoLuongToiThieu INT NULL,
        SoLuongToiDa INT NULL,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT N'[TABLE] Đã tạo bảng SanPham.';
END
ELSE
BEGIN
    IF COL_LENGTH('SanPham', 'TenSanPham') IS NOT NULL
        ALTER TABLE SanPham ALTER COLUMN TenSanPham NVARCHAR(200) NOT NULL;
    IF COL_LENGTH('SanPham', 'HinhAnh') IS NOT NULL
        ALTER TABLE SanPham ALTER COLUMN HinhAnh NVARCHAR(500) NULL;
    IF COL_LENGTH('SanPham', 'MaQuyCach') IS NULL
        ALTER TABLE SanPham ADD MaQuyCach INT NULL;
    IF COL_LENGTH('SanPham', 'TenQuyCach') IS NULL
        ALTER TABLE SanPham ADD TenQuyCach NVARCHAR(150) NULL;
    IF COL_LENGTH('SanPham', 'ChoPhepBanLe') IS NULL
        ALTER TABLE SanPham ADD ChoPhepBanLe BIT NOT NULL CONSTRAINT DF_SanPham_ChoPhepBanLe DEFAULT 1;
    IF COL_LENGTH('SanPham', 'ApDungGioiHan') IS NULL
        ALTER TABLE SanPham ADD ApDungGioiHan BIT NOT NULL CONSTRAINT DF_SanPham_ApDungGioiHan DEFAULT 0;
    IF COL_LENGTH('SanPham', 'SoLuongToiThieu') IS NULL
        ALTER TABLE SanPham ADD SoLuongToiThieu INT NULL;
    IF COL_LENGTH('SanPham', 'SoLuongToiDa') IS NULL
        ALTER TABLE SanPham ADD SoLuongToiDa INT NULL;
    IF COL_LENGTH('SanPham', 'NgayTao') IS NULL
        ALTER TABLE SanPham ADD NgayTao DATETIME NOT NULL CONSTRAINT DF_SanPham_NgayTao DEFAULT GETDATE();
END
GO

-- 1.6. BẢNG BienTheSanPham (Biến thể quy cách / kích thước / màu sắc)
IF OBJECT_ID('BienTheSanPham', 'U') IS NULL
BEGIN
    CREATE TABLE BienTheSanPham (
        MaBienThe INT IDENTITY(1,1) PRIMARY KEY,
        MaSanPham INT NOT NULL,
        TenBienThe NVARCHAR(100) NOT NULL,
        MaSKU NVARCHAR(50) NULL,
        GiaNhap DECIMAL(18,2) NOT NULL DEFAULT 0,
        GiaBan DECIMAL(18,2) NOT NULL DEFAULT 0,
        SoLuongTon INT NOT NULL DEFAULT 0,
        HinhAnh NVARCHAR(500) NULL,
        TrangThai BIT NOT NULL DEFAULT 1,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT N'[TABLE] Đã tạo bảng BienTheSanPham.';
END
GO

-- 1.7. BẢNG GiaBan (Lịch sử giá niêm yết sản phẩm)
IF OBJECT_ID('GiaBan', 'U') IS NULL
BEGIN
    CREATE TABLE GiaBan (
        MaGia INT IDENTITY(1,1) PRIMARY KEY,
        MaSanPham INT NOT NULL,
        Gia DECIMAL(18,2) NOT NULL,
        TuNgay DATETIME NOT NULL DEFAULT GETDATE(),
        DenNgay DATETIME NULL,
        TrangThai BIT NOT NULL DEFAULT 1,
        LyDo NVARCHAR(255) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng GiaBan.';
END
ELSE
BEGIN
    -- Nếu bảng cũ dùng tên cột GiaBan thay vì Gia (đáp ứng Entity Framework)
    IF COL_LENGTH('GiaBan', 'GiaBan') IS NOT NULL AND COL_LENGTH('GiaBan', 'Gia') IS NULL
    BEGIN
        EXEC sp_rename 'GiaBan.GiaBan', 'Gia', 'COLUMN';
    END
    IF COL_LENGTH('GiaBan', 'LyDo') IS NULL
        ALTER TABLE GiaBan ADD LyDo NVARCHAR(255) NULL;
END
GO

-- 1.8. BẢNG KhuyenMai (Quy tắc khuyến mãi / giảm giá theo số lượng)
IF OBJECT_ID('KhuyenMai', 'U') IS NULL
BEGIN
    CREATE TABLE KhuyenMai (
        MaKhuyenMai INT IDENTITY(1,1) PRIMARY KEY,
        MaChienDich INT NULL,
        MaDanhMucApDung INT NULL,
        TenKhuyenMai NVARCHAR(200) NOT NULL,
        LoaiKhuyenMai NVARCHAR(100) NOT NULL DEFAULT N'Giảm giá thông thường',
        SoLuongToiThieu INT NOT NULL DEFAULT 1,
        PhanTramGiam INT NOT NULL DEFAULT 0,
        SoTienGiam DECIMAL(18,2) NOT NULL DEFAULT 0,
        TuNgay DATETIME NOT NULL,
        DenNgay DATETIME NOT NULL,
        TrangThai BIT NOT NULL DEFAULT 1
    );
    PRINT N'[TABLE] Đã tạo bảng KhuyenMai.';
END
ELSE
BEGIN
    IF COL_LENGTH('KhuyenMai', 'MaChienDich') IS NULL
        ALTER TABLE KhuyenMai ADD MaChienDich INT NULL;
    IF COL_LENGTH('KhuyenMai', 'MaDanhMucApDung') IS NULL
        ALTER TABLE KhuyenMai ADD MaDanhMucApDung INT NULL;
    IF COL_LENGTH('KhuyenMai', 'LoaiKhuyenMai') IS NULL
        ALTER TABLE KhuyenMai ADD LoaiKhuyenMai NVARCHAR(100) NOT NULL CONSTRAINT DF_KhuyenMai_LoaiKM DEFAULT N'Giảm giá thông thường';
    IF COL_LENGTH('KhuyenMai', 'SoLuongToiThieu') IS NULL
        ALTER TABLE KhuyenMai ADD SoLuongToiThieu INT NOT NULL CONSTRAINT DF_KhuyenMai_SLToiThieu DEFAULT 1;
END
GO

-- 1.9. BẢNG SanPham_KhuyenMai (Liên kết Nhiều - Nhiều giữa Sản Phẩm và Khuyến Mãi)
IF OBJECT_ID('SanPham_KhuyenMai', 'U') IS NULL
BEGIN
    CREATE TABLE SanPham_KhuyenMai (
        MaSanPham INT NOT NULL,
        MaKhuyenMai INT NOT NULL,
        PRIMARY KEY (MaSanPham, MaKhuyenMai)
    );
    PRINT N'[TABLE] Đã tạo bảng SanPham_KhuyenMai.';
END
GO

-- 1.10. BẢNG KhachHang (Khách hàng)
IF OBJECT_ID('KhachHang', 'U') IS NULL
BEGIN
    CREATE TABLE KhachHang (
        MaKhachHang INT IDENTITY(1,1) PRIMARY KEY,
        HoTen NVARCHAR(100) NOT NULL,
        Email NVARCHAR(100) NULL,
        SoDienThoai NVARCHAR(20) NOT NULL,
        DiaChi NVARCHAR(255) NULL,
        MatKhau NVARCHAR(255) NOT NULL,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
        TrangThai BIT NOT NULL DEFAULT 1,
        CONSTRAINT UQ_KhachHang_SoDienThoai UNIQUE (SoDienThoai)
    );
    PRINT N'[TABLE] Đã tạo bảng KhachHang.';
END
GO

-- 1.11. BẢNG NhanVien (Nhân viên quản lý, bán hàng, kho, giao hàng)
IF OBJECT_ID('NhanVien', 'U') IS NULL
BEGIN
    CREATE TABLE NhanVien (
        MaNhanVien INT IDENTITY(1,1) PRIMARY KEY,
        HoTen NVARCHAR(100) NOT NULL,
        Email NVARCHAR(100) NOT NULL,
        SoDienThoai NVARCHAR(20) NOT NULL,
        ChucVu NVARCHAR(50) NOT NULL DEFAULT N'Nhân viên',
        MatKhau NVARCHAR(255) NOT NULL,
        TrangThai BIT NOT NULL DEFAULT 1,
        CONSTRAINT UQ_NhanVien_Email UNIQUE (Email)
    );
    PRINT N'[TABLE] Đã tạo bảng NhanVien.';
END
GO

-- 1.12. BẢNG TaiKhoan (Tài khoản hệ thống & Phân quyền RBAC)
IF OBJECT_ID('TaiKhoan', 'U') IS NULL
BEGIN
    CREATE TABLE TaiKhoan (
        MaTaiKhoan INT IDENTITY(1,1) PRIMARY KEY,
        TenDangNhap NVARCHAR(50) NOT NULL UNIQUE,
        MatKhau NVARCHAR(255) NOT NULL,
        Email NVARCHAR(100) NULL,
        VaiTro NVARCHAR(20) NOT NULL,
        TrangThai BIT NOT NULL DEFAULT 1,
        MaKhachHang INT NULL,
        MaNhanVien INT NULL,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN ('ADMIN', 'SALES', 'SHIPPER', 'EMPLOYEE', 'CUSTOMER'))
    );
    PRINT N'[TABLE] Đã tạo bảng TaiKhoan.';
END
ELSE
BEGIN
    -- Nới lỏng check constraint cũ nếu có để hỗ trợ SALES, SHIPPER
    IF EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK__TaiKhoan__VaiTro')
        ALTER TABLE TaiKhoan DROP CONSTRAINT CK__TaiKhoan__VaiTro;
    IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_TaiKhoan_VaiTro')
        ALTER TABLE TaiKhoan ADD CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN ('ADMIN', 'SALES', 'SHIPPER', 'EMPLOYEE', 'CUSTOMER'));
END
GO

-- 1.13. BẢNG NhaCungCap (Nhà cung cấp vật liệu)
IF OBJECT_ID('NhaCungCap', 'U') IS NULL
BEGIN
    CREATE TABLE NhaCungCap (
        MaNhaCungCap INT IDENTITY(1,1) PRIMARY KEY,
        TenNhaCungCap NVARCHAR(200) NOT NULL,
        SoDienThoai NVARCHAR(20) NULL,
        Email NVARCHAR(100) NULL,
        DiaChi NVARCHAR(255) NULL,
        TrangThai BIT NOT NULL DEFAULT 1
    );
    PRINT N'[TABLE] Đã tạo bảng NhaCungCap.';
END
GO

-- 1.14. BẢNG NhaCungCap_SanPham (Liên kết cung ứng giữa Nhà cung cấp và Sản phẩm)
IF OBJECT_ID('NhaCungCap_SanPham', 'U') IS NULL
BEGIN
    CREATE TABLE NhaCungCap_SanPham (
        MaNhaCungCap INT NOT NULL,
        MaSanPham INT NOT NULL,
        NgayLienKet DATETIME NOT NULL DEFAULT GETDATE(),
        PRIMARY KEY (MaNhaCungCap, MaSanPham)
    );
    PRINT N'[TABLE] Đã tạo bảng NhaCungCap_SanPham.';
END
GO

-- 1.15. BẢNG PhieuNhap (Phiếu nhập kho & Nghiệm thu số lượng thực tế)
IF OBJECT_ID('PhieuNhap', 'U') IS NULL
BEGIN
    CREATE TABLE PhieuNhap (
        MaPhieuNhap INT IDENTITY(1,1) PRIMARY KEY,
        MaNhaCungCap INT NOT NULL,
        MaNhanVien INT NOT NULL,
        NgayNhap DATETIME NOT NULL DEFAULT GETDATE(),
        TongTien DECIMAL(18,2) NOT NULL DEFAULT 0,
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chờ nghiệm thu',
        TrangThaiNghiemThu NVARCHAR(50) NOT NULL DEFAULT N'Chờ nghiệm thu',
        NgayNghiemThu DATETIME NULL,
        NguoiNghiemThu NVARCHAR(100) NULL,
        TongTienThucTe DECIMAL(18,2) NOT NULL DEFAULT 0,
        GhiChu NVARCHAR(500) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng PhieuNhap.';
END
ELSE
BEGIN
    IF COL_LENGTH('PhieuNhap', 'TrangThai') IS NULL
        ALTER TABLE PhieuNhap ADD TrangThai NVARCHAR(50) NOT NULL CONSTRAINT DF_PhieuNhap_TrangThai DEFAULT N'Chờ nghiệm thu';
    IF COL_LENGTH('PhieuNhap', 'TrangThaiNghiemThu') IS NULL
        ALTER TABLE PhieuNhap ADD TrangThaiNghiemThu NVARCHAR(50) NOT NULL CONSTRAINT DF_PhieuNhap_TrangThaiNghiemThu DEFAULT N'Chờ nghiệm thu';
    IF COL_LENGTH('PhieuNhap', 'NgayNghiemThu') IS NULL
        ALTER TABLE PhieuNhap ADD NgayNghiemThu DATETIME NULL;
    IF COL_LENGTH('PhieuNhap', 'NguoiNghiemThu') IS NULL
        ALTER TABLE PhieuNhap ADD NguoiNghiemThu NVARCHAR(100) NULL;
    IF COL_LENGTH('PhieuNhap', 'TongTienThucTe') IS NULL
        ALTER TABLE PhieuNhap ADD TongTienThucTe DECIMAL(18,2) NOT NULL CONSTRAINT DF_PhieuNhap_TongTienThucTe DEFAULT 0;
END
GO

-- 1.16. BẢNG ChiTietPhieuNhap (Chi tiết nhập hàng, kiểm tra hàng hỏng / thiếu)
IF OBJECT_ID('ChiTietPhieuNhap', 'U') IS NULL
BEGIN
    CREATE TABLE ChiTietPhieuNhap (
        MaChiTietPhieuNhap INT IDENTITY(1,1) PRIMARY KEY,
        MaPhieuNhap INT NOT NULL,
        MaSanPham INT NOT NULL,
        MaBienThe INT NULL,
        SoLuong INT NOT NULL,
        DonGiaNhap DECIMAL(18,2) NOT NULL,
        ThanhTien AS (CAST(SoLuong * DonGiaNhap AS DECIMAL(29,2))),
        SoLuongThucNhan INT NULL,
        SoLuongLoi INT NOT NULL DEFAULT 0,
        GhiChuKiemTra NVARCHAR(500) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng ChiTietPhieuNhap.';
END
ELSE
BEGIN
    IF COL_LENGTH('ChiTietPhieuNhap', 'GianNhap') IS NOT NULL AND COL_LENGTH('ChiTietPhieuNhap', 'DonGiaNhap') IS NULL
        EXEC sp_rename 'ChiTietPhieuNhap.GianNhap', 'DonGiaNhap', 'COLUMN';
    IF COL_LENGTH('ChiTietPhieuNhap', 'MaBienThe') IS NULL
        ALTER TABLE ChiTietPhieuNhap ADD MaBienThe INT NULL;
    IF COL_LENGTH('ChiTietPhieuNhap', 'SoLuongThucNhan') IS NULL
        ALTER TABLE ChiTietPhieuNhap ADD SoLuongThucNhan INT NULL;
    IF COL_LENGTH('ChiTietPhieuNhap', 'SoLuongLoi') IS NULL
        ALTER TABLE ChiTietPhieuNhap ADD SoLuongLoi INT NOT NULL CONSTRAINT DF_CTPN_SoLuongLoi DEFAULT 0;
    IF COL_LENGTH('ChiTietPhieuNhap', 'GhiChuKiemTra') IS NULL
        ALTER TABLE ChiTietPhieuNhap ADD GhiChuKiemTra NVARCHAR(500) NULL;
END
GO

-- 1.17. BẢNG BienBanSuCoNhap (Biên bản sự cố nhập hàng: vỡ, thiếu, giảm trừ công nợ)
IF OBJECT_ID('BienBanSuCoNhap', 'U') IS NULL
BEGIN
    CREATE TABLE BienBanSuCoNhap (
        MaSuCo INT IDENTITY(1,1) PRIMARY KEY,
        MaPhieuNhap INT NOT NULL,
        MaSanPham INT NULL,
        MaNhanVienLap INT NULL,
        NgayLap DATETIME NOT NULL DEFAULT GETDATE(),
        LoaiSuCo NVARCHAR(100) NOT NULL,
        SoLuongThieu INT NOT NULL DEFAULT 0,
        SoLuongLoi INT NOT NULL DEFAULT 0,
        GiaTriGiamTru DECIMAL(18,2) NOT NULL DEFAULT 0,
        MoTaChiTiet NVARCHAR(500) NOT NULL,
        HuongXuLy NVARCHAR(200) NOT NULL DEFAULT N'Trả lại NCC & Giảm trừ công nợ',
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chờ xử lý'
    );
    PRINT N'[TABLE] Đã tạo bảng BienBanSuCoNhap.';
END
GO

-- 1.18. BẢNG CongNoNCC (Sổ công nợ nhà cung cấp theo nghiệm thu thực tế)
IF OBJECT_ID('CongNoNCC', 'U') IS NULL
BEGIN
    CREATE TABLE CongNoNCC (
        MaCongNo INT IDENTITY(1,1) PRIMARY KEY,
        MaNhaCungCap INT NOT NULL,
        MaPhieuNhap INT NOT NULL,
        NgayGhiNhan DATETIME NOT NULL DEFAULT GETDATE(),
        HanThanhToan DATETIME NULL,
        TongTienPhieu DECIMAL(18,2) NOT NULL DEFAULT 0,
        GiaTriGiamTru DECIMAL(18,2) NOT NULL DEFAULT 0,
        SoTienPhaiTra DECIMAL(18,2) NOT NULL DEFAULT 0,
        SoTienDaTra DECIMAL(18,2) NOT NULL DEFAULT 0,
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chưa thanh toán',
        GhiChu NVARCHAR(500) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng CongNoNCC.';
END
GO

-- 1.19. BẢNG PhuongTien (Đội xe giao hàng: xe máy, xe ba gác ngõ hẻm, xe tải, xe ben)
IF OBJECT_ID('PhuongTien', 'U') IS NULL
BEGIN
    CREATE TABLE PhuongTien (
        MaPhuongTien INT IDENTITY(1,1) PRIMARY KEY,
        TenPhuongTien NVARCHAR(100) NOT NULL,
        LoaiXe NVARCHAR(50) NOT NULL,
        BienSo NVARCHAR(30) NOT NULL,
        TaiTrongKg INT NOT NULL,
        TheTichToiDaM3 FLOAT NULL,
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Đang hoạt động',
        GhiChu NVARCHAR(255) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng PhuongTien.';
END
GO

-- 1.20. BẢNG DonHang (Đơn hàng, đặt cọc, hẹn giao ngày mai, chi phí vận chuyển, hủy đơn)
IF OBJECT_ID('DonHang', 'U') IS NULL
BEGIN
    CREATE TABLE DonHang (
        MaDonHang INT IDENTITY(1,1) PRIMARY KEY,
        MaKhachHang INT NOT NULL,
        NgayDat DATETIME NOT NULL DEFAULT GETDATE(),
        NguoiNhan NVARCHAR(100) NOT NULL,
        SoDienThoaiNhan NVARCHAR(20) NOT NULL,
        DiaChiGiao NVARCHAR(255) NOT NULL,
        TongTien DECIMAL(18,2) NOT NULL DEFAULT 0,
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chờ xác nhận',
        GhiChu NVARCHAR(500) NULL,
        PhiVanChuyen DECIMAL(18,2) NOT NULL DEFAULT 0,
        KhuVucGiaoHang NVARCHAR(50) NOT NULL DEFAULT N'Nội thành',
        MaNhanVien INT NULL,
        DaTruKho BIT NOT NULL DEFAULT 0,
        SoTienDatCoc DECIMAL(18,2) NOT NULL DEFAULT 0,
        DaThanhToan DECIMAL(18,2) NOT NULL DEFAULT 0,
        HenGiaoNgayMai BIT NOT NULL DEFAULT 0,
        NgayHenGiao DATETIME NULL,
        QuyCachTinhPhi NVARCHAR(100) NULL,
        LyDoHuy NVARCHAR(500) NULL,
        NgayHuy DATETIME NULL,
        NguoiHuy NVARCHAR(100) NULL,
        SoTienHoan DECIMAL(18,2) NOT NULL DEFAULT 0,
        LyDoDieuChinh NVARCHAR(500) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng DonHang.';
END
ELSE
BEGIN
    IF COL_LENGTH('DonHang', 'PhiVanChuyen') IS NULL
        ALTER TABLE DonHang ADD PhiVanChuyen DECIMAL(18,2) NOT NULL CONSTRAINT DF_DonHang_PhiVC DEFAULT 0;
    IF COL_LENGTH('DonHang', 'KhuVucGiaoHang') IS NULL
        ALTER TABLE DonHang ADD KhuVucGiaoHang NVARCHAR(50) NOT NULL CONSTRAINT DF_DonHang_KhuVuc DEFAULT N'Nội thành';
    IF COL_LENGTH('DonHang', 'MaNhanVien') IS NULL
        ALTER TABLE DonHang ADD MaNhanVien INT NULL;
    IF COL_LENGTH('DonHang', 'DaTruKho') IS NULL
        ALTER TABLE DonHang ADD DaTruKho BIT NOT NULL CONSTRAINT DF_DonHang_DaTruKho DEFAULT 0;
    IF COL_LENGTH('DonHang', 'SoTienDatCoc') IS NULL
        ALTER TABLE DonHang ADD SoTienDatCoc DECIMAL(18,2) NOT NULL CONSTRAINT DF_DonHang_SoTienDatCoc DEFAULT 0;
    IF COL_LENGTH('DonHang', 'DaThanhToan') IS NULL
        ALTER TABLE DonHang ADD DaThanhToan DECIMAL(18,2) NOT NULL CONSTRAINT DF_DonHang_DaThanhToan DEFAULT 0;
    IF COL_LENGTH('DonHang', 'HenGiaoNgayMai') IS NULL
        ALTER TABLE DonHang ADD HenGiaoNgayMai BIT NOT NULL CONSTRAINT DF_DonHang_HenGiaoNgayMai DEFAULT 0;
    IF COL_LENGTH('DonHang', 'NgayHenGiao') IS NULL
        ALTER TABLE DonHang ADD NgayHenGiao DATETIME NULL;
    IF COL_LENGTH('DonHang', 'QuyCachTinhPhi') IS NULL
        ALTER TABLE DonHang ADD QuyCachTinhPhi NVARCHAR(100) NULL;
    IF COL_LENGTH('DonHang', 'LyDoHuy') IS NULL
        ALTER TABLE DonHang ADD LyDoHuy NVARCHAR(500) NULL;
    IF COL_LENGTH('DonHang', 'NgayHuy') IS NULL
        ALTER TABLE DonHang ADD NgayHuy DATETIME NULL;
    IF COL_LENGTH('DonHang', 'NguoiHuy') IS NULL
        ALTER TABLE DonHang ADD NguoiHuy NVARCHAR(100) NULL;
    IF COL_LENGTH('DonHang', 'SoTienHoan') IS NULL
        ALTER TABLE DonHang ADD SoTienHoan DECIMAL(18,2) NOT NULL CONSTRAINT DF_DonHang_SoTienHoan DEFAULT 0;
    IF COL_LENGTH('DonHang', 'LyDoDieuChinh') IS NULL
        ALTER TABLE DonHang ADD LyDoDieuChinh NVARCHAR(500) NULL;
END
GO

-- 1.21. BẢNG ChiTietDonHang (Chi tiết mặt hàng trong đơn hàng)
IF OBJECT_ID('ChiTietDonHang', 'U') IS NULL
BEGIN
    CREATE TABLE ChiTietDonHang (
        MaChiTietDonHang INT IDENTITY(1,1) PRIMARY KEY,
        MaDonHang INT NOT NULL,
        MaSanPham INT NOT NULL,
        MaBienThe INT NULL,
        TenBienThe NVARCHAR(100) NULL,
        DonViTinh NVARCHAR(50) NULL,
        SoLuong INT NOT NULL,
        DonGia DECIMAL(18,2) NOT NULL,
        ThanhTien AS (CAST(SoLuong * DonGia AS DECIMAL(29,2)))
    );
    PRINT N'[TABLE] Đã tạo bảng ChiTietDonHang.';
END
ELSE
BEGIN
    IF COL_LENGTH('ChiTietDonHang', 'MaBienThe') IS NULL
        ALTER TABLE ChiTietDonHang ADD MaBienThe INT NULL;
    IF COL_LENGTH('ChiTietDonHang', 'TenBienThe') IS NULL
        ALTER TABLE ChiTietDonHang ADD TenBienThe NVARCHAR(100) NULL;
    IF COL_LENGTH('ChiTietDonHang', 'DonViTinh') IS NULL
        ALTER TABLE ChiTietDonHang ADD DonViTinh NVARCHAR(50) NULL;
END
GO

-- 1.22. BẢNG ThanhToan (Giao dịch thanh toán tiền mặt / chuyển khoản VietQR)
IF OBJECT_ID('ThanhToan', 'U') IS NULL
BEGIN
    CREATE TABLE ThanhToan (
        MaThanhToan INT IDENTITY(1,1) PRIMARY KEY,
        MaDonHang INT NOT NULL,
        PhuongThuc NVARCHAR(50) NOT NULL DEFAULT N'Tiền mặt',
        SoTien DECIMAL(18,2) NOT NULL,
        NgayThanhToan DATETIME NOT NULL DEFAULT GETDATE(),
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chưa thanh toán',
        MaNhanVien INT NULL
    );
    PRINT N'[TABLE] Đã tạo bảng ThanhToan.';
END
ELSE
BEGIN
    IF COL_LENGTH('ThanhToan', 'MaNhanVien') IS NULL
        ALTER TABLE ThanhToan ADD MaNhanVien INT NULL;
END
GO

-- 1.23. BẢNG GiaoHang (Điều phối giao vận, GPS, sự cố giao hàng & đối soát COD)
IF OBJECT_ID('GiaoHang', 'U') IS NULL
BEGIN
    CREATE TABLE GiaoHang (
        MaGiaoHang INT IDENTITY(1,1) PRIMARY KEY,
        MaDonHang INT NOT NULL,
        MaNhanVienGiao INT NULL,
        MaPhuongTien INT NULL,
        NgayGiao DATETIME NULL,
        NgayGiaoDuKien DATETIME NULL,
        ViDo FLOAT NULL,
        KinhDo FLOAT NULL,
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chờ nhận đơn',
        GhiChu NVARCHAR(500) NULL,
        HinhAnhXacNhan NVARCHAR(500) NULL,
        ThoiGianNhanDon DATETIME NULL,
        ThoiGianBanGiaoKho DATETIME NULL,
        ThoiGianLayHang DATETIME NULL,
        ThoiGianBatDauGiao DATETIME NULL,
        ThoiGianToiNoi DATETIME NULL,
        ThoiGianThuTien DATETIME NULL,
        SoTienThuThucTe DECIMAL(18,2) NULL,
        ThoiGianDoiSoat DATETIME NULL,
        NguoiDoiSoat NVARCHAR(100) NULL,
        TrangThaiDoiSoat NVARCHAR(50) NOT NULL DEFAULT N'Chưa đối soát',
        PhanLoaiSuCo NVARCHAR(100) NULL,
        LyDoThatBai NVARCHAR(500) NULL,
        SoLanGiaoThatBai INT NOT NULL DEFAULT 0,
        ThoiGianSuCo DATETIME NULL,
        MaNhanVienTuChoi INT NULL,
        TrangThaiXuLySuCo NVARCHAR(100) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng GiaoHang.';
END
ELSE
BEGIN
    IF COL_LENGTH('GiaoHang', 'MaPhuongTien') IS NULL
        ALTER TABLE GiaoHang ADD MaPhuongTien INT NULL;
    IF COL_LENGTH('GiaoHang', 'HinhAnhXacNhan') IS NULL
        ALTER TABLE GiaoHang ADD HinhAnhXacNhan NVARCHAR(500) NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianNhanDon') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianNhanDon DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianBanGiaoKho') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianBanGiaoKho DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianLayHang') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianLayHang DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianBatDauGiao') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianBatDauGiao DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianToiNoi') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianToiNoi DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianThuTien') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianThuTien DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'SoTienThuThucTe') IS NULL
        ALTER TABLE GiaoHang ADD SoTienThuThucTe DECIMAL(18,2) NULL;
    IF COL_LENGTH('GiaoHang', 'ThoiGianDoiSoat') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianDoiSoat DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'NguoiDoiSoat') IS NULL
        ALTER TABLE GiaoHang ADD NguoiDoiSoat NVARCHAR(100) NULL;
    IF COL_LENGTH('GiaoHang', 'TrangThaiDoiSoat') IS NULL
        ALTER TABLE GiaoHang ADD TrangThaiDoiSoat NVARCHAR(50) NOT NULL CONSTRAINT DF_GiaoHang_TrangThaiDoiSoat DEFAULT N'Chưa đối soát';
    IF COL_LENGTH('GiaoHang', 'PhanLoaiSuCo') IS NULL
        ALTER TABLE GiaoHang ADD PhanLoaiSuCo NVARCHAR(100) NULL;
    IF COL_LENGTH('GiaoHang', 'LyDoThatBai') IS NULL
        ALTER TABLE GiaoHang ADD LyDoThatBai NVARCHAR(500) NULL;
    IF COL_LENGTH('GiaoHang', 'SoLanGiaoThatBai') IS NULL
        ALTER TABLE GiaoHang ADD SoLanGiaoThatBai INT NOT NULL CONSTRAINT DF_GiaoHang_SoLanThatBai DEFAULT 0;
    IF COL_LENGTH('GiaoHang', 'ThoiGianSuCo') IS NULL
        ALTER TABLE GiaoHang ADD ThoiGianSuCo DATETIME NULL;
    IF COL_LENGTH('GiaoHang', 'MaNhanVienTuChoi') IS NULL
        ALTER TABLE GiaoHang ADD MaNhanVienTuChoi INT NULL;
    IF COL_LENGTH('GiaoHang', 'TrangThaiXuLySuCo') IS NULL
        ALTER TABLE GiaoHang ADD TrangThaiXuLySuCo NVARCHAR(100) NULL;
END
GO

-- 1.24. BẢNG DoiTra (Yêu cầu đổi / trả hàng)
IF OBJECT_ID('DoiTra', 'U') IS NULL
BEGIN
    CREATE TABLE DoiTra (
        MaDoiTra INT IDENTITY(1,1) PRIMARY KEY,
        MaDonHang INT NOT NULL,
        MaKhachHang INT NOT NULL,
        NgayYeuCau DATETIME NOT NULL DEFAULT GETDATE(),
        LyDo NVARCHAR(500) NOT NULL,
        TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chờ duyệt',
        GhiChu NVARCHAR(500) NULL,
        LoaiYeuCau NVARCHAR(50) NOT NULL DEFAULT N'Đổi hàng',
        PhuongAn NVARCHAR(100) NULL,
        HinhAnh NVARCHAR(500) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng DoiTra.';
END
ELSE
BEGIN
    IF COL_LENGTH('DoiTra', 'LoaiYeuCau') IS NULL
        ALTER TABLE DoiTra ADD LoaiYeuCau NVARCHAR(50) NOT NULL CONSTRAINT DF_DoiTra_LoaiYC DEFAULT N'Đổi hàng';
    IF COL_LENGTH('DoiTra', 'PhuongAn') IS NULL
        ALTER TABLE DoiTra ADD PhuongAn NVARCHAR(100) NULL;
    IF COL_LENGTH('DoiTra', 'HinhAnh') IS NULL
        ALTER TABLE DoiTra ADD HinhAnh NVARCHAR(500) NULL;
END
GO

-- 1.25. BẢNG ChiTietDoiTra (Chi tiết sản phẩm đổi trả)
IF OBJECT_ID('ChiTietDoiTra', 'U') IS NULL
BEGIN
    CREATE TABLE ChiTietDoiTra (
        MaChiTietDoiTra INT IDENTITY(1,1) PRIMARY KEY,
        MaDoiTra INT NOT NULL,
        MaSanPham INT NOT NULL,
        MaBienThe INT NULL,
        SoLuong INT NOT NULL
    );
    PRINT N'[TABLE] Đã tạo bảng ChiTietDoiTra.';
END
ELSE
BEGIN
    IF COL_LENGTH('ChiTietDoiTra', 'MaBienThe') IS NULL
        ALTER TABLE ChiTietDoiTra ADD MaBienThe INT NULL;
END
GO

-- 1.26. BẢNG DanhGia (Đánh giá và phản hồi của khách hàng theo đơn hàng)
IF OBJECT_ID('DanhGia', 'U') IS NULL
BEGIN
    CREATE TABLE DanhGia (
        MaDanhGia INT IDENTITY(1,1) PRIMARY KEY,
        MaSanPham INT NOT NULL,
        MaKhachHang INT NOT NULL,
        MaDonHang INT NOT NULL,
        SoSao INT NOT NULL,
        NoiDung NVARCHAR(1000) NULL,
        NgayDanhGia DATETIME NOT NULL DEFAULT GETDATE(),
        TrangThai BIT NOT NULL DEFAULT 1,
        CONSTRAINT CK_DanhGia_SoSao CHECK (SoSao >= 1 AND SoSao <= 5)
    );
    PRINT N'[TABLE] Đã tạo bảng DanhGia.';
END
ELSE
BEGIN
    IF COL_LENGTH('DanhGia', 'MaDonHang') IS NULL
        ALTER TABLE DanhGia ADD MaDonHang INT NOT NULL CONSTRAINT DF_DanhGia_MaDonHang DEFAULT 1;
    IF COL_LENGTH('DanhGia', 'TrangThai') IS NULL
        ALTER TABLE DanhGia ADD TrangThai BIT NOT NULL CONSTRAINT DF_DanhGia_TrangThai DEFAULT 1;
END
GO

-- 1.27. BẢNG QuyDoiDonVi (Quy đổi đơn vị tính hỗ trợ bán lẻ linh hoạt: Bao -> Kg, Cây -> Mét, Thùng -> Lít)
IF OBJECT_ID('QuyDoiDonVi', 'U') IS NULL
BEGIN
    CREATE TABLE QuyDoiDonVi (
        MaQuyDoi INT IDENTITY(1,1) PRIMARY KEY,
        MaSanPham INT NOT NULL,
        TenDonViQuyDoi NVARCHAR(50) NOT NULL,
        TenDonViGoc NVARCHAR(50) NOT NULL,
        HeSoQuyDoi DECIMAL(18,4) NOT NULL,
        GiaBanQuyDoi DECIMAL(18,2) NOT NULL,
        GhiChu NVARCHAR(255) NULL,
        TrangThai BIT NOT NULL DEFAULT 1
    );
    PRINT N'[TABLE] Đã tạo bảng QuyDoiDonVi.';
END
GO

-- 1.28. BẢNG BienDongTonKho (Lịch sử biến động xuất, nhập và tồn kho từng ngày)
IF OBJECT_ID('BienDongTonKho', 'U') IS NULL
BEGIN
    CREATE TABLE BienDongTonKho (
        MaBienDong INT IDENTITY(1,1) PRIMARY KEY,
        Ngay DATE NOT NULL DEFAULT CAST(GETDATE() AS DATE),
        MaSanPham INT NOT NULL,
        MaBienThe INT NULL,
        TonDauNgay INT NOT NULL DEFAULT 0,
        NhapTrongNgay INT NOT NULL DEFAULT 0,
        XuatTrongNgay INT NOT NULL DEFAULT 0,
        BienDong INT NOT NULL DEFAULT 0,
        TonCuoiNgay INT NOT NULL DEFAULT 0,
        GhiChu NVARCHAR(255) NULL
    );
    PRINT N'[TABLE] Đã tạo bảng BienDongTonKho.';
END
GO

-- 1.29. BẢNG XacThucOTP (Xác thực mã OTP phục hồi mật khẩu và đăng nhập)
IF OBJECT_ID('XacThucOTP', 'U') IS NULL
BEGIN
    CREATE TABLE XacThucOTP (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Email NVARCHAR(100) NOT NULL,
        MaOTP NVARCHAR(10) NOT NULL,
        ThoiGianHetHan DATETIME NOT NULL,
        DaSuDung BIT NOT NULL DEFAULT 0,
        NgayTao DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT N'[TABLE] Đã tạo bảng XacThucOTP.';
END
GO

-- 1.30. BẢNG CauHinhThanhToan (Cấu hình tài khoản ngân hàng & VietQR động)
IF OBJECT_ID('CauHinhThanhToan', 'U') IS NULL
BEGIN
    CREATE TABLE CauHinhThanhToan (
        MaCauHinh INT IDENTITY(1,1) PRIMARY KEY,
        TenNganHang NVARCHAR(100) NOT NULL,
        SoTaiKhoan NVARCHAR(50) NOT NULL,
        ChuTaiKhoan NVARCHAR(100) NOT NULL,
        HinhAnhQR NVARCHAR(500) NULL,
        MaQRDuPhong NVARCHAR(500) NULL,
        CuPhapNoiDung NVARCHAR(200) NULL,
        GhiChuHuongDan NVARCHAR(500) NULL,
        NgayCapNhat DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT N'[TABLE] Đã tạo bảng CauHinhThanhToan.';
END
GO

-- ===============================================================================
-- PHẦN 2: THIẾT LẬP RÀNG BUỘC KHÓA NGOẠI (FOREIGN KEYS) AN TOÀN
-- ===============================================================================

-- QuyCachKyThuat -> DanhMuc
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_QuyCachKyThuat_DanhMuc')
    ALTER TABLE QuyCachKyThuat ADD CONSTRAINT FK_QuyCachKyThuat_DanhMuc FOREIGN KEY (MaDanhMuc) REFERENCES DanhMuc(MaDanhMuc);

-- SanPham -> DanhMuc / QuyCachKyThuat
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_SanPham_DanhMuc')
    ALTER TABLE SanPham ADD CONSTRAINT FK_SanPham_DanhMuc FOREIGN KEY (MaDanhMuc) REFERENCES DanhMuc(MaDanhMuc);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_SanPham_QuyCachKyThuat')
    ALTER TABLE SanPham ADD CONSTRAINT FK_SanPham_QuyCachKyThuat FOREIGN KEY (MaQuyCach) REFERENCES QuyCachKyThuat(MaQuyCach);

-- BienTheSanPham -> SanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_BienTheSanPham_SanPham')
    ALTER TABLE BienTheSanPham ADD CONSTRAINT FK_BienTheSanPham_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

-- GiaBan -> SanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_GiaBan_SanPham')
    ALTER TABLE GiaBan ADD CONSTRAINT FK_GiaBan_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

-- KhuyenMai -> ChienDichKhuyenMai / DanhMuc
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_KhuyenMai_ChienDich')
    ALTER TABLE KhuyenMai ADD CONSTRAINT FK_KhuyenMai_ChienDich FOREIGN KEY (MaChienDich) REFERENCES ChienDichKhuyenMai(MaChienDich);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_KhuyenMai_DanhMucApDung')
    ALTER TABLE KhuyenMai ADD CONSTRAINT FK_KhuyenMai_DanhMucApDung FOREIGN KEY (MaDanhMucApDung) REFERENCES DanhMuc(MaDanhMuc);

-- SanPham_KhuyenMai -> SanPham / KhuyenMai
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_SPKM_SanPham')
    ALTER TABLE SanPham_KhuyenMai ADD CONSTRAINT FK_SPKM_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_SPKM_KhuyenMai')
    ALTER TABLE SanPham_KhuyenMai ADD CONSTRAINT FK_SPKM_KhuyenMai FOREIGN KEY (MaKhuyenMai) REFERENCES KhuyenMai(MaKhuyenMai);

-- TaiKhoan -> KhachHang / NhanVien
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_TaiKhoan_KhachHang')
    ALTER TABLE TaiKhoan ADD CONSTRAINT FK_TaiKhoan_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_TaiKhoan_NhanVien')
    ALTER TABLE TaiKhoan ADD CONSTRAINT FK_TaiKhoan_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES NhanVien(MaNhanVien);

-- NhaCungCap_SanPham -> NhaCungCap / SanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_NCCSP_NhaCungCap')
    ALTER TABLE NhaCungCap_SanPham ADD CONSTRAINT FK_NCCSP_NhaCungCap FOREIGN KEY (MaNhaCungCap) REFERENCES NhaCungCap(MaNhaCungCap);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_NCCSP_SanPham')
    ALTER TABLE NhaCungCap_SanPham ADD CONSTRAINT FK_NCCSP_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

-- PhieuNhap -> NhaCungCap / NhanVien
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PhieuNhap_NCC')
    ALTER TABLE PhieuNhap ADD CONSTRAINT FK_PhieuNhap_NCC FOREIGN KEY (MaNhaCungCap) REFERENCES NhaCungCap(MaNhaCungCap);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PhieuNhap_NhanVien')
    ALTER TABLE PhieuNhap ADD CONSTRAINT FK_PhieuNhap_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES NhanVien(MaNhanVien);

-- ChiTietPhieuNhap -> PhieuNhap / SanPham / BienTheSanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTPN_PhieuNhap')
    ALTER TABLE ChiTietPhieuNhap ADD CONSTRAINT FK_CTPN_PhieuNhap FOREIGN KEY (MaPhieuNhap) REFERENCES PhieuNhap(MaPhieuNhap);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTPN_SanPham')
    ALTER TABLE ChiTietPhieuNhap ADD CONSTRAINT FK_CTPN_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTPN_BienThe')
    ALTER TABLE ChiTietPhieuNhap ADD CONSTRAINT FK_CTPN_BienThe FOREIGN KEY (MaBienThe) REFERENCES BienTheSanPham(MaBienThe);

-- BienBanSuCoNhap -> PhieuNhap / SanPham / NhanVien
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_BienBanSuCoNhap_PhieuNhap')
    ALTER TABLE BienBanSuCoNhap ADD CONSTRAINT FK_BienBanSuCoNhap_PhieuNhap FOREIGN KEY (MaPhieuNhap) REFERENCES PhieuNhap(MaPhieuNhap) ON DELETE CASCADE;

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_BienBanSuCoNhap_SanPham')
    ALTER TABLE BienBanSuCoNhap ADD CONSTRAINT FK_BienBanSuCoNhap_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_BienBanSuCoNhap_NhanVien')
    ALTER TABLE BienBanSuCoNhap ADD CONSTRAINT FK_BienBanSuCoNhap_NhanVien FOREIGN KEY (MaNhanVienLap) REFERENCES NhanVien(MaNhanVien);

-- CongNoNCC -> NhaCungCap / PhieuNhap
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CongNoNCC_NhaCungCap')
    ALTER TABLE CongNoNCC ADD CONSTRAINT FK_CongNoNCC_NhaCungCap FOREIGN KEY (MaNhaCungCap) REFERENCES NhaCungCap(MaNhaCungCap);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CongNoNCC_PhieuNhap')
    ALTER TABLE CongNoNCC ADD CONSTRAINT FK_CongNoNCC_PhieuNhap FOREIGN KEY (MaPhieuNhap) REFERENCES PhieuNhap(MaPhieuNhap);

-- DonHang -> KhachHang / NhanVien
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DonHang_KhachHang')
    ALTER TABLE DonHang ADD CONSTRAINT FK_DonHang_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DonHang_NhanVien')
    ALTER TABLE DonHang ADD CONSTRAINT FK_DonHang_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES NhanVien(MaNhanVien);

-- ChiTietDonHang -> DonHang / SanPham / BienTheSanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTDH_DonHang')
    ALTER TABLE ChiTietDonHang ADD CONSTRAINT FK_CTDH_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTDH_SanPham')
    ALTER TABLE ChiTietDonHang ADD CONSTRAINT FK_CTDH_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTDH_BienThe')
    ALTER TABLE ChiTietDonHang ADD CONSTRAINT FK_CTDH_BienThe FOREIGN KEY (MaBienThe) REFERENCES BienTheSanPham(MaBienThe);

-- ThanhToan -> DonHang / NhanVien
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_ThanhToan_DonHang')
    ALTER TABLE ThanhToan ADD CONSTRAINT FK_ThanhToan_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_ThanhToan_NhanVien')
    ALTER TABLE ThanhToan ADD CONSTRAINT FK_ThanhToan_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES NhanVien(MaNhanVien);

-- GiaoHang -> DonHang / NhanVien / PhuongTien
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_GiaoHang_DonHang')
    ALTER TABLE GiaoHang ADD CONSTRAINT FK_GiaoHang_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_GiaoHang_NhanVien')
    ALTER TABLE GiaoHang ADD CONSTRAINT FK_GiaoHang_NhanVien FOREIGN KEY (MaNhanVienGiao) REFERENCES NhanVien(MaNhanVien);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_GiaoHang_PhuongTien')
    ALTER TABLE GiaoHang ADD CONSTRAINT FK_GiaoHang_PhuongTien FOREIGN KEY (MaPhuongTien) REFERENCES PhuongTien(MaPhuongTien);

-- DoiTra -> DonHang / KhachHang
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DoiTra_DonHang')
    ALTER TABLE DoiTra ADD CONSTRAINT FK_DoiTra_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DoiTra_KhachHang')
    ALTER TABLE DoiTra ADD CONSTRAINT FK_DoiTra_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang);

-- ChiTietDoiTra -> DoiTra / SanPham / BienTheSanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTDT_DoiTra')
    ALTER TABLE ChiTietDoiTra ADD CONSTRAINT FK_CTDT_DoiTra FOREIGN KEY (MaDoiTra) REFERENCES DoiTra(MaDoiTra);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTDT_SanPham')
    ALTER TABLE ChiTietDoiTra ADD CONSTRAINT FK_CTDT_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CTDT_BienThe')
    ALTER TABLE ChiTietDoiTra ADD CONSTRAINT FK_CTDT_BienThe FOREIGN KEY (MaBienThe) REFERENCES BienTheSanPham(MaBienThe);

-- DanhGia -> SanPham / KhachHang / DonHang
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DanhGia_SanPham')
    ALTER TABLE DanhGia ADD CONSTRAINT FK_DanhGia_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DanhGia_KhachHang')
    ALTER TABLE DanhGia ADD CONSTRAINT FK_DanhGia_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES KhachHang(MaKhachHang);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DanhGia_DonHang')
    ALTER TABLE DanhGia ADD CONSTRAINT FK_DanhGia_DonHang FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang);

-- QuyDoiDonVi -> SanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_QDDV_SanPham')
    ALTER TABLE QuyDoiDonVi ADD CONSTRAINT FK_QDDV_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

-- BienDongTonKho -> SanPham / BienTheSanPham
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_BienDongTonKho_SanPham')
    ALTER TABLE BienDongTonKho ADD CONSTRAINT FK_BienDongTonKho_SanPham FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham);

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_BienDongTonKho_BienThe')
    ALTER TABLE BienDongTonKho ADD CONSTRAINT FK_BienDongTonKho_BienThe FOREIGN KEY (MaBienThe) REFERENCES BienTheSanPham(MaBienThe);
GO

-- ===============================================================================
-- PHẦN 3: TẠO CHỈ MỤC TỐI ƯU HIỆU NĂNG (INDEXES NFR < 1.5S)
-- ===============================================================================

-- 3.1. Chỉ mục Tài khoản
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TaiKhoan_TenDangNhap' AND object_id = OBJECT_ID('TaiKhoan'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_TaiKhoan_TenDangNhap ON TaiKhoan(TenDangNhap);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TaiKhoan_VaiTro' AND object_id = OBJECT_ID('TaiKhoan'))
    CREATE NONCLUSTERED INDEX IX_TaiKhoan_VaiTro ON TaiKhoan(VaiTro);

-- 3.2. Chỉ mục Chiến dịch & Khuyến mãi
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChienDichKhuyenMai_HieuLuc' AND object_id = OBJECT_ID('ChienDichKhuyenMai'))
    CREATE NONCLUSTERED INDEX IX_ChienDichKhuyenMai_HieuLuc ON ChienDichKhuyenMai(TrangThai, NgayBatDau, NgayKetThuc);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KhuyenMai_HieuLuc' AND object_id = OBJECT_ID('KhuyenMai'))
    CREATE NONCLUSTERED INDEX IX_KhuyenMai_HieuLuc ON KhuyenMai(TrangThai, TuNgay, DenNgay);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KhuyenMai_ChienDich' AND object_id = OBJECT_ID('KhuyenMai'))
    CREATE NONCLUSTERED INDEX IX_KhuyenMai_ChienDich ON KhuyenMai(MaChienDich, TrangThai, TuNgay, DenNgay);

-- 3.3. Chỉ mục Quy cách kỹ thuật
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_QuyCachKyThuat_DanhMuc' AND object_id = OBJECT_ID('QuyCachKyThuat'))
    CREATE NONCLUSTERED INDEX IX_QuyCachKyThuat_DanhMuc ON QuyCachKyThuat(MaDanhMuc, TrangThai);

-- 3.4. Chỉ mục Sản phẩm, Biến thể & Giá
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SanPham_DanhMuc' AND object_id = OBJECT_ID('SanPham'))
    CREATE NONCLUSTERED INDEX IX_SanPham_DanhMuc ON SanPham(MaDanhMuc);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SanPham_QuyCach' AND object_id = OBJECT_ID('SanPham'))
    CREATE NONCLUSTERED INDEX IX_SanPham_QuyCach ON SanPham(MaQuyCach);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SanPham_TrangThai_DanhMuc' AND object_id = OBJECT_ID('SanPham'))
    CREATE NONCLUSTERED INDEX IX_SanPham_TrangThai_DanhMuc ON SanPham(TrangThai, MaDanhMuc) 
    INCLUDE (TenSanPham, DonViTinh, SoLuongTon, HinhAnh, ChoPhepBanLe, ApDungGioiHan);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BienThe_SanPham' AND object_id = OBJECT_ID('BienTheSanPham'))
    CREATE NONCLUSTERED INDEX IX_BienThe_SanPham ON BienTheSanPham(MaSanPham);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GiaBan_SanPham' AND object_id = OBJECT_ID('GiaBan'))
    CREATE NONCLUSTERED INDEX IX_GiaBan_SanPham ON GiaBan(MaSanPham);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GiaBan_SanPham_HieuLuc' AND object_id = OBJECT_ID('GiaBan'))
    CREATE NONCLUSTERED INDEX IX_GiaBan_SanPham_HieuLuc ON GiaBan(MaSanPham, TrangThai, TuNgay, DenNgay);

-- 3.5. Chỉ mục Đơn hàng & Chi tiết đơn hàng
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DonHang_KhachHang' AND object_id = OBJECT_ID('DonHang'))
    CREATE NONCLUSTERED INDEX IX_DonHang_KhachHang ON DonHang(MaKhachHang);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DonHang_TrangThai' AND object_id = OBJECT_ID('DonHang'))
    CREATE NONCLUSTERED INDEX IX_DonHang_TrangThai ON DonHang(TrangThai);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DonHang_MaKhachHang_NgayDat' AND object_id = OBJECT_ID('DonHang'))
    CREATE NONCLUSTERED INDEX IX_DonHang_MaKhachHang_NgayDat ON DonHang(MaKhachHang, NgayDat DESC) 
    INCLUDE (TrangThai, TongTien, DaTruKho);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChiTietDonHang_DonHang' AND object_id = OBJECT_ID('ChiTietDonHang'))
    CREATE NONCLUSTERED INDEX IX_ChiTietDonHang_DonHang ON ChiTietDonHang(MaDonHang);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChiTietDonHang_SanPham' AND object_id = OBJECT_ID('ChiTietDonHang'))
    CREATE NONCLUSTERED INDEX IX_ChiTietDonHang_SanPham ON ChiTietDonHang(MaSanPham);

-- 3.6. Chỉ mục Giao hàng & Đội xe
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GiaoHang_DonHang' AND object_id = OBJECT_ID('GiaoHang'))
    CREATE NONCLUSTERED INDEX IX_GiaoHang_DonHang ON GiaoHang(MaDonHang);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GiaoHang_NhanVien' AND object_id = OBJECT_ID('GiaoHang'))
    CREATE NONCLUSTERED INDEX IX_GiaoHang_NhanVien ON GiaoHang(MaNhanVienGiao);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GiaoHang_TrangThai' AND object_id = OBJECT_ID('GiaoHang'))
    CREATE NONCLUSTERED INDEX IX_GiaoHang_TrangThai ON GiaoHang(TrangThai);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GiaoHang_TrangThai_NhanVien' AND object_id = OBJECT_ID('GiaoHang'))
    CREATE NONCLUSTERED INDEX IX_GiaoHang_TrangThai_NhanVien ON GiaoHang(TrangThai, MaNhanVienGiao);

-- 3.7. Chỉ mục Phiếu nhập & Nghiệm thu & Công nợ
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuNhap_TrangThai_Ngay' AND object_id = OBJECT_ID('PhieuNhap'))
    CREATE NONCLUSTERED INDEX IX_PhieuNhap_TrangThai_Ngay ON PhieuNhap(TrangThai, NgayNhap DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChiTietPhieuNhap_PhieuNhap' AND object_id = OBJECT_ID('ChiTietPhieuNhap'))
    CREATE NONCLUSTERED INDEX IX_ChiTietPhieuNhap_PhieuNhap ON ChiTietPhieuNhap(MaPhieuNhap);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongNoNCC_NCC_TrangThai' AND object_id = OBJECT_ID('CongNoNCC'))
    CREATE NONCLUSTERED INDEX IX_CongNoNCC_NCC_TrangThai ON CongNoNCC(MaNhaCungCap, TrangThai);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BienBanSuCoNhap_PhieuNhap' AND object_id = OBJECT_ID('BienBanSuCoNhap'))
    CREATE NONCLUSTERED INDEX IX_BienBanSuCoNhap_PhieuNhap ON BienBanSuCoNhap(MaPhieuNhap);

-- 3.8. Chỉ mục Đánh giá, Biến động tồn kho & Xác thực OTP
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DanhGia_SanPham_TrangThai' AND object_id = OBJECT_ID('DanhGia'))
    CREATE NONCLUSTERED INDEX IX_DanhGia_SanPham_TrangThai ON DanhGia(MaSanPham, TrangThai);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BienDongTonKho_Ngay_SP' AND object_id = OBJECT_ID('BienDongTonKho'))
    CREATE NONCLUSTERED INDEX IX_BienDongTonKho_Ngay_SP ON BienDongTonKho(Ngay, MaSanPham);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_XacThucOTP_Email_HetHan' AND object_id = OBJECT_ID('XacThucOTP'))
    CREATE NONCLUSTERED INDEX IX_XacThucOTP_Email_HetHan ON XacThucOTP(Email, ThoiGianHetHan, DaSuDung);
GO

-- ===============================================================================
-- PHẦN 4: NẠP DỮ LIỆU KHỞI TẠO CHUẨN HÓA (SEED DATA IDEMPOTENT)
-- ===============================================================================

-- 4.1. SEED DanhMuc (7 danh mục cốt lõi VLXD)
SET IDENTITY_INSERT DanhMuc ON;
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 1)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (1, N'Xi măng', N'Các loại xi măng xây dựng, tô trát cao cấp', N'/Content/images/category/xi-mang.jpg', 1);
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 2)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (2, N'Cát xây dựng', N'Cát tô, cát xây, cát bê tông chất lượng', N'/Content/images/category/cat-xay-dung.jpg', 1);
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 3)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (3, N'Đá xây dựng', N'Đá 1x2, đá 4x6, đá mi tô trát', N'/Content/images/category/da-xay-dung.jpg', 1);
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 4)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (4, N'Gạch xây dựng', N'Gạch ống, gạch thẻ, gạch block, gạch bê tông', N'/Content/images/category/gach-xay.jpg', 1);
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 5)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (5, N'Sắt thép xây dựng', N'Thép cuộn, thép cây Pomina, Hòa Phát, Việt Nhật', N'/Content/images/category/sat-thep.jpg', 1);
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 6)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (6, N'Sơn & Chống thấm', N'Sơn nội thất, ngoại thất, chất chống thấm cao cấp', N'/Content/images/category/son-chong-tham.jpg', 1);
IF NOT EXISTS (SELECT 1 FROM DanhMuc WHERE MaDanhMuc = 7)
    INSERT INTO DanhMuc (MaDanhMuc, TenDanhMuc, MoTa, HinhAnh, TrangThai) VALUES
    (7, N'Ống nước & Phụ kiện', N'Ống nhựa PVC, PPR, Bình Minh, Hoa Sen', N'/Content/images/category/ong-nuoc.jpg', 1);
SET IDENTITY_INSERT DanhMuc OFF;
GO

-- 4.2. SEED DonViTinh (20 đơn vị chuẩn hóa)
DECLARE @SeedUnits TABLE (TenDonVi NVARCHAR(50), MoTa NVARCHAR(200), LaMacDinh BIT);
INSERT INTO @SeedUnits (TenDonVi, MoTa, LaMacDinh) VALUES
(N'kg', N'Kilôgam (trọng lượng)', 1),
(N'tấn', N'Tấn (1.000 kg)', 1),
(N'bao', N'Bao đóng gói (xi măng, keo, bột trét)', 1),
(N'viên', N'Viên (gạch xây, gạch lát, ngói)', 1),
(N'm', N'Mét dài (dây, ống, thép)', 1),
(N'm²', N'Mét vuông (gạch ốp lát, tấm)', 1),
(N'm³', N'Mét khối / Khối (cát, đá, bê tông)', 1),
(N'lít', N'Lít (sơn, dung môi, phụ gia lỏng)', 1),
(N'thùng', N'Thùng (sơn 18L, gạch đóng thùng, keo)', 1),
(N'bộ', N'Bộ phụ kiện / thiết bị hoàn chỉnh', 1),
(N'cuộn', N'Cuộn (thép cuộn, dây điện, màng chống thấm)', 1),
(N'tấm', N'Tấm (tôn, thạch cao, cemboard)', 1),
(N'cây', N'Cây (thép cây 11.7m, ống nhựa 4m)', 1),
(N'hộp', N'Hộp (đinh, vít, phụ kiện, gạch hộp)', 1),
(N'chai', N'Chai / Lọ (keo dán ống, silicon)', 1),
(N'cái', N'Cái / Chiếc (van, co, tê, phụ kiện lẻ)', 1),
(N'thanh', N'Thanh (xà gồ, thép hình, nẹp)', 1),
(N'lon', N'Lon (sơn 1L, sơn 5L, keo)', 1),
(N'bịch', N'Bịch / Túi đóng lẻ', 1),
(N'xe', N'Chuyến xe ben (cát, đá nguyên xe)', 1);

INSERT INTO DonViTinh (TenDonVi, MoTa, LaMacDinh, TrangThai)
SELECT u.TenDonVi, u.MoTa, u.LaMacDinh, 1
FROM @SeedUnits u
WHERE NOT EXISTS (
    SELECT 1 FROM DonViTinh d WHERE LOWER(LTRIM(RTRIM(d.TenDonVi))) = LOWER(LTRIM(RTRIM(u.TenDonVi)))
);
GO

-- 4.3. SEED QuyCachKyThuat (Quy cách chuẩn cho 7 danh mục)
DECLARE @SeedSpecs TABLE (MaDanhMuc INT NULL, TenQuyCach NVARCHAR(150), MoTa NVARCHAR(300));
INSERT INTO @SeedSpecs (MaDanhMuc, TenQuyCach, MoTa) VALUES
(1, N'PCB30 - Bao 50 kg', N'Xi măng pooclăng hỗn hợp mác PCB30, bao 50 kg'),
(1, N'PCB40 - Bao 50 kg', N'Xi măng pooclăng hỗn hợp cường độ cao PCB40, bao 50 kg'),
(1, N'Xi măng xây tô - Bao 50 kg', N'Xi măng chuyên dụng xây tô tường'),
(1, N'Xi măng trắng - Bao 40 kg', N'Xi măng trắng trang trí / chà ron'),
(2, N'Cát vàng hạt lớn (Đổ bê tông)', N'Cát sạch mô-đun lớn 2.0 - 3.3 mm'),
(2, N'Cát xây tô hạt mịn', N'Cát hạt vừa/mịn chuyên xây gạch và tô trát'),
(2, N'Cát san lấp', N'Cát nền san lấp mặt bằng công trình'),
(2, N'Đóng bao 50 kg', N'Cát đóng bao tiện giao lẻ / sửa chữa nhỏ'),
(3, N'Đá 1x2 (10x20 mm)', N'Đá dăm tiêu chuẩn đổ bê tông cột, dầm, sàn'),
(3, N'Đá 4x6 (40x60 mm)', N'Đá hộc dăm gia cố nền móng công trình'),
(3, N'Đá mi bụi / mi sàng', N'Đá mạt làm gạch block hoặc rải nền'),
(3, N'Đá 0x4 (Cấp phối)', N'Đá cấp phối làm đường và nền nhà xưởng'),
(4, N'Gạch Tuynel 4 lỗ (8x8x18 cm)', N'Gạch đất sét nung truyền thống 4 lỗ'),
(4, N'Gạch thẻ đặc (4x8x18 cm)', N'Gạch đặc chịu lực xây móng, trụ, hố ga'),
(4, N'Gạch Block không nung (9x19x39 cm)', N'Gạch xi măng cốt liệu cách âm tốt'),
(4, N'Gạch men lát nền 60x60 cm', N'Gạch lát nền kích thước 600x600 mm'),
(4, N'Gạch ốp tường 30x60 cm', N'Gạch men ốp tường kích thước 300x600 mm'),
(4, N'Gạch lát sân 40x40 cm', N'Gạch chống trơn kích thước 400x400 mm'),
(5, N'Phi 6 (D6) - Cuộn', N'Thép tròn trơn đường kính 6 mm dạng cuộn'),
(5, N'Phi 8 (D8) - Cuộn', N'Thép tròn trơn đường kính 8 mm dạng cuộn'),
(5, N'Phi 10 (D10) - Cây 11.7 m', N'Thép thanh vằn đường kính 10 mm dài 11.7 m'),
(5, N'Phi 12 (D12) - Cây 11.7 m', N'Thép thanh vằn đường kính 12 mm dài 11.7 m'),
(5, N'Phi 16 (D16) - Cây 11.7 m', N'Thép thanh vằn đường kính 16 mm dài 11.7 m'),
(5, N'Thép hộp 40x80 mm - Cây 6 m', N'Thép hộp mạ kẽm làm xà gồ / khung mái'),
(6, N'Thùng 18 L', N'Thùng sơn dung tích lớn 18 lít'),
(6, N'Lon 5 L', N'Lon sơn dung tích 5 lít'),
(6, N'Lon 1 L', N'Lon sơn dung tích 1 lít dặm vá / trang trí'),
(6, N'Bao / Thùng 20 kg', N'Chống thấm hoặc bột trét quy cách 20 kg'),
(7, N'Phi 21 - Cây 4 m', N'Ống uPVC đường kính ngoài 21 mm, dài 4 m'),
(7, N'Phi 27 - Cây 4 m', N'Ống uPVC đường kính ngoài 27 mm, dài 4 m'),
(7, N'Phi 34 - Cây 4 m', N'Ống uPVC đường kính ngoài 34 mm, dài 4 m'),
(7, N'Phi 60 - Cây 4 m', N'Ống uPVC thoát nước đường kính 60 mm, dài 4 m'),
(7, N'Phụ kiện Co / Tê / Nối PVC', N'Phụ kiện nối ống đa quy cách tiêu chuẩn');

INSERT INTO QuyCachKyThuat (MaDanhMuc, TenQuyCach, MoTa, TrangThai)
SELECT s.MaDanhMuc, s.TenQuyCach, s.MoTa, 1
FROM @SeedSpecs s
WHERE NOT EXISTS (
    SELECT 1 FROM QuyCachKyThuat q
    WHERE ISNULL(q.MaDanhMuc, 0) = ISNULL(s.MaDanhMuc, 0)
      AND LOWER(LTRIM(RTRIM(q.TenQuyCach))) = LOWER(LTRIM(RTRIM(s.TenQuyCach)))
);
GO

-- 4.4. SEED ChienDichKhuyenMai (Chiến dịch cha năm 2026)
SET IDENTITY_INSERT ChienDichKhuyenMai ON;
IF NOT EXISTS (SELECT 1 FROM ChienDichKhuyenMai WHERE MaChienDich = 1)
    INSERT INTO ChienDichKhuyenMai (MaChienDich, TenChienDich, MoTa, NgayBatDau, NgayKetThuc, TrangThai, NgayTao)
    VALUES (
        1,
        N'Chiến dịch Khuyến mãi Vật liệu Xây dựng 2026',
        N'Chiến dịch tổng hợp các ưu đãi xi măng, sắt thép, sơn và đơn hàng công trình năm 2026.',
        '2026-01-01',
        '2026-12-31 23:59:59',
        1,
        GETDATE()
    );
SET IDENTITY_INSERT ChienDichKhuyenMai OFF;
GO

-- 4.5. SEED SanPham (17 mặt hàng chủ lực đầy đủ quy cách, bán lẻ & tồn kho)
SET IDENTITY_INSERT SanPham ON;
IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 1)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (1, 1, N'Xi măng Hà Tiên Đa Dụng (50kg)', N'Bao', 2, N'PCB40 - Bao 50 kg', N'Xi măng Hà Tiên Đa Dụng dùng cho đổ bê tông, tô trát tường.', N'./Content/images/products/xi-mang-ha-tien.jpg', 592, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 2)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (2, 1, N'Xi măng Nghi Sơn PCB40 (50kg)', N'Bao', 2, N'PCB40 - Bao 50 kg', N'Xi măng Nghi Sơn chịu mặn, độ bền cao cho công trình dầm móng.', N'./Content/images/products/xi-mang-nghi-son.jpg', 349, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 3)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (3, 1, N'Xi măng Insee Wall Master (50kg)', N'Bao', 3, N'Xi măng xây tô - Bao 50 kg', N'Xi măng chuyên tô trát chống nứt bề mặt hiệu quả.', N'./Content/images/products/xi-mang-insee.jpg', 194, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 4)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (4, 2, N'Cát vàng đổ bê tông loại 1', N'Khối (m³)', 5, N'Cát vàng hạt lớn (Đổ bê tông)', N'Cát hạt to, sạch không lẫn tạp chất, phù hợp đổ bê tông tươi.', N'./Content/images/products/cat-vang.jpg', 120, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 5)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (5, 2, N'Cát tô trát tường sạch', N'Khối (m³)', 6, N'Cát xây tô hạt mịn', N'Cát mịn dùng tô trát bề mặt tường mịn đẹp.', N'./Content/images/products/cat-to.jpg', 250, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 6)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (6, 3, N'Đá 1x2 xanh Đồng Nai', N'Khối (m³)', 9, N'Đá 1x2 (10x20 mm)', N'Đá 1x2 dùng làm bê tông sàn, dầm móng công trình.', N'./Content/images/products/da-1x2.jpg', 100, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 7)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (7, 3, N'Đá 4x6 lót móng', N'Khối (m³)', 10, N'Đá 4x6 (40x60 mm)', N'Đá 4x6 kiên cố dùng làm lớp lót móng nhà.', N'./Content/images/products/da-4x6.jpg', 80, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 8)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (8, 4, N'Gạch ống 4 lỗ Bình Dương 8x8x18', N'Viên', 13, N'Gạch Tuynel 4 lỗ (8x8x18 cm)', N'Gạch nung 4 lỗ kích thước chuẩn 8x8x18cm.', N'./Content/images/products/gach-4-lo.jpg', 49897, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 9)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (9, 4, N'Gạch đẻn 2 lỗ chịu lực', N'Viên', 14, N'Gạch thẻ đặc (4x8x18 cm)', N'Gạch đặc 2 lỗ độ nung cao chịu lực tốt.', N'./Content/images/products/gach-2-lo.jpg', 29950, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 10)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (10, 4, N'Gạch Block siêu nhẹ 600x200x100mm', N'Viên', 15, N'Gạch Block không nung (9x19x39 cm)', N'Gạch bê tông khí chưng áp chống nóng, cách âm.', N'./Content/images/products/gach-block.jpg', 5000, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 11)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (11, 5, N'Thép vằn Hòa Phát D10 (Cây 11.7m)', N'Cây', 21, N'Phi 10 (D10) - Cây 11.7 m', N'Thép phi 10 Hòa Phát tiêu chuẩn CB300V.', N'./Content/images/products/thep-hoa-phat-d10.jpg', 799, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 12)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (12, 5, N'Thép vằn Hòa Phát D12 (Cây 11.7m)', N'Cây', 22, N'Phi 12 (D12) - Cây 11.7 m', N'Thép phi 12 Hòa Phát mác thép cao cấp.', N'./Content/images/products/thep-hoa-phat-d12.jpg', 593, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 13)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (13, 5, N'Thép cuộn Pomina Phi 6 (kg)', N'Kg', 19, N'Phi 6 (D6) - Cuộn', N'Thép cuộn D6 Pomina chất lượng dẻo dai.', N'./Content/images/products/thep-cuon-pomina.jpg', 2495, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 14)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (14, 6, N'Sơn Dulux Weathershield (Thùng 15L)', N'Thùng', 25, N'Thùng 18 L', N'Sơn ngoại thất chống bám bụi, bảo vệ 8 năm.', N'./Content/images/products/son-dulux-ngoai-that.jpg', 47, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 19)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (19, 2, N'Cát loại 2', N'm2', 7, N'Cát san lấp', N'Cát san lấp công trình xây dựng.', N'./Content/images/products/no-image.jpg', 90, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 22)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (22, 7, N'Ong Nuoc Hoa Phat', N'm2', 32, N'Phi 60 - Cây 4 m', N'Ống nước bảo vệ công trình dẫn nước chịu áp lực.', N'./Content/images/products/no-image.jpg', 198, 1, 1, 0, NULL, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM SanPham WHERE MaSanPham = 23)
    INSERT INTO SanPham (MaSanPham, MaDanhMuc, TenSanPham, DonViTinh, MaQuyCach, TenQuyCach, MoTa, HinhAnh, SoLuongTon, TrangThai, ChoPhepBanLe, ApDungGioiHan, SoLuongToiThieu, SoLuongToiDa, NgayTao)
    VALUES (23, 7, N'Keo dan ong nuoc', N'g', 33, N'Phụ kiện Co / Tê / Nối PVC', N'Keo dán chuyên dụng ống nước PVC.', N'./Content/images/products/no-image.jpg', 98, 1, 1, 0, NULL, NULL, '2026-01-01');
SET IDENTITY_INSERT SanPham OFF;
GO

-- 4.6. SEED BienTheSanPham (Biến thể kích thước gạch, màu sơn, phi ống)
SET IDENTITY_INSERT BienTheSanPham ON;
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 1)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (1, 22, N'Quy cách 60x60 (Phi 60)', N'ONG-60x60', 45000, 65000, 80, N'./Content/images/products/no-image.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 2)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (2, 22, N'Quy cách 80x60 (Phi 80)', N'ONG-80x60', 65000, 95000, 70, N'./Content/images/products/no-image.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 3)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (3, 22, N'Quy cách 100x100 (Phi 100)', N'ONG-100x100', 95000, 135000, 50, N'./Content/images/products/no-image.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 4)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (4, 14, N'Màu trắng sứ (White 100)', N'DLX-W100', 1100000, 1350000, 20, N'./Content/images/products/son-dulux-ngoai-that.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 5)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (5, 14, N'Màu ghi sáng (Grey 200)', N'DLX-G200', 1150000, 1400000, 15, N'./Content/images/products/son-dulux-ngoai-that.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 6)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (6, 14, N'Màu vàng kem (Cream 300)', N'DLX-C300', 1150000, 1400000, 14, N'./Content/images/products/son-dulux-ngoai-that.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 7)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (7, 10, N'Dày 100mm (600x200x100)', N'BLK-100', 12000, 16000, 2500, N'./Content/images/products/gach-block.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 8)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (8, 10, N'Dày 150mm (600x200x150)', N'BLK-150', 17000, 22000, 1500, N'./Content/images/products/gach-block.jpg', 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM BienTheSanPham WHERE MaBienThe = 9)
    INSERT INTO BienTheSanPham (MaBienThe, MaSanPham, TenBienThe, MaSKU, GiaNhap, GiaBan, SoLuongTon, HinhAnh, TrangThai, NgayTao) VALUES
    (9, 10, N'Dày 200mm (600x200x200)', N'BLK-200', 22000, 28000, 1000, N'./Content/images/products/gach-block.jpg', 1, '2026-01-01');
SET IDENTITY_INSERT BienTheSanPham OFF;
GO

-- 4.7. SEED GiaBan (Bảng giá niêm yết hiện hành)
SET IDENTITY_INSERT GiaBan ON;
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 1)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (1, 1, 74000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 2)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (2, 2, 92000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 3)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (3, 3, 85000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 4)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (4, 4, 340000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 5)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (5, 5, 310000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 6)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (6, 6, 420000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 7)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (7, 7, 380000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 8)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (8, 8, 1250, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 9)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (9, 9, 1100, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 10)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (10, 10, 18500, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 11)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (11, 11, 115000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 12)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (12, 12, 165000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 13)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (13, 13, 16800, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 14)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (14, 14, 1350000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 15)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (15, 19, 50000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 16)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (16, 22, 65000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
IF NOT EXISTS (SELECT 1 FROM GiaBan WHERE MaGia = 17)
    INSERT INTO GiaBan (MaGia, MaSanPham, Gia, TuNgay, DenNgay, TrangThai, LyDo) VALUES
    (17, 23, 20000, '2026-01-01', NULL, 1, N'Giá niêm yết chuẩn');
SET IDENTITY_INSERT GiaBan OFF;
GO

-- 4.8. SEED KhuyenMai (Liên kết chiến dịch và danh mục áp dụng)
SET IDENTITY_INSERT KhuyenMai ON;
IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE MaKhuyenMai = 1)
    INSERT INTO KhuyenMai (MaKhuyenMai, MaChienDich, MaDanhMucApDung, TenKhuyenMai, LoaiKhuyenMai, SoLuongToiThieu, PhanTramGiam, SoTienGiam, TuNgay, DenNgay, TrangThai) VALUES
    (1, 1, 1, N'Tri ân công trình - Giảm 5% Xi măng', N'Giảm giá thông thường', 1, 5, 0, '2026-01-01', '2026-12-31', 1);

IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE MaKhuyenMai = 2)
    INSERT INTO KhuyenMai (MaKhuyenMai, MaChienDich, MaDanhMucApDung, TenKhuyenMai, LoaiKhuyenMai, SoLuongToiThieu, PhanTramGiam, SoTienGiam, TuNgay, DenNgay, TrangThai) VALUES
    (2, 1, 5, N'Khuyến mãi Thép Hòa Phát - Giảm 10.000đ/cây', N'Giảm giá thông thường', 1, 0, 10000, '2026-01-01', '2026-12-31', 1);

IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE MaKhuyenMai = 3)
    INSERT INTO KhuyenMai (MaKhuyenMai, MaChienDich, MaDanhMucApDung, TenKhuyenMai, LoaiKhuyenMai, SoLuongToiThieu, PhanTramGiam, SoTienGiam, TuNgay, DenNgay, TrangThai) VALUES
    (3, 1, 6, N'Ưu đãi Sơn Dulux - Giảm 8%', N'Giảm giá thông thường', 1, 8, 0, '2026-01-01', '2026-12-31', 1);

IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE MaKhuyenMai = 4)
    INSERT INTO KhuyenMai (MaKhuyenMai, MaChienDich, MaDanhMucApDung, TenKhuyenMai, LoaiKhuyenMai, SoLuongToiThieu, PhanTramGiam, SoTienGiam, TuNgay, DenNgay, TrangThai) VALUES
    (4, 1, 1, N'Ưu đãi mua từ 5 bao xi măng giảm 15%', N'Mua theo số lượng', 5, 15, 0, '2026-01-01', '2026-12-31', 1);

IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE MaKhuyenMai = 5)
    INSERT INTO KhuyenMai (MaKhuyenMai, MaChienDich, MaDanhMucApDung, TenKhuyenMai, LoaiKhuyenMai, SoLuongToiThieu, PhanTramGiam, SoTienGiam, TuNgay, DenNgay, TrangThai) VALUES
    (5, 1, 5, N'Ưu đãi đơn hàng lớn mua từ 10 cây thép giảm 10%', N'Mua theo số lượng', 10, 10, 0, '2026-01-01', '2026-12-31', 1);
SET IDENTITY_INSERT KhuyenMai OFF;
GO

-- 4.9. SEED SanPham_KhuyenMai
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 1 AND MaKhuyenMai = 1)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (1, 1);
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 2 AND MaKhuyenMai = 1)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (2, 1);
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 11 AND MaKhuyenMai = 2)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (11, 2);
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 12 AND MaKhuyenMai = 2)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (12, 2);
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 14 AND MaKhuyenMai = 3)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (14, 3);
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 1 AND MaKhuyenMai = 4)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (1, 4);
IF NOT EXISTS (SELECT 1 FROM SanPham_KhuyenMai WHERE MaSanPham = 11 AND MaKhuyenMai = 5)
    INSERT INTO SanPham_KhuyenMai (MaSanPham, MaKhuyenMai) VALUES (11, 5);
GO

-- 4.10. SEED KhachHang (Mật khẩu hash Bcrypt chuẩn cho '123456')
SET IDENTITY_INSERT KhachHang ON;
IF NOT EXISTS (SELECT 1 FROM KhachHang WHERE MaKhachHang = 1)
    INSERT INTO KhachHang (MaKhachHang, HoTen, Email, SoDienThoai, DiaChi, MatKhau, NgayTao, TrangThai) VALUES
    (1, N'Nguyễn Văn Hùng', N'khachhang1@gmail.com', N'0908123456', N'123 Lê Văn Việt, TP. Thủ Đức, TP.HCM', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', '2026-01-01', 1);

IF NOT EXISTS (SELECT 1 FROM KhachHang WHERE MaKhachHang = 2)
    INSERT INTO KhachHang (MaKhachHang, HoTen, Email, SoDienThoai, DiaChi, MatKhau, NgayTao, TrangThai) VALUES
    (2, N'Trần Thị Mai', N'khachhang2@gmail.com', N'0918654321', N'456 Nguyễn Xiển, Quận 9, TP.HCM', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', '2026-01-01', 1);

IF NOT EXISTS (SELECT 1 FROM KhachHang WHERE MaKhachHang = 3)
    INSERT INTO KhachHang (MaKhachHang, HoTen, Email, SoDienThoai, DiaChi, MatKhau, NgayTao, TrangThai) VALUES
    (3, N'Lê Hoàng Phúc', N'khachhang3@gmail.com', N'0933456789', N'789 Đỗ Xuân Hợp, Phước Long B, TP. Thủ Đức', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', '2026-01-01', 1);
SET IDENTITY_INSERT KhachHang OFF;
GO

-- 4.11. SEED NhanVien (4 nhân viên mẫu: Admin, Sales, Shipper, Sales 2)
SET IDENTITY_INSERT NhanVien ON;
IF NOT EXISTS (SELECT 1 FROM NhanVien WHERE MaNhanVien = 1)
    INSERT INTO NhanVien (MaNhanVien, HoTen, Email, SoDienThoai, ChucVu, MatKhau, TrangThai) VALUES
    (1, N'Quản Trị Viên VLXD', N'admin@vlxdpro.vn', N'0900000001', N'Quản trị viên', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', 1);

IF NOT EXISTS (SELECT 1 FROM NhanVien WHERE MaNhanVien = 2)
    INSERT INTO NhanVien (MaNhanVien, HoTen, Email, SoDienThoai, ChucVu, MatKhau, TrangThai) VALUES
    (2, N'Lê Văn Nam', N'nam.nv@vlxdpro.vn', N'0900000002', N'Nhân viên bán hàng', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', 1);

IF NOT EXISTS (SELECT 1 FROM NhanVien WHERE MaNhanVien = 3)
    INSERT INTO NhanVien (MaNhanVien, HoTen, Email, SoDienThoai, ChucVu, MatKhau, TrangThai) VALUES
    (3, N'Nguyễn Tấn Đạt', N'dat.giaohang@vlxdpro.vn', N'0900000003', N'Nhân viên giao hàng', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', 1);

IF NOT EXISTS (SELECT 1 FROM NhanVien WHERE MaNhanVien = 4)
    INSERT INTO NhanVien (MaNhanVien, HoTen, Email, SoDienThoai, ChucVu, MatKhau, TrangThai) VALUES
    (4, N'Nguyễn Văn C', N'nhanvienvlxd@gmail.com', N'0123456768', N'Nhân viên bán hàng', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', 1);
SET IDENTITY_INSERT NhanVien OFF;
GO

-- 4.12. SEED TaiKhoan (Tài khoản chuẩn hóa phân quyền & Bcrypt)
SET IDENTITY_INSERT TaiKhoan ON;
IF NOT EXISTS (SELECT 1 FROM TaiKhoan WHERE MaTaiKhoan = 1)
    INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhau, Email, VaiTro, TrangThai, MaKhachHang, MaNhanVien, NgayTao) VALUES
    (1, N'admin', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', N'admin@vlxdpro.vn', 'ADMIN', 1, NULL, 1, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM TaiKhoan WHERE MaTaiKhoan = 2)
    INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhau, Email, VaiTro, TrangThai, MaKhachHang, MaNhanVien, NgayTao) VALUES
    (2, N'nhanvien', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', N'nam.nv@vlxdpro.vn', 'SALES', 1, NULL, 2, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM TaiKhoan WHERE MaTaiKhoan = 3)
    INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhau, Email, VaiTro, TrangThai, MaKhachHang, MaNhanVien, NgayTao) VALUES
    (3, N'shipper', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', N'dat.giaohang@vlxdpro.vn', 'SHIPPER', 1, NULL, 3, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM TaiKhoan WHERE MaTaiKhoan = 4)
    INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhau, Email, VaiTro, TrangThai, MaKhachHang, MaNhanVien, NgayTao) VALUES
    (4, N'khachhang', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', N'khachhang1@gmail.com', 'CUSTOMER', 1, 1, NULL, '2026-01-01');

IF NOT EXISTS (SELECT 1 FROM TaiKhoan WHERE MaTaiKhoan = 5)
    INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhau, Email, VaiTro, TrangThai, MaKhachHang, MaNhanVien, NgayTao) VALUES
    (5, N'customer2', N'$2a$11$dV/bXzHYKWkYUGqR6ZaoWeqhiI6qqVC6HUJxJEKHX94GxG2ZITv4m', N'khachhang2@gmail.com', 'CUSTOMER', 1, 2, NULL, '2026-01-01');
SET IDENTITY_INSERT TaiKhoan OFF;
GO

-- 4.13. SEED NhaCungCap (5 nhà máy & đối tác chiến lược)
SET IDENTITY_INSERT NhaCungCap ON;
IF NOT EXISTS (SELECT 1 FROM NhaCungCap WHERE MaNhaCungCap = 1)
    INSERT INTO NhaCungCap (MaNhaCungCap, TenNhaCungCap, SoDienThoai, Email, DiaChi, TrangThai) VALUES
    (1, N'Công Ty Xi Măng Hà Tiên 1', N'02838234567', N'contact@hatien1.com.vn', N'TP. Hồ Chí Minh', 1);

IF NOT EXISTS (SELECT 1 FROM NhaCungCap WHERE MaNhaCungCap = 2)
    INSERT INTO NhaCungCap (MaNhaCungCap, TenNhaCungCap, SoDienThoai, Email, DiaChi, TrangThai) VALUES
    (2, N'Tập Đoàn Thép Hòa Phát', N'02439765432', N'sales@hoaphat.com.vn', N'Hà Nội', 1);

IF NOT EXISTS (SELECT 1 FROM NhaCungCap WHERE MaNhaCungCap = 3)
    INSERT INTO NhaCungCap (MaNhaCungCap, TenNhaCungCap, SoDienThoai, Email, DiaChi, TrangThai) VALUES
    (3, N'Công Ty Sơn Dulux Việt Nam', N'02839998888', N'info@dulux.vn', N'Bình Dương', 1);

IF NOT EXISTS (SELECT 1 FROM NhaCungCap WHERE MaNhaCungCap = 4)
    INSERT INTO NhaCungCap (MaNhaCungCap, TenNhaCungCap, SoDienThoai, Email, DiaChi, TrangThai) VALUES
    (4, N'Công Ty Cổ Phần Cát Đá & Gạch Miền Đông', N'02837654321', N'catda@miendong.vn', N'TP. Biên Hòa, Đồng Nai', 1);

IF NOT EXISTS (SELECT 1 FROM NhaCungCap WHERE MaNhaCungCap = 5)
    INSERT INTO NhaCungCap (MaNhaCungCap, TenNhaCungCap, SoDienThoai, Email, DiaChi, TrangThai) VALUES
    (5, N'Tổng Kho Vật Liệu Xây Dựng Nam Sài Gòn', N'02838765432', N'vlxd.namsaigon@gmail.com', N'Quận 7, TP.HCM', 1);
SET IDENTITY_INSERT NhaCungCap OFF;
GO

-- 4.14. SEED NhaCungCap_SanPham
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 1 AND MaSanPham = 1)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (1, 1, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 1 AND MaSanPham = 2)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (1, 2, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 2 AND MaSanPham = 11)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (2, 11, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 2 AND MaSanPham = 12)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (2, 12, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 2 AND MaSanPham = 13)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (2, 13, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 3 AND MaSanPham = 14)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (3, 14, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 4)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 4, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 5)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 5, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 6)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 6, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 7)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 7, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 8)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 8, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 9)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 9, '2026-01-01');
IF NOT EXISTS (SELECT 1 FROM NhaCungCap_SanPham WHERE MaNhaCungCap = 4 AND MaSanPham = 10)
    INSERT INTO NhaCungCap_SanPham (MaNhaCungCap, MaSanPham, NgayLienKet) VALUES (4, 10, '2026-01-01');
GO

-- 4.15. SEED PhieuNhap (3 phiếu nhập đã nghiệm thu đầy đủ số tiền thực tế)
SET IDENTITY_INSERT PhieuNhap ON;
IF NOT EXISTS (SELECT 1 FROM PhieuNhap WHERE MaPhieuNhap = 1)
    INSERT INTO PhieuNhap (MaPhieuNhap, MaNhaCungCap, MaNhanVien, NgayNhap, TongTien, TrangThai, TrangThaiNghiemThu, NgayNghiemThu, NguoiNghiemThu, TongTienThucTe, GhiChu) VALUES
    (1, 1, 1, '2026-01-02', 37000000, N'Đã xác nhận', N'Đã nghiệm thu', '2026-01-02', N'Quản Trị Viên VLXD', 37000000, N'Nhập 500 bao xi măng Hà Tiên về kho trung tâm');

IF NOT EXISTS (SELECT 1 FROM PhieuNhap WHERE MaPhieuNhap = 2)
    INSERT INTO PhieuNhap (MaPhieuNhap, MaNhaCungCap, MaNhanVien, NgayNhap, TongTien, TrangThai, TrangThaiNghiemThu, NgayNghiemThu, NguoiNghiemThu, TongTienThucTe, GhiChu) VALUES
    (2, 2, 1, '2026-01-03', 92000000, N'Đã xác nhận', N'Đã nghiệm thu', '2026-01-03', N'Quản Trị Viên VLXD', 92000000, N'Nhập thép cuộn và thép cây Hòa Phát');

IF NOT EXISTS (SELECT 1 FROM PhieuNhap WHERE MaPhieuNhap = 3)
    INSERT INTO PhieuNhap (MaPhieuNhap, MaNhaCungCap, MaNhanVien, NgayNhap, TongTien, TrangThai, TrangThaiNghiemThu, NgayNghiemThu, NguoiNghiemThu, TongTienThucTe, GhiChu) VALUES
    (3, 4, 2, '2026-01-04', 45000000, N'Đã xác nhận', N'Đã nghiệm thu', '2026-01-04', N'Lê Văn Nam', 45000000, N'Nhập 50.000 gạch ống 4 lỗ Bình Dương');
SET IDENTITY_INSERT PhieuNhap OFF;
GO

-- 4.16. SEED ChiTietPhieuNhap
SET IDENTITY_INSERT ChiTietPhieuNhap ON;
IF NOT EXISTS (SELECT 1 FROM ChiTietPhieuNhap WHERE MaChiTietPhieuNhap = 1)
    INSERT INTO ChiTietPhieuNhap (MaChiTietPhieuNhap, MaPhieuNhap, MaSanPham, MaBienThe, SoLuong, DonGiaNhap, SoLuongThucNhan, SoLuongLoi) VALUES
    (1, 1, 1, NULL, 500, 74000, 500, 0);

IF NOT EXISTS (SELECT 1 FROM ChiTietPhieuNhap WHERE MaChiTietPhieuNhap = 2)
    INSERT INTO ChiTietPhieuNhap (MaChiTietPhieuNhap, MaPhieuNhap, MaSanPham, MaBienThe, SoLuong, DonGiaNhap, SoLuongThucNhan, SoLuongLoi) VALUES
    (2, 2, 11, NULL, 400, 115000, 400, 0);

IF NOT EXISTS (SELECT 1 FROM ChiTietPhieuNhap WHERE MaChiTietPhieuNhap = 3)
    INSERT INTO ChiTietPhieuNhap (MaChiTietPhieuNhap, MaPhieuNhap, MaSanPham, MaBienThe, SoLuong, DonGiaNhap, SoLuongThucNhan, SoLuongLoi) VALUES
    (3, 2, 12, NULL, 280, 165000, 280, 0);

IF NOT EXISTS (SELECT 1 FROM ChiTietPhieuNhap WHERE MaChiTietPhieuNhap = 4)
    INSERT INTO ChiTietPhieuNhap (MaChiTietPhieuNhap, MaPhieuNhap, MaSanPham, MaBienThe, SoLuong, DonGiaNhap, SoLuongThucNhan, SoLuongLoi) VALUES
    (4, 3, 8, NULL, 50000, 900, 50000, 0);
SET IDENTITY_INSERT ChiTietPhieuNhap OFF;
GO

-- 4.17. SEED CongNoNCC
SET IDENTITY_INSERT CongNoNCC ON;
IF NOT EXISTS (SELECT 1 FROM CongNoNCC WHERE MaCongNo = 1)
    INSERT INTO CongNoNCC (MaCongNo, MaNhaCungCap, MaPhieuNhap, NgayGhiNhan, HanThanhToan, TongTienPhieu, GiaTriGiamTru, SoTienPhaiTra, SoTienDaTra, TrangThai, GhiChu) VALUES
    (1, 1, 1, '2026-01-02', '2026-02-01', 37000000, 0, 37000000, 37000000, N'Đã thanh toán', N'Thanh toán đủ phiếu nhập #PN0001');

IF NOT EXISTS (SELECT 1 FROM CongNoNCC WHERE MaCongNo = 2)
    INSERT INTO CongNoNCC (MaCongNo, MaNhaCungCap, MaPhieuNhap, NgayGhiNhan, HanThanhToan, TongTienPhieu, GiaTriGiamTru, SoTienPhaiTra, SoTienDaTra, TrangThai, GhiChu) VALUES
    (2, 2, 2, '2026-01-03', '2026-02-02', 92000000, 0, 92000000, 50000000, N'Thanh toán một phần', N'Đã ứng 50 triệu đồng phiếu nhập #PN0002');

IF NOT EXISTS (SELECT 1 FROM CongNoNCC WHERE MaCongNo = 3)
    INSERT INTO CongNoNCC (MaCongNo, MaNhaCungCap, MaPhieuNhap, NgayGhiNhan, HanThanhToan, TongTienPhieu, GiaTriGiamTru, SoTienPhaiTra, SoTienDaTra, TrangThai, GhiChu) VALUES
    (3, 4, 3, '2026-01-04', '2026-02-03', 45000000, 0, 45000000, 0, N'Chưa thanh toán', N'Công nợ phiếu nhập #PN0003 theo nghiệm thu thực tế');
SET IDENTITY_INSERT CongNoNCC OFF;
GO

-- 4.18. SEED PhuongTien (Đội xe: Xe máy hỏa tốc, ba gác ngõ hẻm, xe tải 2.5T, xe ben 5T)
SET IDENTITY_INSERT PhuongTien ON;
IF NOT EXISTS (SELECT 1 FROM PhuongTien WHERE MaPhuongTien = 1)
    INSERT INTO PhuongTien (MaPhuongTien, TenPhuongTien, LoaiXe, BienSo, TaiTrongKg, TheTichToiDaM3, TrangThai, GhiChu) VALUES
    (1, N'Xe máy Honda Wave Alpha 01', N'Xe máy', N'59-X1 123.45', 100, 0.2, N'Đang hoạt động', N'Giao đơn lẻ, cự ly ngắn, khối lượng nhỏ');

IF NOT EXISTS (SELECT 1 FROM PhuongTien WHERE MaPhuongTien = 2)
    INSERT INTO PhuongTien (MaPhuongTien, TenPhuongTien, LoaiXe, BienSo, TaiTrongKg, TheTichToiDaM3, TrangThai, GhiChu) VALUES
    (2, N'Xe máy Honda Future 02', N'Xe máy', N'59-X2 987.65', 120, 0.25, N'Đang hoạt động', N'Giao đơn lẻ hỏa tốc');

IF NOT EXISTS (SELECT 1 FROM PhuongTien WHERE MaPhuongTien = 3)
    INSERT INTO PhuongTien (MaPhuongTien, TenPhuongTien, LoaiXe, BienSo, TaiTrongKg, TheTichToiDaM3, TrangThai, GhiChu) VALUES
    (3, N'Xe ba gác T&T Fushida 01', N'Xe ba gác', N'59-B1 456.78', 1000, 1.5, N'Đang hoạt động', N'Giao ngõ hẻm, công trình vừa, gạch xi măng lẻ');

IF NOT EXISTS (SELECT 1 FROM PhuongTien WHERE MaPhuongTien = 4)
    INSERT INTO PhuongTien (MaPhuongTien, TenPhuongTien, LoaiXe, BienSo, TaiTrongKg, TheTichToiDaM3, TrangThai, GhiChu) VALUES
    (4, N'Xe ba gác Nam Định 02', N'Xe ba gác', N'59-B2 234.56', 1200, 1.8, N'Đang hoạt động', N'Giao ngõ hẻm nội thành');

IF NOT EXISTS (SELECT 1 FROM PhuongTien WHERE MaPhuongTien = 5)
    INSERT INTO PhuongTien (MaPhuongTien, TenPhuongTien, LoaiXe, BienSo, TaiTrongKg, TheTichToiDaM3, TrangThai, GhiChu) VALUES
    (5, N'Xe tải Isuzu 2.5 Tấn', N'Xe tải', N'51C-123.45', 2500, 5.0, N'Đang hoạt động', N'Chở sắt thép, xi măng, gạch công trình lớn');

IF NOT EXISTS (SELECT 1 FROM PhuongTien WHERE MaPhuongTien = 6)
    INSERT INTO PhuongTien (MaPhuongTien, TenPhuongTien, LoaiXe, BienSo, TaiTrongKg, TheTichToiDaM3, TrangThai, GhiChu) VALUES
    (6, N'Xe tải Hino 5 Tấn (Ben)', N'Xe tải', N'51C-678.90', 5000, 12.0, N'Đang hoạt động', N'Chở cát đá đổ nền, dầm móng công trình');
SET IDENTITY_INSERT PhuongTien OFF;
GO

-- 4.19. SEED DonHang (3 đơn hàng thực tế)
SET IDENTITY_INSERT DonHang ON;
IF NOT EXISTS (SELECT 1 FROM DonHang WHERE MaDonHang = 1)
    INSERT INTO DonHang (MaDonHang, MaKhachHang, NgayDat, NguoiNhan, SoDienThoaiNhan, DiaChiGiao, TongTien, TrangThai, GhiChu, PhiVanChuyen, KhuVucGiaoHang, MaNhanVien, DaTruKho, SoTienDatCoc, DaThanhToan, HenGiaoNgayMai, NgayHenGiao, QuyCachTinhPhi) VALUES
    (1, 1, '2026-01-05 09:00:00', N'Nguyễn Văn Hùng', N'0908123456', N'123 Lê Văn Việt, TP. Thủ Đức, TP.HCM', 4550000, N'Đã giao', N'Giao xe ba gác vào hẻm', 150000, N'Nội thành', 2, 1, 4550000, 4550000, 0, NULL, N'KhuVuc');

IF NOT EXISTS (SELECT 1 FROM DonHang WHERE MaDonHang = 2)
    INSERT INTO DonHang (MaDonHang, MaKhachHang, NgayDat, NguoiNhan, SoDienThoaiNhan, DiaChiGiao, TongTien, TrangThai, GhiChu, PhiVanChuyen, KhuVucGiaoHang, MaNhanVien, DaTruKho, SoTienDatCoc, DaThanhToan, HenGiaoNgayMai, NgayHenGiao, QuyCachTinhPhi) VALUES
    (2, 2, '2026-01-06 14:30:00', N'Trần Thị Mai', N'0918654321', N'456 Nguyễn Xiển, Quận 9, TP.HCM', 3850000, N'Đã giao', N'Hẹn giao giờ hành chính', 150000, N'Nội thành', 2, 1, 3850000, 3850000, 0, NULL, N'KhuVuc');

IF NOT EXISTS (SELECT 1 FROM DonHang WHERE MaDonHang = 3)
    INSERT INTO DonHang (MaDonHang, MaKhachHang, NgayDat, NguoiNhan, SoDienThoaiNhan, DiaChiGiao, TongTien, TrangThai, GhiChu, PhiVanChuyen, KhuVucGiaoHang, MaNhanVien, DaTruKho, SoTienDatCoc, DaThanhToan, HenGiaoNgayMai, NgayHenGiao, QuyCachTinhPhi) VALUES
    (3, 1, '2026-01-07 10:15:00', N'Nguyễn Văn Hùng', N'0908123456', N'123 Lê Văn Việt, TP. Thủ Đức, TP.HCM', 1872600, N'Chờ xác nhận', N'Giao sáng mai công trình', 150000, N'Nội thành', NULL, 0, 0, 0, 1, '2026-01-08', N'KhuVuc');
SET IDENTITY_INSERT DonHang OFF;
GO

-- 4.20. SEED ChiTietDonHang
SET IDENTITY_INSERT ChiTietDonHang ON;
IF NOT EXISTS (SELECT 1 FROM ChiTietDonHang WHERE MaChiTietDonHang = 1)
    INSERT INTO ChiTietDonHang (MaChiTietDonHang, MaDonHang, MaSanPham, MaBienThe, TenBienThe, DonViTinh, SoLuong, DonGia) VALUES
    (1, 1, 1, NULL, NULL, N'Bao', 50, 88000);

IF NOT EXISTS (SELECT 1 FROM ChiTietDonHang WHERE MaChiTietDonHang = 2)
    INSERT INTO ChiTietDonHang (MaChiTietDonHang, MaDonHang, MaSanPham, MaBienThe, TenBienThe, DonViTinh, SoLuong, DonGia) VALUES
    (2, 2, 8, NULL, NULL, N'Viên', 2000, 1250);

IF NOT EXISTS (SELECT 1 FROM ChiTietDonHang WHERE MaChiTietDonHang = 3)
    INSERT INTO ChiTietDonHang (MaChiTietDonHang, MaDonHang, MaSanPham, MaBienThe, TenBienThe, DonViTinh, SoLuong, DonGia) VALUES
    (3, 2, 1, NULL, NULL, N'Bao', 10, 88000);

IF NOT EXISTS (SELECT 1 FROM ChiTietDonHang WHERE MaChiTietDonHang = 4)
    INSERT INTO ChiTietDonHang (MaChiTietDonHang, MaDonHang, MaSanPham, MaBienThe, TenBienThe, DonViTinh, SoLuong, DonGia) VALUES
    (4, 3, 22, 1, N'Quy cách 60x60 (Phi 60)', N'm2', 20, 65000);
SET IDENTITY_INSERT ChiTietDonHang OFF;
GO

-- 4.21. SEED ThanhToan
SET IDENTITY_INSERT ThanhToan ON;
IF NOT EXISTS (SELECT 1 FROM ThanhToan WHERE MaThanhToan = 1)
    INSERT INTO ThanhToan (MaThanhToan, MaDonHang, PhuongThuc, SoTien, NgayThanhToan, TrangThai, MaNhanVien) VALUES
    (1, 1, N'Tiền mặt', 4550000, '2026-01-05 11:30:00', N'Đã thanh toán', 3);

IF NOT EXISTS (SELECT 1 FROM ThanhToan WHERE MaThanhToan = 2)
    INSERT INTO ThanhToan (MaThanhToan, MaDonHang, PhuongThuc, SoTien, NgayThanhToan, TrangThai, MaNhanVien) VALUES
    (2, 2, N'Chuyển khoản', 3850000, '2026-01-06 16:00:00', N'Đã thanh toán', 2);

IF NOT EXISTS (SELECT 1 FROM ThanhToan WHERE MaThanhToan = 3)
    INSERT INTO ThanhToan (MaThanhToan, MaDonHang, PhuongThuc, SoTien, NgayThanhToan, TrangThai, MaNhanVien) VALUES
    (3, 3, N'Tiền mặt', 1872600, '2026-01-07 10:15:00', N'Chưa thanh toán', NULL);
SET IDENTITY_INSERT ThanhToan OFF;
GO

-- 4.22. SEED GiaoHang (Điều phối, GPS, ảnh xác nhận và đối soát COD)
SET IDENTITY_INSERT GiaoHang ON;
IF NOT EXISTS (SELECT 1 FROM GiaoHang WHERE MaGiaoHang = 1)
    INSERT INTO GiaoHang (MaGiaoHang, MaDonHang, MaNhanVienGiao, MaPhuongTien, NgayGiao, NgayGiaoDuKien, ViDo, KinhDo, TrangThai, GhiChu, HinhAnhXacNhan, ThoiGianNhanDon, ThoiGianBanGiaoKho, ThoiGianLayHang, ThoiGianBatDauGiao, ThoiGianToiNoi, ThoiGianThuTien, SoTienThuThucTe, ThoiGianDoiSoat, NguoiDoiSoat, TrangThaiDoiSoat) VALUES
    (1, 1, 3, 3, '2026-01-05 11:30:00', '2026-01-05 12:00:00', 10.8500, 106.7700, N'Đã giao', N'Đã giao đủ 50 bao tận tay anh Hùng', N'/Content/images/delivery/proof_1.jpg', '2026-01-05 09:15:00', '2026-01-05 09:30:00', '2026-01-05 09:45:00', '2026-01-05 10:00:00', '2026-01-05 10:45:00', '2026-01-05 11:00:00', 4550000, '2026-01-05 17:00:00', N'Lê Văn Nam', N'Đã đối soát xong');

IF NOT EXISTS (SELECT 1 FROM GiaoHang WHERE MaGiaoHang = 2)
    INSERT INTO GiaoHang (MaGiaoHang, MaDonHang, MaNhanVienGiao, MaPhuongTien, NgayGiao, NgayGiaoDuKien, ViDo, KinhDo, TrangThai, GhiChu, HinhAnhXacNhan, ThoiGianNhanDon, ThoiGianBanGiaoKho, ThoiGianLayHang, ThoiGianBatDauGiao, ThoiGianToiNoi, ThoiGianThuTien, SoTienThuThucTe, ThoiGianDoiSoat, NguoiDoiSoat, TrangThaiDoiSoat) VALUES
    (2, 2, 3, 5, '2026-01-06 16:00:00', '2026-01-06 16:30:00', 10.8300, 106.7900, N'Đã giao', N'Đã hạ gạch và xi măng tại công trình', N'/Content/images/delivery/proof_2.jpg', '2026-01-06 14:40:00', '2026-01-06 15:00:00', '2026-01-06 15:15:00', '2026-01-06 15:30:00', '2026-01-06 15:50:00', '2026-01-06 16:00:00', 0, '2026-01-06 17:30:00', N'Lê Văn Nam', N'Đã đối soát xong');

IF NOT EXISTS (SELECT 1 FROM GiaoHang WHERE MaGiaoHang = 3)
    INSERT INTO GiaoHang (MaGiaoHang, MaDonHang, MaNhanVienGiao, MaPhuongTien, NgayGiao, NgayGiaoDuKien, ViDo, KinhDo, TrangThai, GhiChu, HinhAnhXacNhan, ThoiGianNhanDon, ThoiGianBanGiaoKho, ThoiGianLayHang, ThoiGianBatDauGiao, ThoiGianToiNoi, ThoiGianThuTien, SoTienThuThucTe, ThoiGianDoiSoat, NguoiDoiSoat, TrangThaiDoiSoat) VALUES
    (3, 3, NULL, NULL, NULL, '2026-01-08 10:00:00', 10.8500, 106.7700, N'Chờ nhận đơn', N'Đơn hẹn giao ngày mai, chờ điều phối', NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, N'Chưa đối soát');
SET IDENTITY_INSERT GiaoHang OFF;
GO

-- 4.23. SEED DoiTra & ChiTietDoiTra (1 yêu cầu đổi trả hoàn tiền thừa 2 bao xi măng)
SET IDENTITY_INSERT DoiTra ON;
IF NOT EXISTS (SELECT 1 FROM DoiTra WHERE MaDoiTra = 1)
    INSERT INTO DoiTra (MaDoiTra, MaDonHang, MaKhachHang, NgayYeuCau, LyDo, TrangThai, GhiChu, LoaiYeuCau, PhuongAn, HinhAnh) VALUES
    (1, 1, 1, '2026-01-06 08:30:00', N'Thừa 2 bao xi măng do ước lượng dư diện tích', N'Đã duyệt', N'Hỗ trợ khách hàng hoàn trả nhập lại kho', N'Trả hàng', N'Hoàn tiền mặt', N'/Content/images/returns/return_1.jpg');
SET IDENTITY_INSERT DoiTra OFF;

SET IDENTITY_INSERT ChiTietDoiTra ON;
IF NOT EXISTS (SELECT 1 FROM ChiTietDoiTra WHERE MaChiTietDoiTra = 1)
    INSERT INTO ChiTietDoiTra (MaChiTietDoiTra, MaDoiTra, MaSanPham, MaBienThe, SoLuong) VALUES
    (1, 1, 1, NULL, 2);
SET IDENTITY_INSERT ChiTietDoiTra OFF;
GO

-- 4.24. SEED DanhGia (1 đánh giá 5 sao thực tế)
SET IDENTITY_INSERT DanhGia ON;
IF NOT EXISTS (SELECT 1 FROM DanhGia WHERE MaDanhGia = 1)
    INSERT INTO DanhGia (MaDanhGia, MaSanPham, MaKhachHang, MaDonHang, SoSao, NoiDung, NgayDanhGia, TrangThai) VALUES
    (1, 1, 1, 1, 5, N'Xi măng chất lượng tốt, giao hàng đúng hẹn bằng xe tải tận công trình!', '2026-01-06 09:00:00', 1);
SET IDENTITY_INSERT DanhGia OFF;
GO

-- 4.25. SEED QuyDoiDonVi (7 quy đổi bán lẻ chuẩn)
SET IDENTITY_INSERT QuyDoiDonVi ON;
IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 1)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (1, 1, N'Kg', N'Bao', 50.0000, 2000.00, N'Bán lẻ theo Kg cho nhu cầu sửa chữa nhỏ (1 Bao = 50 Kg)', 1);

IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 2)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (2, 2, N'Kg', N'Bao', 50.0000, 2100.00, N'Bán lẻ theo Kg (1 Bao = 50 Kg)', 1);

IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 3)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (3, 11, N'Mét (m)', N'Cây', 11.7000, 14000.00, N'Cắt lẻ theo mét dài cho công trình (1 Cây = 11.7m)', 1);

IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 4)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (4, 12, N'Mét (m)', N'Cây', 11.7000, 20000.00, N'Cắt lẻ theo mét dài (1 Cây = 11.7m)', 1);

IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 5)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (5, 14, N'Lít', N'Thùng', 18.0000, 80000.00, N'Chiết lẻ theo lít cho dặm vá tường (1 Thùng = 18 Lít)', 1);

IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 6)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (6, 8, N'Viên', N'Thùng', 8.0000, 22000.00, N'Bán lẻ theo từng viên gạch (1 Thùng = 8 Viên)', 1);

IF NOT EXISTS (SELECT 1 FROM QuyDoiDonVi WHERE MaQuyDoi = 7)
    INSERT INTO QuyDoiDonVi (MaQuyDoi, MaSanPham, TenDonViQuyDoi, TenDonViGoc, HeSoQuyDoi, GiaBanQuyDoi, GhiChu, TrangThai) VALUES
    (7, 8, N'm²', N'Thùng', 1.4400, 115000.00, N'Bán theo mét vuông ốp lát (1 Thùng = 1.44 m²)', 1);
SET IDENTITY_INSERT QuyDoiDonVi OFF;
GO

-- 4.26. SEED BienDongTonKho (Lịch sử biến động xuất, nhập, cân bằng)
SET IDENTITY_INSERT BienDongTonKho ON;
IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 1)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (1, CAST(GETDATE() AS DATE), 1, NULL, 592, 0, 0, 0, 592, N'Cân bằng kho đầu ngày');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 2)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (2, CAST(GETDATE() AS DATE), 2, NULL, 349, 0, 0, 0, 349, N'Cân bằng kho đầu ngày');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 3)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (3, CAST(GETDATE() AS DATE), 3, NULL, 194, 0, 0, 0, 194, N'Cân bằng kho đầu ngày');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 4)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (4, CAST(GETDATE() AS DATE), 8, NULL, 49897, 0, 0, 0, 49897, N'Cân bằng kho gạch ống');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 5)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (5, CAST(GETDATE() AS DATE), 11, NULL, 799, 0, 0, 0, 799, N'Cân bằng kho thép D10');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 6)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (6, CAST(GETDATE() AS DATE), 12, NULL, 593, 0, 0, 0, 593, N'Cân bằng kho thép D12');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 7)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (7, CAST(DATEADD(DAY, -1, GETDATE()) AS DATE), 1, NULL, 592, 0, 0, 0, 592, N'Ghi nhận biến động hôm qua');

IF NOT EXISTS (SELECT 1 FROM BienDongTonKho WHERE MaBienDong = 8)
    INSERT INTO BienDongTonKho (MaBienDong, Ngay, MaSanPham, MaBienThe, TonDauNgay, NhapTrongNgay, XuatTrongNgay, BienDong, TonCuoiNgay, GhiChu) VALUES
    (8, CAST(DATEADD(DAY, -3, GETDATE()) AS DATE), 1, NULL, 642, 0, 50, -50, 592, N'Xuất giao đơn hàng #1');
SET IDENTITY_INSERT BienDongTonKho OFF;
GO

-- 4.27. SEED CauHinhThanhToan (VietQR Vietcombank)
IF NOT EXISTS (SELECT 1 FROM CauHinhThanhToan WHERE MaCauHinh = 1)
BEGIN
    SET IDENTITY_INSERT CauHinhThanhToan ON;
    INSERT INTO CauHinhThanhToan (MaCauHinh, TenNganHang, SoTaiKhoan, ChuTaiKhoan, HinhAnhQR, CuPhapNoiDung, GhiChuHuongDan, NgayCapNhat)
    VALUES (1, N'Vietcombank (VCB) - CN Thủ Đức', '9908 1234 5678', N'CỬA HÀNG VẬT LIỆU XÂY DỰNG VLXD-PRO', '/Uploads/QR/default-qr.png', N'VLXD DH {MaDonHang}', N'Quét mã QR bằng ứng dụng ngân hàng hoặc ví điện tử để thanh toán', GETDATE());
    SET IDENTITY_INSERT CauHinhThanhToan OFF;
END
GO

-- ===============================================================================
-- PHẦN 5: THỦ TỤC LƯU TRỮ QUẢN TRỊ & SAO LƯU PHỤC HỒI THẢM HỌA (DISASTER RECOVERY)
-- ===============================================================================

-- 5.1. SP Sao lưu toàn phần (Full Backup + Checksum Verify)
CREATE OR ALTER PROCEDURE dbo.sp_VLXD_BackupFull
    @BackupDir NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Dir NVARCHAR(500) = ISNULL(@BackupDir, CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500)));
    IF @Dir IS NULL OR @Dir = '' SET @Dir = N'C:\SQL_Backups\';
    IF RIGHT(@Dir, 1) NOT IN (N'\', N'/') SET @Dir += N'\';

    DECLARE @Stamp NVARCHAR(32) = FORMAT(GETDATE(), 'yyyyMMdd_HHmmss');
    DECLARE @FilePath NVARCHAR(600) = @Dir + N'QL_CUA_HANG_VLXD_FULL_' + @Stamp + N'.bak';
    DECLARE @BackupName NVARCHAR(200) = N'QL_CUA_HANG_VLXD Full Backup ' + @Stamp;

    BACKUP DATABASE [QL_CUA_HANG_VLXD]
    TO DISK = @FilePath
    WITH INIT, CHECKSUM, STATS = 25, NAME = @BackupName;

    -- Kiểm tra tính toàn vẹn của tệp sao lưu
    RESTORE VERIFYONLY FROM DISK = @FilePath WITH CHECKSUM;

    SELECT @FilePath AS BackupFilePath, N'FULL_VERIFIED' AS Status, GETDATE() AS CompletedAt;
END
GO

-- 5.2. SP Sao lưu vi sai (Differential Backup)
CREATE OR ALTER PROCEDURE dbo.sp_VLXD_BackupDiff
    @BackupDir NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Dir NVARCHAR(500) = ISNULL(@BackupDir, CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500)));
    IF @Dir IS NULL OR @Dir = '' SET @Dir = N'C:\SQL_Backups\';
    IF RIGHT(@Dir, 1) NOT IN (N'\', N'/') SET @Dir += N'\';

    DECLARE @Stamp NVARCHAR(32) = FORMAT(GETDATE(), 'yyyyMMdd_HHmmss');
    DECLARE @FilePath NVARCHAR(600) = @Dir + N'QL_CUA_HANG_VLXD_DIFF_' + @Stamp + N'.bak';
    DECLARE @BackupName NVARCHAR(200) = N'QL_CUA_HANG_VLXD Differential Backup ' + @Stamp;

    BACKUP DATABASE [QL_CUA_HANG_VLXD]
    TO DISK = @FilePath
    WITH DIFFERENTIAL, INIT, CHECKSUM, STATS = 25, NAME = @BackupName;

    RESTORE VERIFYONLY FROM DISK = @FilePath WITH CHECKSUM;

    SELECT @FilePath AS BackupFilePath, N'DIFF_VERIFIED' AS Status, GETDATE() AS CompletedAt;
END
GO

-- 5.3. SP Sao lưu nhật ký giao dịch (Transaction Log Backup - RPO <= 15 phút)
CREATE OR ALTER PROCEDURE dbo.sp_VLXD_BackupLog
    @BackupDir NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Dir NVARCHAR(500) = ISNULL(@BackupDir, CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500)));
    IF @Dir IS NULL OR @Dir = '' SET @Dir = N'C:\SQL_Backups\';
    IF RIGHT(@Dir, 1) NOT IN (N'\', N'/') SET @Dir += N'\';

    DECLARE @Stamp NVARCHAR(32) = FORMAT(GETDATE(), 'yyyyMMdd_HHmmss');
    DECLARE @FilePath NVARCHAR(600) = @Dir + N'QL_CUA_HANG_VLXD_LOG_' + @Stamp + N'.trn';
    DECLARE @BackupName NVARCHAR(200) = N'QL_CUA_HANG_VLXD Log Backup ' + @Stamp;

    BACKUP LOG [QL_CUA_HANG_VLXD]
    TO DISK = @FilePath
    WITH INIT, CHECKSUM, STATS = 25, NAME = @BackupName;

    RESTORE VERIFYONLY FROM DISK = @FilePath WITH CHECKSUM;

    SELECT @FilePath AS BackupFilePath, N'LOG_VERIFIED' AS Status, GETDATE() AS CompletedAt;
END
GO

-- 5.4. SP Phục hồi sự cố khẩn cấp (Emergency Restore - RTO < 30 phút)
USE [master];
GO

CREATE OR ALTER PROCEDURE dbo.sp_VLXD_RestoreEmergency
    @FullBackupFile NVARCHAR(600),
    @DiffBackupFile NVARCHAR(600) = NULL,
    @TargetDbName NVARCHAR(128) = N'QL_CUA_HANG_VLXD'
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @StartUtc DATETIME2 = SYSUTCDATETIME();

    -- Xác minh file backup trước khi ngắt kết nối
    RESTORE VERIFYONLY FROM DISK = @FullBackupFile WITH CHECKSUM;
    IF @DiffBackupFile IS NOT NULL
        RESTORE VERIFYONLY FROM DISK = @DiffBackupFile WITH CHECKSUM;

    DECLARE @Sql NVARCHAR(MAX);
    IF EXISTS (SELECT 1 FROM sys.databases WHERE name = @TargetDbName)
    BEGIN
        SET @Sql = N'ALTER DATABASE ' + QUOTENAME(@TargetDbName) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE;';
        EXEC sp_executesql @Sql;
    END

    IF @DiffBackupFile IS NULL
    BEGIN
        SET @Sql = N'RESTORE DATABASE ' + QUOTENAME(@TargetDbName) +
                   N' FROM DISK = @pFull WITH REPLACE, RECOVERY, CHECKSUM, STATS = 25;';
        EXEC sp_executesql @Sql, N'@pFull NVARCHAR(600)', @pFull = @FullBackupFile;
    END
    ELSE
    BEGIN
        SET @Sql = N'RESTORE DATABASE ' + QUOTENAME(@TargetDbName) +
                   N' FROM DISK = @pFull WITH REPLACE, NORECOVERY, CHECKSUM, STATS = 25;';
        EXEC sp_executesql @Sql, N'@pFull NVARCHAR(600)', @pFull = @FullBackupFile;

        SET @Sql = N'RESTORE DATABASE ' + QUOTENAME(@TargetDbName) +
                   N' FROM DISK = @pDiff WITH RECOVERY, CHECKSUM, STATS = 25;';
        EXEC sp_executesql @Sql, N'@pDiff NVARCHAR(600)', @pDiff = @DiffBackupFile;
    END

    SET @Sql = N'ALTER DATABASE ' + QUOTENAME(@TargetDbName) + N' SET MULTI_USER;';
    EXEC sp_executesql @Sql;

    SELECT @TargetDbName AS RestoredDatabase,
           DATEDIFF(SECOND, @StartUtc, SYSUTCDATETIME()) AS ElapsedSeconds,
           N'RTO_RESTORED' AS Status;
END
GO

-- ===============================================================================
-- PHẦN 6: KIỂM TRA TỔNG KẾT & XÁC NHẬN TÍNH TOÀN VẸN (VERIFICATION)
-- ===============================================================================
USE QL_CUA_HANG_VLXD;
GO

PRINT N'-------------------------------------------------------------------------------';
PRINT N'[BÁO CÁO TỔNG KẾT KHỞI TẠO VÀ ĐỒNG BỘ CSDL QL_CUA_HANG_VLXD]';
PRINT N'-------------------------------------------------------------------------------';

-- 6.1. Đếm số lượng bảng
DECLARE @TableCount INT = (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0);
PRINT N'- Tổng số bảng người dùng (User Tables): ' + CAST(@TableCount AS NVARCHAR(10)) + N'/30 bảng.';

-- 6.2. Đếm số lượng khóa ngoại
DECLARE @FkCount INT = (SELECT COUNT(*) FROM sys.foreign_keys);
PRINT N'- Tổng số ràng buộc khóa ngoại (Foreign Keys): ' + CAST(@FkCount AS NVARCHAR(10)) + N'.';

-- 6.3. Đếm số lượng chỉ mục
DECLARE @IndexCount INT = (SELECT COUNT(*) FROM sys.indexes WHERE object_id IN (SELECT object_id FROM sys.tables WHERE is_ms_shipped = 0));
PRINT N'- Tổng số chỉ mục (Indexes): ' + CAST(@IndexCount AS NVARCHAR(10)) + N'.';

-- 6.4. Bảng thống kê dữ liệu từng thực thể
SELECT 
    t.name AS [TenBang],
    p.rows AS [SoLuongBanGhi]
FROM sys.tables t
INNER JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0, 1)
WHERE t.is_ms_shipped = 0
ORDER BY t.name ASC;

PRINT N'-------------------------------------------------------------------------------';
PRINT N'[HOÀN TẤT] CSDL QL_CUA_HANG_VLXD ĐÃ SẴN SÀNG CHO WEB ASP.NET MVC VÀ MOBILE APP.';
PRINT N'-------------------------------------------------------------------------------';
GO
