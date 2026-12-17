using System;
using System.Collections.Generic;
using System.Linq;

namespace ChamNha.Models
{
    public class SanPham
    {
        public string MaSP { get; set; }
        public string TenSP { get; set; }
        public string DanhMuc { get; set; }
        public string ChatLieu { get; set; }
        public string KichThuoc { get; set; }
        public string MauSac { get; set; }
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; }
        public string BaoHanh { get; set; }
        public string XuatXu { get; set; }
        public string HinhAnh { get; set; }
    }

    public class CartLineViewModel
    {
        public SanPham Product { get; set; }
        public int Quantity { get; set; }
        public decimal Total { get { return Product == null ? 0 : Product.GiaBan * Quantity; } }
    }

    [Serializable]
    public class CartItem
    {
        public string MaSP { get; set; }
        public int SoLuong { get; set; }
    }

    public class KhachHang
    {
        public string MaKH { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string MatKhau { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
    }

    public class CapNhatKhachHangViewModel
    {
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string MatKhau { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
    }

    public class RegisterViewModel
    {
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public string MatKhau { get; set; }
        public string XacNhanMatKhau { get; set; }
    }

    public class Voucher
    {
        public string MaVoucher { get; set; }
        public string MoTa { get; set; }
        public string LoaiGiam { get; set; } // "PhanTram" hoặc "TienMat"
        public decimal GiaTri { get; set; }
        public decimal GiamToiDa { get; set; }
        public decimal DonToiThieu { get; set; }
        public int SoLuotConLai { get; set; }
        public string TrangThai { get; set; }
    }

    public class DanhGiaSanPham
    {
        public string MaDG { get; set; }
        public string MaSP { get; set; }
        public string TenSP { get; set; }
        public string TenKhachHang { get; set; }
        public int SoSao { get; set; }
        public string NoiDung { get; set; }
        public string NgayDanhGia { get; set; }
    }

    public class LienHeTuVan
    {
        public string MaLH { get; set; }
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string KhongGian { get; set; }
        public string GhiChu { get; set; }
        public string NgayGui { get; set; }
        public string TrangThai { get; set; }
    }

    public class CheckoutViewModel
    {
        public string NguoiNhan { get; set; }
        public string Email { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChiGiaoHang { get; set; }
        public string PhuongThucThanhToan { get; set; }
        public string GhiChu { get; set; }
        public string MaVoucher { get; set; }
        public decimal GiamGia { get; set; }
        public List<CartLineViewModel> Items { get; set; }
        public decimal SubTotal { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal GrandTotal { get { return Math.Max(0m, SubTotal - GiamGia + ShippingFee); } }
    }

    public class ChiTietDonHangViewModel
    {
        public string MaDH { get; set; }
        public string TenKhachHang { get; set; }
        public string NgayDat { get; set; }
        public string MaSP { get; set; }
        public string TenSP { get; set; }
        public string HinhAnh { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public string TrangThai { get; set; }
        public decimal ThanhTien { get { return SoLuong * DonGia; } }
    }

    public class OrderSummaryViewModel
    {
        public string MaDH { get; set; }
        public string MaKH { get; set; }
        public string TenKhachHang { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChiGiaoHang { get; set; }
        public string NgayDat { get; set; }
        public string TrangThai { get; set; }
        public string PhuongThucThanhToan { get; set; }
        public string GhiChu { get; set; }
        public string MaVoucher { get; set; }
        public decimal GiamGia { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public List<ChiTietDonHangViewModel> Items { get; set; }
        public int TongSoLuong { get { return Items == null ? 0 : Items.Sum(x => x.SoLuong); } }
        public decimal TongTienHang { get { return Items == null ? 0 : Items.Sum(x => x.ThanhTien); } }
        public decimal TongThanhToan { get { return Math.Max(0m, TongTienHang - GiamGia + PhiVanChuyen); } }
    }

    public class CustomerOrderStat
    {
        public int SoDonHang { get; set; }
        public decimal TongChiTieu { get; set; }
    }

    public class CategorySummaryItem
    {
        public string DanhMuc { get; set; }
        public int SoSanPham { get; set; }
        public int TongTon { get; set; }
        public decimal GiaTriTon { get; set; }
        public string AnhDaiDien { get; set; }
    }

    public class ProductDetailViewModel
    {
        public SanPham Product { get; set; }
        public List<SanPham> RelatedProducts { get; set; }
        public List<DanhGiaSanPham> Reviews { get; set; }
        public double AverageRating { get; set; }
        public bool IsWishlisted { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public List<SanPham> Products { get; set; }
        public int TongNodeDOM { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalStock { get; set; }
        public int LowStockCount { get; set; }
        public int PendingConsultations { get; set; }
        public int ActiveVouchers { get; set; }
        public int TotalReviews { get; set; }
        public List<OrderSummaryViewModel> RecentOrders { get; set; }
        public List<SanPham> LowStockProducts { get; set; }
        public List<CategorySummaryItem> CategoryStats { get; set; }
    }

    public class AdminCustomersViewModel
    {
        public List<KhachHang> Customers { get; set; }
        public Dictionary<string, CustomerOrderStat> CustomerStats { get; set; }
        public string Query { get; set; }
    }

    public class AdminConsultationsViewModel
    {
        public List<LienHeTuVan> Consultations { get; set; }
        public List<DanhGiaSanPham> Reviews { get; set; }
        public string ActiveTab { get; set; }
    }

    public class OrderAggregateRow
    {
        public string MaSP { get; set; }
        public string TenSP { get; set; }
        public int SoLuong { get; set; }
        public decimal ThanhTien { get; set; }
    }

    public class OrderLabViewModel
    {
        public List<string> OrderNumbers { get; set; }
        public List<KhachHang> Customers { get; set; }
        public List<SanPham> Items { get; set; }
        public List<ChiTietDonHangViewModel> OrderDetails { get; set; }
        public List<OrderAggregateRow> CustomerItems { get; set; }
        public List<OrderSummaryViewModel> AllOrders { get; set; }
        public Dictionary<string, CustomerOrderStat> CustomerStats { get; set; }
        public string StatusFilter { get; set; }
        public string OrderCustomerName { get; set; }
        public string OrderDate { get; set; }
        public string OrderStatus { get; set; }
        public string SelectedOrder { get; set; }
        public string SelectedCustomer { get; set; }
        public string CustomerName { get; set; }
        public decimal OrderTotal { get; set; }
        public decimal CustomerTotal { get; set; }
        public string ViewMode { get; set; }
    }

    public class XmlDocumentProductViewModel
    {
        public List<SanPham> Products { get; set; }
        public string SearchCode { get; set; }
        public string CodeSnippet { get; set; }
        public string ExecutionLog { get; set; }
    }

    public class AdminProductsViewModel
    {
        public List<SanPham> Products { get; set; }
        public List<string> Categories { get; set; }
        public string CodeSnippet { get; set; }
    }

    public class TaiKhoanHeThong
    {
        public string MaTK { get; set; }
        public string TenDangNhap { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string MatKhau { get; set; }
        public string MaVaiTro { get; set; }
        public string TenVaiTro { get; set; }
        public string SoDienThoai { get; set; }
        public string TrangThai { get; set; }
        public string NgayTao { get; set; }
    }

    public class AdminAccountsViewModel
    {
        public List<TaiKhoanHeThong> StaffAccounts { get; set; }
        public List<KhachHang> CustomerAccounts { get; set; }
        public Dictionary<string, CustomerOrderStat> CustomerStats { get; set; }
        public string RoleFilter { get; set; }
    }

    public class SqlObjectInfo
    {
        public string TenDoiTuong { get; set; }
        public string MaLoai { get; set; }
        public string LoaiHienThi { get; set; }
        public string MoTa { get; set; }
    }

    public class SqlXmlViewModel
    {
        public string Message { get; set; }
        public string CodeSnippet { get; set; }
        public string ResultFile { get; set; }
        public string ResultXml { get; set; }
        public string SelectedView { get; set; }
        public string SelectedViewTitle { get; set; }
        public System.Data.DataTable SqlTable { get; set; }
        public List<SqlObjectInfo> SqlObjects { get; set; }
    }

    public class InventoryReportViewModel
    {
        public List<SanPham> Products { get; set; }
        public int TotalStock { get; set; }
        public decimal TotalValue { get; set; }
        public string ReportUrl { get; set; }
        public string CodeSnippet { get; set; }
        public string XsltSnippet { get; set; }
    }
}
