/* ==========================================================================
   CƠ SỞ DỮ LIỆU SQL SERVER: QuanLyNoiThat — NỘI THẤT CHẠM NHÀ
   Bao gồm: 9 Bảng (PK/FK/CHECK/Computed) + 6 Functions + 5 Triggers
            + 4 Views + 2 Stored Procedures
   ========================================================================== */

IF DB_ID(N'QuanLyNoiThat') IS NULL
BEGIN
    CREATE DATABASE QuanLyNoiThat;
END
GO

USE QuanLyNoiThat;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------- 0. DỌN DẸP ĐỐI TƯỢNG CŨ (THEO THỨ TỰ PHỤ THUỘC) ---------- */
IF OBJECT_ID(N'dbo.sp_ThemChiTietHoaDon', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ThemChiTietHoaDon;
IF OBJECT_ID(N'dbo.sp_TinhLaiToanBoHoaDon', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_TinhLaiToanBoHoaDon;

IF OBJECT_ID(N'dbo.vw_DanhSachTaiKhoanHeThong', N'V') IS NOT NULL DROP VIEW dbo.vw_DanhSachTaiKhoanHeThong;
IF OBJECT_ID(N'dbo.vw_DoanhThuTheoDanhMuc', N'V') IS NOT NULL DROP VIEW dbo.vw_DoanhThuTheoDanhMuc;
IF OBJECT_ID(N'dbo.vw_KhachHangXepHang', N'V') IS NOT NULL DROP VIEW dbo.vw_KhachHangXepHang;
IF OBJECT_ID(N'dbo.vw_HoaDonTongHop', N'V') IS NOT NULL DROP VIEW dbo.vw_HoaDonTongHop;

IF OBJECT_ID(N'dbo.fn_BangChiTietHoaDon', N'IF') IS NOT NULL DROP FUNCTION dbo.fn_BangChiTietHoaDon;
IF OBJECT_ID(N'dbo.fn_XepHangKhachHang', N'FN') IS NOT NULL DROP FUNCTION dbo.fn_XepHangKhachHang;
IF OBJECT_ID(N'dbo.fn_TinhTongThanhToanDonHang', N'FN') IS NOT NULL DROP FUNCTION dbo.fn_TinhTongThanhToanDonHang;
IF OBJECT_ID(N'dbo.fn_TinhGiamGiaVoucher', N'FN') IS NOT NULL DROP FUNCTION dbo.fn_TinhGiamGiaVoucher;
IF OBJECT_ID(N'dbo.fn_TinhPhiVanChuyen', N'FN') IS NOT NULL DROP FUNCTION dbo.fn_TinhPhiVanChuyen;
IF OBJECT_ID(N'dbo.fn_TinhThanhTien', N'FN') IS NOT NULL DROP FUNCTION dbo.fn_TinhThanhTien;

IF OBJECT_ID(N'dbo.LichSuTonKho', N'U') IS NOT NULL DROP TABLE dbo.LichSuTonKho;
IF OBJECT_ID(N'dbo.ChiTietDonHang', N'U') IS NOT NULL DROP TABLE dbo.ChiTietDonHang;
IF OBJECT_ID(N'dbo.DonHang', N'U') IS NOT NULL DROP TABLE dbo.DonHang;
IF OBJECT_ID(N'dbo.Voucher', N'U') IS NOT NULL DROP TABLE dbo.Voucher;
IF OBJECT_ID(N'dbo.SanPham', N'U') IS NOT NULL DROP TABLE dbo.SanPham;
IF OBJECT_ID(N'dbo.DanhMuc', N'U') IS NOT NULL DROP TABLE dbo.DanhMuc;
IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NOT NULL DROP TABLE dbo.KhachHang;
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL DROP TABLE dbo.TaiKhoan;
IF OBJECT_ID(N'dbo.VaiTro', N'U') IS NOT NULL DROP TABLE dbo.VaiTro;
GO

/* ==========================================================================
   1. TẠO 9 BẢNG DỮ LIỆU & RÀNG BUỘC TOÀN VẸN
   ========================================================================== */

CREATE TABLE dbo.VaiTro (
    MaVaiTro NVARCHAR(30) PRIMARY KEY,
    TenVaiTro NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(255) NULL
);
GO

CREATE TABLE dbo.TaiKhoan (
    MaTK NVARCHAR(20) PRIMARY KEY,
    TenDangNhap NVARCHAR(60) NOT NULL UNIQUE,
    HoTen NVARCHAR(150) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    MatKhau NVARCHAR(150) NOT NULL,
    MaVaiTro NVARCHAR(30) NOT NULL,
    SoDienThoai NVARCHAR(30) NULL,
    TrangThai NVARCHAR(40) NOT NULL DEFAULT N'Hoạt động',
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_TaiKhoan_VaiTro FOREIGN KEY (MaVaiTro) REFERENCES dbo.VaiTro(MaVaiTro)
);
GO

CREATE TABLE dbo.DanhMuc (
    MaDM INT IDENTITY(1,1) PRIMARY KEY,
    TenDanhMuc NVARCHAR(120) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.SanPham (
    MaSP NVARCHAR(20) PRIMARY KEY,
    TenSP NVARCHAR(200) NOT NULL,
    DanhMuc NVARCHAR(120) NOT NULL,
    ChatLieu NVARCHAR(200) NULL,
    KichThuoc NVARCHAR(100) NULL,
    MauSac NVARCHAR(100) NULL,
    GiaBan DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (GiaBan >= 0),
    SoLuongTon INT NOT NULL DEFAULT 0 CHECK (SoLuongTon >= 0),
    BaoHanh NVARCHAR(80) NULL,
    XuatXu NVARCHAR(100) NULL,
    HinhAnh NVARCHAR(255) NULL
);
GO

CREATE TABLE dbo.KhachHang (
    MaKH NVARCHAR(20) PRIMARY KEY,
    HoTen NVARCHAR(150) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    MatKhau NVARCHAR(150) NULL,
    SoDienThoai NVARCHAR(30) NULL,
    DiaChi NVARCHAR(255) NULL
);
GO

CREATE TABLE dbo.Voucher (
    MaVoucher NVARCHAR(30) PRIMARY KEY,
    MoTa NVARCHAR(300) NULL,
    LoaiGiam NVARCHAR(20) NOT NULL DEFAULT N'TienMat' CHECK (LoaiGiam IN (N'PhanTram', N'TienMat')),
    GiaTri DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (GiaTri >= 0),
    GiamToiDa DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (GiamToiDa >= 0),
    DonToiThieu DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (DonToiThieu >= 0),
    SoLuotConLai INT NOT NULL DEFAULT 0 CHECK (SoLuotConLai >= 0),
    TrangThai NVARCHAR(40) NOT NULL DEFAULT N'Hoạt động'
);
GO

CREATE TABLE dbo.DonHang (
    MaDH NVARCHAR(20) PRIMARY KEY,
    MaKH NVARCHAR(20) NOT NULL,
    NgayDat NVARCHAR(30) NULL,
    TrangThai NVARCHAR(60) NOT NULL DEFAULT N'Chờ duyệt',
    PhuongThucThanhToan NVARCHAR(150) NULL,
    MaVoucher NVARCHAR(30) NULL,
    TamTinh DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (TamTinh >= 0),
    GiamGia DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (GiamGia >= 0),
    PhiVanChuyen DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (PhiVanChuyen >= 0),
    TongTien DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (TongTien >= 0),
    NguoiXuLy NVARCHAR(80) NULL,
    CONSTRAINT FK_DonHang_KhachHang FOREIGN KEY (MaKH) REFERENCES dbo.KhachHang(MaKH),
    CONSTRAINT FK_DonHang_Voucher FOREIGN KEY (MaVoucher) REFERENCES dbo.Voucher(MaVoucher)
);
GO

CREATE TABLE dbo.ChiTietDonHang (
    MaDH NVARCHAR(20) NOT NULL,
    MaSP NVARCHAR(20) NOT NULL,
    SoLuong INT NOT NULL DEFAULT 1 CHECK (SoLuong > 0),
    DonGia DECIMAL(18, 0) NOT NULL DEFAULT 0 CHECK (DonGia >= 0),
    ThanhTien AS (CAST(SoLuong AS DECIMAL(18, 0)) * DonGia) PERSISTED,
    CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaDH, MaSP),
    CONSTRAINT FK_ChiTiet_DonHang FOREIGN KEY (MaDH) REFERENCES dbo.DonHang(MaDH) ON DELETE CASCADE,
    CONSTRAINT FK_ChiTiet_SanPham FOREIGN KEY (MaSP) REFERENCES dbo.SanPham(MaSP)
);
GO

CREATE TABLE dbo.LichSuTonKho (
    MaLog INT IDENTITY(1,1) PRIMARY KEY,
    MaSP NVARCHAR(20) NOT NULL,
    MaDH NVARCHAR(20) NULL,
    BienDong INT NOT NULL,
    TonTruoc INT NOT NULL,
    TonSau INT NOT NULL,
    LyDo NVARCHAR(250) NOT NULL,
    NguoiThucHien NVARCHAR(80) NOT NULL DEFAULT SYSTEM_USER,
    ThoiGian DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_LichSuTonKho_SanPham FOREIGN KEY (MaSP) REFERENCES dbo.SanPham(MaSP)
);
GO

/* Dữ liệu chuẩn bảng VaiTro */
INSERT INTO dbo.VaiTro (MaVaiTro, TenVaiTro, MoTa) VALUES
(N'Admin', N'Quản trị viên hệ thống', N'Toàn quyền quản trị nhân sự, kho hàng, bán hàng, báo cáo và đồng bộ CSDL'),
(N'Sales', N'Nhân viên Bán hàng & CSKH', N'Duyệt đơn hàng, quản lý khách hàng CRM, khuyến mãi voucher và tư vấn showroom'),
(N'Warehouse', N'Thủ kho', N'Quản lý sản phẩm, danh mục không gian, kiểm kê mã SKU và báo cáo tồn kho'),
(N'Accountant', N'Kế toán', N'Theo dõi doanh thu, in/xuất hóa đơn, báo cáo tồn kho và xuất dữ liệu Excel/XML/XSLT'),
(N'Customer', N'Khách hàng thành viên', N'Mua sắm trực tuyến, áp mã ưu đãi, theo dõi đơn hàng và đánh giá sản phẩm');
GO

/* ==========================================================================
   2. 6 HÀM SQL (USER-DEFINED FUNCTIONS)
   ========================================================================== */

-- 2.1 Tính thành tiền một dòng sản phẩm
CREATE FUNCTION dbo.fn_TinhThanhTien (
    @SoLuong INT,
    @DonGia DECIMAL(18, 0)
)
RETURNS DECIMAL(18, 0)
AS
BEGIN
    IF ISNULL(@SoLuong, 0) <= 0 OR ISNULL(@DonGia, 0) <= 0
        RETURN 0;
    RETURN CAST(@SoLuong AS DECIMAL(18, 0)) * @DonGia;
END
GO

-- 2.2 Tính phí vận chuyển tự động (Miễn phí cho đơn >= 10.000.000 VNĐ)
CREATE FUNCTION dbo.fn_TinhPhiVanChuyen (
    @TamTinh DECIMAL(18, 0)
)
RETURNS DECIMAL(18, 0)
AS
BEGIN
    IF ISNULL(@TamTinh, 0) <= 0 OR @TamTinh >= 10000000
        RETURN 0;
    RETURN 250000;
END
GO

-- 2.3 Tính số tiền giảm giá theo mã Voucher
CREATE FUNCTION dbo.fn_TinhGiamGiaVoucher (
    @MaVoucher NVARCHAR(30),
    @TamTinh DECIMAL(18, 0)
)
RETURNS DECIMAL(18, 0)
AS
BEGIN
    IF @MaVoucher IS NULL OR LTRIM(RTRIM(@MaVoucher)) = N'' OR ISNULL(@TamTinh, 0) <= 0
        RETURN 0;

    DECLARE @LoaiGiam NVARCHAR(20),
            @GiaTri DECIMAL(18, 0),
            @GiamToiDa DECIMAL(18, 0),
            @DonToiThieu DECIMAL(18, 0),
            @TrangThai NVARCHAR(40),
            @Giam DECIMAL(18, 0) = 0;

    SELECT @LoaiGiam = LoaiGiam,
           @GiaTri = GiaTri,
           @GiamToiDa = GiamToiDa,
           @DonToiThieu = DonToiThieu,
           @TrangThai = TrangThai
    FROM dbo.Voucher
    WHERE MaVoucher = @MaVoucher;

    IF @LoaiGiam IS NULL OR @TrangThai <> N'Hoạt động' OR @TamTinh < @DonToiThieu
        RETURN 0;

    IF @LoaiGiam = N'PhanTram'
        SET @Giam = ROUND(@TamTinh * @GiaTri / 100.0, 0);
    ELSE
        SET @Giam = @GiaTri;

    IF @GiamToiDa > 0 AND @Giam > @GiamToiDa
        SET @Giam = @GiamToiDa;

    IF @Giam > @TamTinh
        SET @Giam = @TamTinh;

    RETURN ISNULL(@Giam, 0);
END
GO

-- 2.4 Tính tổng thanh toán cuối cùng của một đơn hàng
CREATE FUNCTION dbo.fn_TinhTongThanhToanDonHang (
    @MaDH NVARCHAR(20)
)
RETURNS DECIMAL(18, 0)
AS
BEGIN
    DECLARE @TamTinh DECIMAL(18, 0) = 0,
            @MaVoucher NVARCHAR(30) = NULL,
            @GiamGia DECIMAL(18, 0) = 0,
            @PhiShip DECIMAL(18, 0) = 0,
            @Tong DECIMAL(18, 0) = 0;

    SELECT @TamTinh = ISNULL(SUM(dbo.fn_TinhThanhTien(SoLuong, DonGia)), 0)
    FROM dbo.ChiTietDonHang
    WHERE MaDH = @MaDH;

    SELECT @MaVoucher = MaVoucher FROM dbo.DonHang WHERE MaDH = @MaDH;

    SET @GiamGia = dbo.fn_TinhGiamGiaVoucher(@MaVoucher, @TamTinh);
    SET @PhiShip = dbo.fn_TinhPhiVanChuyen(@TamTinh);
    SET @Tong = @TamTinh - @GiamGia + @PhiShip;

    RETURN CASE WHEN @Tong < 0 THEN 0 ELSE @Tong END;
END
GO

-- 2.5 Tự động xếp hạng khách hàng thành viên theo tổng chi tiêu hợp lệ
CREATE FUNCTION dbo.fn_XepHangKhachHang (
    @MaKH NVARCHAR(20)
)
RETURNS NVARCHAR(30)
AS
BEGIN
    DECLARE @TongChiTieu DECIMAL(18, 0) = 0;

    SELECT @TongChiTieu = ISNULL(SUM(TongTien), 0)
    FROM dbo.DonHang
    WHERE MaKH = @MaKH
      AND ISNULL(TrangThai, N'') <> N'Đã hủy';

    IF @TongChiTieu >= 30000000 RETURN N'VIP';
    IF @TongChiTieu >= 10000000 RETURN N'Thân thiết';
    RETURN N'Thành viên';
END
GO

-- 2.6 Inline Table-Valued Function: Bảng chi tiết hóa đơn đầy đủ
CREATE FUNCTION dbo.fn_BangChiTietHoaDon (
    @MaDH NVARCHAR(20)
)
RETURNS TABLE
AS
RETURN (
    SELECT dh.MaDH,
           dh.NgayDat,
           dh.TrangThai,
           kh.MaKH,
           kh.HoTen AS TenKhachHang,
           dbo.fn_XepHangKhachHang(kh.MaKH) AS HangThanhVien,
           ct.MaSP,
           sp.TenSP,
           sp.DanhMuc,
           ct.SoLuong,
           ct.DonGia,
           ct.ThanhTien,
           dh.TamTinh,
           dh.MaVoucher,
           dh.GiamGia,
           dh.PhiVanChuyen,
           dh.TongTien
    FROM dbo.DonHang dh
    INNER JOIN dbo.KhachHang kh ON dh.MaKH = kh.MaKH
    INNER JOIN dbo.ChiTietDonHang ct ON dh.MaDH = ct.MaDH
    INNER JOIN dbo.SanPham sp ON ct.MaSP = sp.MaSP
    WHERE dh.MaDH = @MaDH
);
GO

/* ==========================================================================
   3. 5 TRIGGERS TỰ ĐỘNG (SET-BASED, AN TOÀN VỚI ĐỒNG BỘ XML)
   ========================================================================== */

-- 3.1 Trigger tự động điền DonGia từ SanPham và tính lại TamTinh, GiamGia, PhiVanChuyen, TongTien
CREATE TRIGGER dbo.trg_ChiTietDonHang_TuDongTinhTien
ON dbo.ChiTietDonHang
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF TRIGGER_NESTLEVEL(OBJECT_ID(N'dbo.trg_ChiTietDonHang_TuDongTinhTien')) > 1 RETURN;

    -- Tự động điền DonGia từ SanPham.GiaBan nếu DonGia chưa nhập (<= 0)
    IF EXISTS (SELECT 1 FROM inserted WHERE DonGia <= 0)
    BEGIN
        UPDATE ct
        SET ct.DonGia = sp.GiaBan
        FROM dbo.ChiTietDonHang ct
        INNER JOIN inserted i ON ct.MaDH = i.MaDH AND ct.MaSP = i.MaSP
        INNER JOIN dbo.SanPham sp ON ct.MaSP = sp.MaSP
        WHERE i.DonGia <= 0;
    END

    -- Xác định tập các MaDH bị ảnh hưởng
    ;WITH AffectedOrders AS (
        SELECT MaDH FROM inserted
        UNION
        SELECT MaDH FROM deleted
    ),
    OrderTotals AS (
        SELECT a.MaDH,
               ISNULL(SUM(ct.ThanhTien), 0) AS NewTamTinh
        FROM AffectedOrders a
        LEFT JOIN dbo.ChiTietDonHang ct ON a.MaDH = ct.MaDH
        GROUP BY a.MaDH
    )
    UPDATE dh
    SET dh.TamTinh = t.NewTamTinh,
        dh.GiamGia = dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, t.NewTamTinh),
        dh.PhiVanChuyen = dbo.fn_TinhPhiVanChuyen(t.NewTamTinh),
        dh.TongTien = CASE
            WHEN t.NewTamTinh - dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, t.NewTamTinh) + dbo.fn_TinhPhiVanChuyen(t.NewTamTinh) < 0
                THEN 0
            ELSE t.NewTamTinh - dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, t.NewTamTinh) + dbo.fn_TinhPhiVanChuyen(t.NewTamTinh)
        END
    FROM dbo.DonHang dh
    INNER JOIN OrderTotals t ON dh.MaDH = t.MaDH;
END
GO

-- 3.2 Trigger tự tính lại tổng tiền khi áp dụng hoặc đổi mã Voucher trên DonHang
CREATE TRIGGER dbo.trg_DonHang_CapNhatKhiDoiVoucher
ON dbo.DonHang
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(MaVoucher) OR TRIGGER_NESTLEVEL(OBJECT_ID(N'dbo.trg_DonHang_CapNhatKhiDoiVoucher')) > 1 RETURN;

    UPDATE dh
    SET dh.GiamGia = dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, dh.TamTinh),
        dh.PhiVanChuyen = dbo.fn_TinhPhiVanChuyen(dh.TamTinh),
        dh.TongTien = CASE
            WHEN dh.TamTinh - dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, dh.TamTinh) + dbo.fn_TinhPhiVanChuyen(dh.TamTinh) < 0
                THEN 0
            ELSE dh.TamTinh - dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, dh.TamTinh) + dbo.fn_TinhPhiVanChuyen(dh.TamTinh)
        END
    FROM dbo.DonHang dh
    INNER JOIN inserted i ON dh.MaDH = i.MaDH;
END
GO

-- 3.3 Trigger kiểm soát tồn kho, tự trừ/hoàn SanPham.SoLuongTon & ghi LichSuTonKho
CREATE TRIGGER dbo.trg_ChiTietDonHang_QuanLyTonKho
ON dbo.ChiTietDonHang
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Bỏ qua trừ tồn kho khi đang chạy chế độ đồng bộ lịch sử từ XML
    IF TRY_CAST(SESSION_CONTEXT(N'IsSyncMode') AS INT) = 1 RETURN;

    DECLARE @Actor NVARCHAR(80) = ISNULL(CAST(SESSION_CONTEXT(N'CurrentUser') AS NVARCHAR(80)), SYSTEM_USER);

    DECLARE @Delta TABLE (
        MaSP NVARCHAR(20),
        MaDH NVARCHAR(20),
        BienDong INT,
        LyDo NVARCHAR(250)
    );

    INSERT INTO @Delta (MaSP, MaDH, BienDong, LyDo)
    SELECT COALESCE(i.MaSP, d.MaSP),
           COALESCE(i.MaDH, d.MaDH),
           ISNULL(d.SoLuong, 0) - ISNULL(i.SoLuong, 0),
           CASE
               WHEN d.MaSP IS NULL THEN N'Xuất bán theo đơn hàng ' + i.MaDH
               WHEN i.MaSP IS NULL THEN N'Hoàn kho do xóa dòng khỏi đơn ' + d.MaDH
               ELSE N'Điều chỉnh số lượng trên đơn ' + i.MaDH
           END
    FROM inserted i
    FULL OUTER JOIN deleted d ON i.MaDH = d.MaDH AND i.MaSP = d.MaSP
    WHERE ISNULL(d.SoLuong, 0) - ISNULL(i.SoLuong, 0) <> 0;

    IF NOT EXISTS (SELECT 1 FROM @Delta) RETURN;

    -- Kiểm tra xem có sản phẩm nào sẽ bị âm tồn kho không
    IF EXISTS (
        SELECT 1
        FROM (SELECT MaSP, SUM(BienDong) AS TongBienDong FROM @Delta GROUP BY MaSP) x
        INNER JOIN dbo.SanPham sp ON sp.MaSP = x.MaSP
        WHERE sp.SoLuongTon + x.TongBienDong < 0
    )
    BEGIN
        RAISERROR(N'Không đủ số lượng tồn kho cho sản phẩm đã chọn!', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- Ghi lịch sử biến động tồn kho
    INSERT INTO dbo.LichSuTonKho (MaSP, MaDH, BienDong, TonTruoc, TonSau, LyDo, NguoiThucHien)
    SELECT dt.MaSP,
           dt.MaDH,
           dt.BienDong,
           sp.SoLuongTon,
           sp.SoLuongTon + dt.BienDong,
           dt.LyDo,
           @Actor
    FROM @Delta dt
    INNER JOIN dbo.SanPham sp ON sp.MaSP = dt.MaSP;

    -- Cập nhật số lượng tồn kho
    UPDATE sp
    SET sp.SoLuongTon = sp.SoLuongTon + x.TongBienDong
    FROM dbo.SanPham sp
    INNER JOIN (SELECT MaSP, SUM(BienDong) AS TongBienDong FROM @Delta GROUP BY MaSP) x
        ON sp.MaSP = x.MaSP;
END
GO

-- 3.4 Trigger tự động hoàn tồn kho khi đơn hàng chuyển sang trạng thái 'Đã hủy'
CREATE TRIGGER dbo.trg_DonHang_HoanKhoKhiHuy
ON dbo.DonHang
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF TRY_CAST(SESSION_CONTEXT(N'IsSyncMode') AS INT) = 1 RETURN;
    IF NOT UPDATE(TrangThai) RETURN;

    DECLARE @Actor NVARCHAR(80) = ISNULL(CAST(SESSION_CONTEXT(N'CurrentUser') AS NVARCHAR(80)), SYSTEM_USER);

    DECLARE @Restock TABLE (
        MaSP NVARCHAR(20),
        MaDH NVARCHAR(20),
        SoLuongHoan INT
    );

    INSERT INTO @Restock (MaSP, MaDH, SoLuongHoan)
    SELECT ct.MaSP, ct.MaDH, ct.SoLuong
    FROM inserted i
    INNER JOIN deleted d ON i.MaDH = d.MaDH
    INNER JOIN dbo.ChiTietDonHang ct ON ct.MaDH = i.MaDH
    WHERE ISNULL(d.TrangThai, N'') <> N'Đã hủy'
      AND i.TrangThai = N'Đã hủy';

    IF NOT EXISTS (SELECT 1 FROM @Restock) RETURN;

    INSERT INTO dbo.LichSuTonKho (MaSP, MaDH, BienDong, TonTruoc, TonSau, LyDo, NguoiThucHien)
    SELECT r.MaSP,
           r.MaDH,
           r.SoLuongHoan,
           sp.SoLuongTon,
           sp.SoLuongTon + r.SoLuongHoan,
           N'Hoàn kho tự động do hủy đơn hàng ' + r.MaDH,
           @Actor
    FROM @Restock r
    INNER JOIN dbo.SanPham sp ON sp.MaSP = r.MaSP;

    UPDATE sp
    SET sp.SoLuongTon = sp.SoLuongTon + x.TongHoan
    FROM dbo.SanPham sp
    INNER JOIN (SELECT MaSP, SUM(SoLuongHoan) AS TongHoan FROM @Restock GROUP BY MaSP) x
        ON sp.MaSP = x.MaSP;
END
GO

-- 3.5 Trigger tự động trừ 1 lượt sử dụng Voucher khi tạo đơn hàng mới
CREATE TRIGGER dbo.trg_DonHang_TruLuotVoucher
ON dbo.DonHang
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF TRY_CAST(SESSION_CONTEXT(N'IsSyncMode') AS INT) = 1 RETURN;

    UPDATE v
    SET v.SoLuotConLai = CASE WHEN v.SoLuotConLai > u.SoLanDung THEN v.SoLuotConLai - u.SoLanDung ELSE 0 END
    FROM dbo.Voucher v
    INNER JOIN (
        SELECT MaVoucher, COUNT(*) AS SoLanDung
        FROM inserted
        WHERE MaVoucher IS NOT NULL AND LTRIM(RTRIM(MaVoucher)) <> N''
        GROUP BY MaVoucher
    ) u ON v.MaVoucher = u.MaVoucher;
END
GO

/* ==========================================================================
   4. 4 VIEWS NGHIỆP VỤ
   ========================================================================== */

CREATE VIEW dbo.vw_HoaDonTongHop
AS
SELECT dh.MaDH,
       dh.NgayDat,
       kh.MaKH,
       kh.HoTen AS KhachHang,
       dbo.fn_XepHangKhachHang(kh.MaKH) AS HangThanhVien,
       ISNULL(SUM(ct.SoLuong), 0) AS TongSoLuong,
       dh.TamTinh,
       ISNULL(dh.MaVoucher, N'—') AS MaVoucher,
       dh.GiamGia,
       dh.PhiVanChuyen,
       dh.TongTien AS TongThanhToan,
       dh.TrangThai
FROM dbo.DonHang dh
INNER JOIN dbo.KhachHang kh ON dh.MaKH = kh.MaKH
LEFT JOIN dbo.ChiTietDonHang ct ON dh.MaDH = ct.MaDH
GROUP BY dh.MaDH, dh.NgayDat, kh.MaKH, kh.HoTen, dh.TamTinh, dh.MaVoucher, dh.GiamGia, dh.PhiVanChuyen, dh.TongTien, dh.TrangThai;
GO

CREATE VIEW dbo.vw_KhachHangXepHang
AS
SELECT kh.MaKH,
       kh.HoTen,
       kh.Email,
       kh.SoDienThoai,
       kh.DiaChi,
       COUNT(CASE WHEN ISNULL(dh.TrangThai, N'') <> N'Đã hủy' THEN dh.MaDH END) AS SoDonHopLe,
       ISNULL(SUM(CASE WHEN ISNULL(dh.TrangThai, N'') <> N'Đã hủy' THEN dh.TongTien ELSE 0 END), 0) AS TongChiTieu,
       dbo.fn_XepHangKhachHang(kh.MaKH) AS HangThanhVien
FROM dbo.KhachHang kh
LEFT JOIN dbo.DonHang dh ON kh.MaKH = dh.MaKH
GROUP BY kh.MaKH, kh.HoTen, kh.Email, kh.SoDienThoai, kh.DiaChi;
GO

CREATE VIEW dbo.vw_DoanhThuTheoDanhMuc
AS
SELECT sp.DanhMuc,
       COUNT(DISTINCT sp.MaSP) AS SoMauSanPham,
       ISNULL(SUM(CASE WHEN ISNULL(dh.TrangThai, N'') <> N'Đã hủy' THEN ct.SoLuong ELSE 0 END), 0) AS SoLuongDaBan,
       ISNULL(SUM(CASE WHEN ISNULL(dh.TrangThai, N'') <> N'Đã hủy' THEN ct.ThanhTien ELSE 0 END), 0) AS DoanhThuBanHang
FROM dbo.SanPham sp
LEFT JOIN dbo.ChiTietDonHang ct ON sp.MaSP = ct.MaSP
LEFT JOIN dbo.DonHang dh ON ct.MaDH = dh.MaDH
GROUP BY sp.DanhMuc;
GO

CREATE VIEW dbo.vw_DanhSachTaiKhoanHeThong
AS
SELECT tk.MaTK AS MaNguoiDung,
       tk.TenDangNhap,
       tk.HoTen,
       tk.Email,
       tk.SoDienThoai,
       vt.MaVaiTro,
       vt.TenVaiTro,
       tk.TrangThai
FROM dbo.TaiKhoan tk
INNER JOIN dbo.VaiTro vt ON tk.MaVaiTro = vt.MaVaiTro
UNION ALL
SELECT kh.MaKH AS MaNguoiDung,
       kh.Email AS TenDangNhap,
       kh.HoTen,
       kh.Email,
       kh.SoDienThoai,
       N'Customer' AS MaVaiTro,
       N'Khách hàng (' + dbo.fn_XepHangKhachHang(kh.MaKH) + N')' AS TenVaiTro,
       N'Hoạt động' AS TrangThai
FROM dbo.KhachHang kh;
GO

/* ==========================================================================
   5. 2 STORED PROCEDURES
   ========================================================================== */

CREATE PROCEDURE dbo.sp_TinhLaiToanBoHoaDon
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Calc AS (
        SELECT dh.MaDH,
               ISNULL(SUM(ct.ThanhTien), 0) AS NewTamTinh
        FROM dbo.DonHang dh
        LEFT JOIN dbo.ChiTietDonHang ct ON dh.MaDH = ct.MaDH
        GROUP BY dh.MaDH
    )
    UPDATE dh
    SET dh.TamTinh = c.NewTamTinh,
        dh.GiamGia = dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, c.NewTamTinh),
        dh.PhiVanChuyen = dbo.fn_TinhPhiVanChuyen(c.NewTamTinh),
        dh.TongTien = CASE
            WHEN c.NewTamTinh - dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, c.NewTamTinh) + dbo.fn_TinhPhiVanChuyen(c.NewTamTinh) < 0
                THEN 0
            ELSE c.NewTamTinh - dbo.fn_TinhGiamGiaVoucher(dh.MaVoucher, c.NewTamTinh) + dbo.fn_TinhPhiVanChuyen(c.NewTamTinh)
        END
    FROM dbo.DonHang dh
    INNER JOIN Calc c ON dh.MaDH = c.MaDH;
END
GO

CREATE PROCEDURE dbo.sp_ThemChiTietHoaDon
    @MaDH NVARCHAR(20),
    @MaSP NVARCHAR(20),
    @SoLuong INT
AS
BEGIN
    SET NOCOUNT ON;
    IF @SoLuong <= 0
    BEGIN
        RAISERROR(N'Số lượng mua phải lớn hơn 0.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.ChiTietDonHang WHERE MaDH = @MaDH AND MaSP = @MaSP)
    BEGIN
        UPDATE dbo.ChiTietDonHang
        SET SoLuong = SoLuong + @SoLuong
        WHERE MaDH = @MaDH AND MaSP = @MaSP;
    END
    ELSE
    BEGIN
        -- DonGia = 0 để Trigger trg_ChiTietDonHang_TuDongTinhTien tự lấy giá từ bảng SanPham
        INSERT INTO dbo.ChiTietDonHang (MaDH, MaSP, SoLuong, DonGia)
        VALUES (@MaDH, @MaSP, @SoLuong, 0);
    END
END
GO
