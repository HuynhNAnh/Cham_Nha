using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using ChamNha.Models;

namespace ChamNha.Services
{
    public class ExportService
    {
        private readonly string applicationPath;
        private readonly string appDataPath;
        private readonly XmlCoreService core;

        public ExportService(string appPath)
        {
            applicationPath = appPath;
            appDataPath = Path.Combine(appPath, "App_Data");
            core = new XmlCoreService(appPath);
        }

        private static string Stamp { get { return DateTime.Now.ToString("yyyyMMdd"); } }
        private static string NowText { get { return DateTime.Now.ToString("dd/MM/yyyy HH:mm"); } }

        // =========================================================================
        // 1. TẠO TÀI LIỆU XML CHUẨN THEO TỪNG PHÂN HỆ / HÓA ĐƠN
        // =========================================================================
        public XDocument BuildXmlDocument(string loai, string maDH, out string fileName)
        {
            var key = (loai ?? "sanpham").Trim().ToLowerInvariant();
            switch (key)
            {
                case "danhmuc":
                    {
                        var cats = core.LayThongKeDanhMuc();
                        fileName = "DanhSachDanhMuc_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachDanhMuc",
                                new XAttribute("NgayXuat", NowText),
                                cats.Select((c, i) => new XElement("DanhMuc",
                                    new XElement("MaDM", "DM" + (i + 1).ToString("D3")),
                                    new XElement("TenDanhMuc", c.DanhMuc),
                                    new XElement("SoSanPham", c.SoSanPham),
                                    new XElement("TongTonKho", c.TongTon),
                                    new XElement("GiaTriTon", c.GiaTriTon.ToString(CultureInfo.InvariantCulture))))));
                    }

                case "donhang":
                    {
                        var orders = core.LayDanhSachDonHangTongHop();
                        var totalRev = orders.Where(o => !string.Equals(o.TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase)).Sum(o => o.TongThanhToan);
                        fileName = "DanhSachDonHang_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachDonHang",
                                new XAttribute("NgayXuat", NowText),
                                new XAttribute("TongDoanhThu", totalRev.ToString("N0")),
                                orders.Select(o => new XElement("DonHang",
                                    new XAttribute("MaDH", o.MaDH ?? ""),
                                    new XAttribute("NgayDat", o.NgayDat ?? ""),
                                    new XAttribute("TrangThai", o.TrangThai ?? ""),
                                    new XElement("MaKH", o.MaKH ?? ""),
                                    new XElement("TenKhachHang", o.TenKhachHang ?? ""),
                                    new XElement("SoDienThoai", o.SoDienThoai ?? ""),
                                    new XElement("DiaChiGiaoHang", o.DiaChiGiaoHang ?? ""),
                                    new XElement("PhuongThucThanhToan", o.PhuongThucThanhToan ?? ""),
                                    new XElement("MaVoucher", o.MaVoucher ?? ""),
                                    new XElement("GiamGia", o.GiamGia.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("TongSoLuong", o.TongSoLuong),
                                    new XElement("TongThanhToan", o.TongThanhToan.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("TongThanhToanHienThi", o.TongThanhToan.ToString("N0")),
                                    new XElement("ChiTiet",
                                        (o.Items ?? new List<ChiTietDonHangViewModel>()).Select(it => new XElement("SanPham",
                                            new XElement("MaSP", it.MaSP),
                                            new XElement("TenSP", it.TenSP),
                                            new XElement("SoLuong", it.SoLuong),
                                            new XElement("DonGia", it.DonGia.ToString(CultureInfo.InvariantCulture)),
                                            new XElement("ThanhTien", it.ThanhTien.ToString(CultureInfo.InvariantCulture)))))))));
                    }

                case "hoadon":
                    {
                        var order = core.LayDonHangTheoMa(maDH) ?? core.LayDanhSachDonHangTongHop().FirstOrDefault();
                        if (order == null)
                        {
                            fileName = "HoaDon_Trong.xml";
                            return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), new XElement("HoaDon"));
                        }
                        fileName = "HoaDon_" + order.MaDH + "_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("HoaDon",
                                new XAttribute("MaDH", order.MaDH ?? ""),
                                new XAttribute("NgayDat", order.NgayDat ?? ""),
                                new XAttribute("TrangThai", order.TrangThai ?? ""),
                                new XAttribute("NgayXuat", NowText),
                                new XElement("KhachHang",
                                    new XElement("MaKH", order.MaKH ?? ""),
                                    new XElement("HoTen", order.TenKhachHang ?? ""),
                                    new XElement("SoDienThoai", order.SoDienThoai ?? ""),
                                    new XElement("DiaChi", order.DiaChiGiaoHang ?? "")),
                                new XElement("ChiTiet",
                                    (order.Items ?? new List<ChiTietDonHangViewModel>()).Select(it => new XElement("SanPham",
                                        new XElement("MaSP", it.MaSP),
                                        new XElement("TenSP", it.TenSP),
                                        new XElement("SoLuong", it.SoLuong),
                                        new XElement("DonGia", it.DonGia.ToString(CultureInfo.InvariantCulture)),
                                        new XElement("DonGiaHienThi", it.DonGia.ToString("N0")),
                                        new XElement("ThanhTien", it.ThanhTien.ToString(CultureInfo.InvariantCulture)),
                                        new XElement("ThanhTienHienThi", it.ThanhTien.ToString("N0"))))),
                                new XElement("ThanhToan",
                                    new XElement("PhuongThuc", order.PhuongThucThanhToan ?? ""),
                                    new XElement("TamTinh", order.TongTienHang.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("TamTinhHienThi", order.TongTienHang.ToString("N0")),
                                    new XElement("MaVoucher", order.MaVoucher ?? ""),
                                    new XElement("GiamGia", order.GiamGia.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("GiamGiaHienThi", order.GiamGia.ToString("N0")),
                                    new XElement("PhiVanChuyen", order.PhiVanChuyen.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("PhiVanChuyenHienThi", order.PhiVanChuyen == 0 ? "Miễn phí" : order.PhiVanChuyen.ToString("N0") + " ₫"),
                                    new XElement("TongThanhToan", order.TongThanhToan.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("TongThanhToanHienThi", order.TongThanhToan.ToString("N0")))));
                    }

                case "khachhang":
                    {
                        var customers = core.LayDanhSachKhachHang();
                        var stats = core.LayThongKeKhachHang();
                        decimal totalSpend = 0m;
                        var elements = customers.Select(c =>
                        {
                            CustomerOrderStat st;
                            stats.TryGetValue(c.MaKH, out st);
                            var orders = st != null ? st.SoDonHang : 0;
                            var spend = st != null ? st.TongChiTieu : 0m;
                            totalSpend += spend;
                            var tier = spend >= 30000000m ? "VIP" : (spend >= 10000000m ? "Thân thiết" : "Thành viên");
                            return new XElement("KhachHang",
                                new XElement("MaKH", c.MaKH ?? ""),
                                new XElement("HoTen", c.HoTen ?? ""),
                                new XElement("Email", c.Email ?? ""),
                                new XElement("SoDienThoai", c.SoDienThoai ?? ""),
                                new XElement("DiaChi", c.DiaChi ?? ""),
                                new XElement("HangThanhVien", tier),
                                new XElement("SoDonHang", orders),
                                new XElement("TongChiTieu", spend.ToString(CultureInfo.InvariantCulture)),
                                new XElement("TongChiTieuHienThi", spend.ToString("N0")));
                        }).ToList();

                        fileName = "DanhSachKhachHang_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachKhachHang",
                                new XAttribute("NgayXuat", NowText),
                                new XAttribute("TongChiTieu", totalSpend.ToString("N0")),
                                elements));
                    }

                case "voucher":
                    {
                        var list = core.LayDanhSachVoucher();
                        fileName = "DanhSachVoucher_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachVoucher",
                                new XAttribute("NgayXuat", NowText),
                                list.Select(v => new XElement("Voucher",
                                    new XElement("MaVoucher", v.MaVoucher),
                                    new XElement("MoTa", v.MoTa),
                                    new XElement("LoaiGiam", v.LoaiGiam),
                                    new XElement("GiaTri", v.GiaTri.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("GiamToiDa", v.GiamToiDa.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("DonToiThieu", v.DonToiThieu.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("SoLuotConLai", v.SoLuotConLai),
                                    new XElement("TrangThai", v.TrangThai)))));
                    }

                case "tuvan":
                    {
                        var list = core.LayDanhSachLienHe();
                        fileName = "LichHenTuVan_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachTuVan",
                                new XAttribute("NgayXuat", NowText),
                                list.Select(t => new XElement("YeuCau",
                                    new XElement("MaLH", t.MaLH),
                                    new XElement("HoTen", t.HoTen),
                                    new XElement("SoDienThoai", t.SoDienThoai),
                                    new XElement("KhongGian", t.KhongGian),
                                    new XElement("GhiChu", t.GhiChu),
                                    new XElement("NgayGui", t.NgayGui),
                                    new XElement("TrangThai", t.TrangThai)))));
                    }

                case "danhgia":
                    {
                        var list = core.LayDanhGiaSanPham();
                        fileName = "DanhGiaSanPham_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachDanhGia",
                                new XAttribute("NgayXuat", NowText),
                                list.Select(r => new XElement("DanhGia",
                                    new XElement("MaDG", r.MaDG),
                                    new XElement("MaSP", r.MaSP),
                                    new XElement("TenSP", r.TenSP),
                                    new XElement("TenKhachHang", r.TenKhachHang),
                                    new XElement("SoSao", r.SoSao),
                                    new XElement("NoiDung", r.NoiDung),
                                    new XElement("NgayDanhGia", r.NgayDanhGia)))));
                    }

                case "tonkho":
                    {
                        var products = core.LayDanhSachSanPham();
                        fileName = "BaoCaoTonKho_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("BaoCao",
                                new XAttribute("NgayXuat", NowText),
                                products.Select(x => new XElement("SanPham",
                                    new XElement("MaSP", x.MaSP),
                                    new XElement("TenSP", x.TenSP),
                                    new XElement("DanhMuc", x.DanhMuc),
                                    new XElement("ChatLieu", x.ChatLieu),
                                    new XElement("GiaBan", x.GiaBan.ToString("N0")),
                                    new XElement("SoLuongTon", x.SoLuongTon),
                                    new XElement("ThanhTien", (x.GiaBan * x.SoLuongTon).ToString("N0")))),
                                new XElement("TongGiaTriTatCaSanPham", products.Sum(x => x.GiaBan * x.SoLuongTon).ToString(CultureInfo.InvariantCulture))));
                    }

                default: // "sanpham"
                    {
                        var products = core.LayDanhSachSanPham();
                        fileName = "DanhSachSanPham_" + Stamp + ".xml";
                        return new XDocument(
                            new XDeclaration("1.0", "utf-8", "yes"),
                            new XElement("DanhSachSanPham",
                                new XAttribute("NgayXuat", NowText),
                                new XAttribute("TongTon", products.Sum(p => p.SoLuongTon)),
                                new XAttribute("TongGiaTri", products.Sum(p => p.GiaBan * p.SoLuongTon).ToString("N0")),
                                products.Select(p => new XElement("SanPham",
                                    new XElement("MaSP", p.MaSP),
                                    new XElement("TenSP", p.TenSP),
                                    new XElement("DanhMuc", p.DanhMuc),
                                    new XElement("ChatLieu", p.ChatLieu),
                                    new XElement("KichThuoc", p.KichThuoc),
                                    new XElement("MauSac", p.MauSac),
                                    new XElement("GiaBan", p.GiaBan.ToString(CultureInfo.InvariantCulture)),
                                    new XElement("GiaBanHienThi", p.GiaBan.ToString("N0")),
                                    new XElement("SoLuongTon", p.SoLuongTon),
                                    new XElement("BaoHanh", p.BaoHanh),
                                    new XElement("XuatXu", p.XuatXu),
                                    new XElement("HinhAnh", p.HinhAnh)))));
                    }
            }
        }

        public byte[] BuildXmlBytes(string loai, string maDH, out string fileName)
        {
            var doc = BuildXmlDocument(loai, maDH, out fileName);
            using (var ms = new MemoryStream())
            {
                using (var writer = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true }))
                    doc.Save(writer);
                return ms.ToArray();
            }
        }

        // =========================================================================
        // 2. BIẾN ĐỔI XSLT → HTML & TẢI TỆP MẪU .XSLT
        // =========================================================================
        public string ResolveXsltFileName(string loai)
        {
            switch ((loai ?? "").Trim().ToLowerInvariant())
            {
                case "tonkho": return "BaoCaoTonKho.xslt";
                case "donhang": return "DanhSachDonHang.xslt";
                case "khachhang": return "DanhSachKhachHang.xslt";
                case "hoadon": return "HoaDonBanHang.xslt";
                default: return "DanhSachSanPham.xslt";
            }
        }

        public byte[] GetXsltBytes(string loai, out string fileName)
        {
            fileName = ResolveXsltFileName(loai);
            var fullPath = Path.Combine(appDataPath, fileName);
            return File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : Encoding.UTF8.GetBytes("<!-- Không tìm thấy mẫu XSLT -->");
        }

        public string TransformXsltToHtml(string loai, string maDH)
        {
            string xmlFile;
            var doc = BuildXmlDocument(loai, maDH, out xmlFile);
            var xsltPath = Path.Combine(appDataPath, ResolveXsltFileName(loai));

            var transform = new XslCompiledTransform();
            transform.Load(xsltPath);
            using (var xmlReader = doc.CreateReader())
            using (var sw = new StringWriter())
            {
                transform.Transform(xmlReader, null, sw);
                return sw.ToString();
            }
        }

        // =========================================================================
        // 3. XUẤT FORM EXCEL (.XLS - SPREADSHEETML CHUẨN MICROSOFT EXCEL UTF-8)
        // =========================================================================
        public byte[] BuildExcelFormBytes(string loai, string maDH, out string fileName)
        {
            var key = (loai ?? "sanpham").Trim().ToLowerInvariant();
            if (key == "hoadon") return BuildInvoiceExcel(maDH, out fileName);

            string sheetName;
            string reportTitle;
            string subtitle;
            string[] headers;
            int[] widths;
            var rows = new List<ExcelCell[]>();
            ExcelCell[] footerRow = null;

            switch (key)
            {
                case "danhmuc":
                    {
                        var cats = core.LayThongKeDanhMuc();
                        fileName = "FormExcel_DanhMuc_" + Stamp + ".xls";
                        sheetName = "DanhMuc";
                        reportTitle = "DANH SÁCH DANH MỤC KHÔNG GIAN NỘI THẤT";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + cats.Count + " danh mục";
                        headers = new[] { "Mã DM", "Tên danh mục", "Số mẫu sản phẩm", "Tổng tồn kho", "Giá trị tồn kho (VNĐ)" };
                        widths = new[] { 90, 200, 130, 120, 160 };
                        for (int i = 0; i < cats.Count; i++)
                        {
                            var c = cats[i];
                            rows.Add(new[]
                            {
                                ExcelCell.Text("DM" + (i + 1).ToString("D3"), "Center"),
                                ExcelCell.Text(c.DanhMuc),
                                ExcelCell.Num(c.SoSanPham, "Int"),
                                ExcelCell.Num(c.TongTon, "Int"),
                                ExcelCell.Num(c.GiaTriTon, "Money")
                            });
                        }
                        footerRow = new[]
                        {
                            ExcelCell.Text("TỔNG CỘNG", "TotalLabel"),
                            ExcelCell.Text(cats.Count + " danh mục", "TotalLabel"),
                            ExcelCell.Num(cats.Sum(x => x.SoSanPham), "TotalInt"),
                            ExcelCell.Num(cats.Sum(x => x.TongTon), "TotalInt"),
                            ExcelCell.Num(cats.Sum(x => x.GiaTriTon), "TotalMoney")
                        };
                        break;
                    }

                case "donhang":
                    {
                        var orders = core.LayDanhSachDonHangTongHop();
                        var validRev = orders.Where(o => !string.Equals(o.TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase)).Sum(o => o.TongThanhToan);
                        fileName = "FormExcel_DonHang_" + Stamp + ".xls";
                        sheetName = "DonHang";
                        reportTitle = "BÁO CÁO DANH SÁCH ĐƠN HÀNG";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + orders.Count + " đơn hàng";
                        headers = new[] { "Mã đơn", "Khách hàng", "Số điện thoại", "Ngày đặt", "Phương thức TT", "Trạng thái", "SL", "Giảm giá (VNĐ)", "Tổng thanh toán (VNĐ)" };
                        widths = new[] { 80, 160, 110, 95, 190, 110, 55, 115, 145 };
                        foreach (var o in orders)
                        {
                            rows.Add(new[]
                            {
                                ExcelCell.Text(o.MaDH, "Center"),
                                ExcelCell.Text(o.TenKhachHang),
                                ExcelCell.Text(o.SoDienThoai),
                                ExcelCell.Text(o.NgayDat, "Center"),
                                ExcelCell.Text(o.PhuongThucThanhToan),
                                ExcelCell.Text(o.TrangThai, "Center"),
                                ExcelCell.Num(o.TongSoLuong, "Int"),
                                ExcelCell.Num(o.GiamGia, "Money"),
                                ExcelCell.Num(o.TongThanhToan, "Money")
                            });
                        }
                        footerRow = new[]
                        {
                            ExcelCell.Text("TỔNG CỘNG", "TotalLabel"),
                            ExcelCell.Text(orders.Count + " đơn hàng", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("Doanh thu hợp lệ", "TotalLabel"),
                            ExcelCell.Num(orders.Sum(x => x.TongSoLuong), "TotalInt"),
                            ExcelCell.Num(orders.Sum(x => x.GiamGia), "TotalMoney"),
                            ExcelCell.Num(validRev, "TotalMoney")
                        };
                        break;
                    }

                case "khachhang":
                    {
                        var customers = core.LayDanhSachKhachHang();
                        var stats = core.LayThongKeKhachHang();
                        decimal totalSpend = 0m;
                        int totalOrders = 0;
                        fileName = "FormExcel_KhachHang_" + Stamp + ".xls";
                        sheetName = "KhachHang";
                        reportTitle = "DANH SÁCH KHÁCH HÀNG THÀNH VIÊN (CRM)";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + customers.Count + " thành viên";
                        headers = new[] { "Mã KH", "Họ và tên", "Email", "Số điện thoại", "Địa chỉ", "Hạng thành viên", "Số đơn", "Tổng chi tiêu (VNĐ)" };
                        widths = new[] { 80, 160, 175, 115, 190, 110, 70, 145 };
                        foreach (var c in customers)
                        {
                            CustomerOrderStat st;
                            stats.TryGetValue(c.MaKH, out st);
                            var ord = st != null ? st.SoDonHang : 0;
                            var spend = st != null ? st.TongChiTieu : 0m;
                            totalOrders += ord;
                            totalSpend += spend;
                            var tier = spend >= 30000000m ? "VIP" : (spend >= 10000000m ? "Thân thiết" : "Thành viên");
                            rows.Add(new[]
                            {
                                ExcelCell.Text(c.MaKH, "Center"),
                                ExcelCell.Text(c.HoTen),
                                ExcelCell.Text(c.Email),
                                ExcelCell.Text(c.SoDienThoai),
                                ExcelCell.Text(c.DiaChi),
                                ExcelCell.Text(tier, "Center"),
                                ExcelCell.Num(ord, "Int"),
                                ExcelCell.Num(spend, "Money")
                            });
                        }
                        footerRow = new[]
                        {
                            ExcelCell.Text("TỔNG CỘNG", "TotalLabel"),
                            ExcelCell.Text(customers.Count + " khách hàng", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Num(totalOrders, "TotalInt"),
                            ExcelCell.Num(totalSpend, "TotalMoney")
                        };
                        break;
                    }

                case "voucher":
                    {
                        var list = core.LayDanhSachVoucher();
                        fileName = "FormExcel_Voucher_" + Stamp + ".xls";
                        sheetName = "Voucher";
                        reportTitle = "DANH SÁCH MÃ ƯU ĐÃI & KHUYẾN MÃI";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + list.Count + " chương trình";
                        headers = new[] { "Mã Voucher", "Mô tả chương trình", "Loại giảm", "Giá trị", "Giảm tối đa (VNĐ)", "Đơn tối thiểu (VNĐ)", "Lượt còn", "Trạng thái" };
                        widths = new[] { 110, 260, 95, 95, 125, 135, 80, 100 };
                        foreach (var v in list)
                        {
                            rows.Add(new[]
                            {
                                ExcelCell.Text(v.MaVoucher, "Center"),
                                ExcelCell.Text(v.MoTa),
                                ExcelCell.Text(v.LoaiGiam == "PhanTram" ? "Phần trăm (%)" : "Tiền mặt", "Center"),
                                ExcelCell.Num(v.GiaTri, "Money"),
                                ExcelCell.Num(v.GiamToiDa, "Money"),
                                ExcelCell.Num(v.DonToiThieu, "Money"),
                                ExcelCell.Num(v.SoLuotConLai, "Int"),
                                ExcelCell.Text(v.TrangThai, "Center")
                            });
                        }
                        break;
                    }

                case "tuvan":
                    {
                        var list = core.LayDanhSachLienHe();
                        fileName = "FormExcel_LichHenTuVan_" + Stamp + ".xls";
                        sheetName = "TuVan";
                        reportTitle = "DANH SÁCH LỊCH HẸN TƯ VẤN SHOWROOM";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + list.Count + " yêu cầu";
                        headers = new[] { "Mã LH", "Khách hàng", "Số điện thoại", "Không gian quan tâm", "Ghi chú nhu cầu", "Ngày gửi", "Trạng thái" };
                        widths = new[] { 75, 150, 115, 170, 280, 125, 105 };
                        foreach (var t in list)
                        {
                            rows.Add(new[]
                            {
                                ExcelCell.Text(t.MaLH, "Center"),
                                ExcelCell.Text(t.HoTen),
                                ExcelCell.Text(t.SoDienThoai),
                                ExcelCell.Text(t.KhongGian),
                                ExcelCell.Text(t.GhiChu),
                                ExcelCell.Text(t.NgayGui, "Center"),
                                ExcelCell.Text(t.TrangThai, "Center")
                            });
                        }
                        break;
                    }

                case "danhgia":
                    {
                        var list = core.LayDanhGiaSanPham();
                        fileName = "FormExcel_DanhGiaSanPham_" + Stamp + ".xls";
                        sheetName = "DanhGia";
                        reportTitle = "DANH SÁCH ĐÁNH GIÁ SẢN PHẨM";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + list.Count + " đánh giá";
                        headers = new[] { "Mã ĐG", "Mã SP", "Sản phẩm", "Khách hàng", "Số sao", "Nội dung nhận xét", "Ngày đánh giá" };
                        widths = new[] { 75, 75, 190, 145, 70, 300, 105 };
                        foreach (var r in list)
                        {
                            rows.Add(new[]
                            {
                                ExcelCell.Text(r.MaDG, "Center"),
                                ExcelCell.Text(r.MaSP, "Center"),
                                ExcelCell.Text(r.TenSP),
                                ExcelCell.Text(r.TenKhachHang),
                                ExcelCell.Num(r.SoSao, "Int"),
                                ExcelCell.Text(r.NoiDung),
                                ExcelCell.Text(r.NgayDanhGia, "Center")
                            });
                        }
                        break;
                    }

                case "tonkho":
                    {
                        var products = core.LayDanhSachSanPham();
                        fileName = "FormExcel_BaoCaoTonKho_" + Stamp + ".xls";
                        sheetName = "BaoCaoTonKho";
                        reportTitle = "BÁO CÁO TỒN KHO & GIÁ TRỊ HÀNG HÓA";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + products.Count + " mặt hàng";
                        headers = new[] { "Mã SP", "Tên sản phẩm", "Danh mục", "Chất liệu", "Đơn giá (VNĐ)", "Tồn kho", "Thành tiền (VNĐ)" };
                        widths = new[] { 80, 220, 115, 200, 130, 80, 150 };
                        foreach (var p in products)
                        {
                            rows.Add(new[]
                            {
                                ExcelCell.Text(p.MaSP, "Center"),
                                ExcelCell.Text(p.TenSP),
                                ExcelCell.Text(p.DanhMuc),
                                ExcelCell.Text(p.ChatLieu),
                                ExcelCell.Num(p.GiaBan, "Money"),
                                ExcelCell.Num(p.SoLuongTon, "Int"),
                                ExcelCell.Num(p.GiaBan * p.SoLuongTon, "Money")
                            });
                        }
                        footerRow = new[]
                        {
                            ExcelCell.Text("TỔNG CỘNG", "TotalLabel"),
                            ExcelCell.Text(products.Count + " mẫu thiết kế", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Num(products.Sum(x => x.SoLuongTon), "TotalInt"),
                            ExcelCell.Num(products.Sum(x => x.GiaBan * x.SoLuongTon), "TotalMoney")
                        };
                        break;
                    }

                default: // "sanpham"
                    {
                        var products = core.LayDanhSachSanPham();
                        fileName = "FormExcel_SanPham_" + Stamp + ".xls";
                        sheetName = "SanPham";
                        reportTitle = "DANH SÁCH SẢN PHẨM NỘI THẤT SHOWROOM";
                        subtitle = "Ngày xuất: " + NowText + " · Tổng: " + products.Count + " sản phẩm";
                        headers = new[] { "Mã SP", "Tên sản phẩm", "Danh mục", "Chất liệu", "Kích thước", "Màu sắc", "Giá bán (VNĐ)", "Tồn kho", "Bảo hành", "Xuất xứ" };
                        widths = new[] { 75, 210, 110, 180, 125, 105, 125, 75, 90, 105 };
                        foreach (var p in products)
                        {
                            rows.Add(new[]
                            {
                                ExcelCell.Text(p.MaSP, "Center"),
                                ExcelCell.Text(p.TenSP),
                                ExcelCell.Text(p.DanhMuc),
                                ExcelCell.Text(p.ChatLieu),
                                ExcelCell.Text(p.KichThuoc),
                                ExcelCell.Text(p.MauSac),
                                ExcelCell.Num(p.GiaBan, "Money"),
                                ExcelCell.Num(p.SoLuongTon, "Int"),
                                ExcelCell.Text(p.BaoHanh, "Center"),
                                ExcelCell.Text(p.XuatXu)
                            });
                        }
                        footerRow = new[]
                        {
                            ExcelCell.Text("TỔNG CỘNG", "TotalLabel"),
                            ExcelCell.Text(products.Count + " sản phẩm", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("Tổng tồn:", "TotalLabel"),
                            ExcelCell.Num(products.Sum(x => x.SoLuongTon), "TotalInt"),
                            ExcelCell.Text("", "TotalLabel"),
                            ExcelCell.Text("", "TotalLabel")
                        };
                        break;
                    }
            }

            var xml = BuildSpreadsheetMlTable(sheetName, reportTitle, subtitle, headers, widths, rows, footerRow);
            return Encoding.UTF8.GetBytes(xml);
        }

        private byte[] BuildInvoiceExcel(string maDH, out string fileName)
        {
            var order = core.LayDonHangTheoMa(maDH) ?? core.LayDanhSachDonHangTongHop().FirstOrDefault();
            var code = order != null ? order.MaDH : "TRONG";
            fileName = "FormExcel_HoaDon_" + code + "_" + Stamp + ".xls";

            var sb = new StringBuilder();
            AppendWorkbookHeader(sb);
            sb.AppendLine("  <Worksheet ss:Name=\"HoaDon_" + EscapeXml(code) + "\">");
            sb.AppendLine("    <Table>");
            foreach (var w in new[] { 55, 90, 260, 75, 130, 145 })
                sb.AppendLine("      <Column ss:Width=\"" + w + "\"/>");

            // Thương hiệu & Tiêu đề
            AppendMergedRow(sb, "NỘI THẤT CHẠM NHÀ — SHOWROOM ĐÀ NẴNG", "Brand", 5, 24);
            AppendMergedRow(sb, "HÓA ĐƠN BÁN HÀNG · MÃ ĐƠN " + code, "Title", 5, 28);
            AppendMergedRow(sb, "248 Nguyễn Văn Linh, Hải Châu, Đà Nẵng · Hotline: 0905 123 456 · Ngày xuất: " + NowText, "Subtitle", 5, 19);
            sb.AppendLine("      <Row ss:Height=\"10\"/>");

            if (order != null)
            {
                // Thông tin khách hàng & đơn hàng
                AppendInfoRow(sb, "Mã đơn hàng:", order.MaDH, "Ngày đặt:", order.NgayDat + " (" + order.TrangThai + ")");
                AppendInfoRow(sb, "Khách hàng:", order.TenKhachHang, "Số điện thoại:", order.SoDienThoai);
                AppendInfoRow(sb, "Địa chỉ giao:", order.DiaChiGiaoHang, "Thanh toán:", order.PhuongThucThanhToan);
                if (!string.IsNullOrWhiteSpace(order.GhiChu))
                    AppendInfoRow(sb, "Ghi chú:", order.GhiChu, "Mã ưu đãi:", string.IsNullOrWhiteSpace(order.MaVoucher) ? "Không" : order.MaVoucher);
                sb.AppendLine("      <Row ss:Height=\"12\"/>");

                // Bảng chi tiết mặt hàng
                sb.AppendLine("      <Row ss:Height=\"26\">");
                foreach (var h in new[] { "STT", "Mã SP", "Tên sản phẩm", "Số lượng", "Đơn giá (VNĐ)", "Thành tiền (VNĐ)" })
                    sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">" + EscapeXml(h) + "</Data></Cell>");
                sb.AppendLine("      </Row>");

                int stt = 1;
                foreach (var it in order.Items ?? new List<ChiTietDonHangViewModel>())
                {
                    sb.AppendLine("      <Row ss:Height=\"22\">");
                    sb.AppendLine("        <Cell ss:StyleID=\"Center\"><Data ss:Type=\"Number\">" + stt++ + "</Data></Cell>");
                    sb.AppendLine("        <Cell ss:StyleID=\"Center\"><Data ss:Type=\"String\">" + EscapeXml(it.MaSP) + "</Data></Cell>");
                    sb.AppendLine("        <Cell ss:StyleID=\"Cell\"><Data ss:Type=\"String\">" + EscapeXml(it.TenSP) + "</Data></Cell>");
                    sb.AppendLine("        <Cell ss:StyleID=\"Int\"><Data ss:Type=\"Number\">" + it.SoLuong + "</Data></Cell>");
                    sb.AppendLine("        <Cell ss:StyleID=\"Money\"><Data ss:Type=\"Number\">" + it.DonGia.ToString(CultureInfo.InvariantCulture) + "</Data></Cell>");
                    sb.AppendLine("        <Cell ss:StyleID=\"Money\"><Data ss:Type=\"Number\">" + it.ThanhTien.ToString(CultureInfo.InvariantCulture) + "</Data></Cell>");
                    sb.AppendLine("      </Row>");
                }

                // Khối tổng cộng
                AppendSummaryMoneyRow(sb, "Tạm tính tiền hàng", order.TongTienHang, "Cell", "Money");
                if (order.GiamGia > 0)
                    AppendSummaryMoneyRow(sb, "Ưu đãi voucher (" + order.MaVoucher + ")", -order.GiamGia, "Cell", "Money");
                AppendSummaryMoneyRow(sb, "Phí vận chuyển & lắp đặt", order.PhiVanChuyen, "Cell", "Money");
                AppendSummaryMoneyRow(sb, "TỔNG THANH TOÁN (VNĐ)", order.TongThanhToan, "TotalLabel", "TotalMoney");

                sb.AppendLine("      <Row ss:Height=\"18\"/>");
                sb.AppendLine("      <Row ss:Height=\"22\">");
                sb.AppendLine("        <Cell ss:MergeAcross=\"2\" ss:StyleID=\"Sign\"><Data ss:Type=\"String\">Người mua hàng (Ký, ghi rõ họ tên)</Data></Cell>");
                sb.AppendLine("        <Cell ss:MergeAcross=\"2\" ss:StyleID=\"Sign\"><Data ss:Type=\"String\">Đại diện Nội Thất Chạm Nhà (Ký, đóng dấu)</Data></Cell>");
                sb.AppendLine("      </Row>");
            }

            sb.AppendLine("    </Table>");
            sb.AppendLine("  </Worksheet>");
            sb.AppendLine("</Workbook>");
            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static string BuildSpreadsheetMlTable(string sheetName, string title, string subtitle, string[] headers, int[] widths, List<ExcelCell[]> rows, ExcelCell[] footerRow)
        {
            var sb = new StringBuilder();
            AppendWorkbookHeader(sb);
            sb.AppendLine("  <Worksheet ss:Name=\"" + EscapeXml(sheetName) + "\">");
            sb.AppendLine("    <Table>");
            foreach (var w in widths)
                sb.AppendLine("      <Column ss:Width=\"" + w + "\"/>");

            var mergeAcross = Math.Max(0, headers.Length - 1);
            AppendMergedRow(sb, "NỘI THẤT CHẠM NHÀ — SHOWROOM ĐÀ NẴNG", "Brand", mergeAcross, 22);
            AppendMergedRow(sb, title, "Title", mergeAcross, 28);
            AppendMergedRow(sb, subtitle, "Subtitle", mergeAcross, 19);
            sb.AppendLine("      <Row ss:Height=\"10\"/>");

            sb.AppendLine("      <Row ss:Height=\"26\">");
            foreach (var h in headers)
                sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">" + EscapeXml(h) + "</Data></Cell>");
            sb.AppendLine("      </Row>");

            foreach (var row in rows)
            {
                sb.AppendLine("      <Row ss:Height=\"22\">");
                foreach (var c in row)
                {
                    sb.AppendLine("        <Cell ss:StyleID=\"" + c.Style + "\"><Data ss:Type=\"" + c.Type + "\">" + EscapeXml(c.Value) + "</Data></Cell>");
                }
                sb.AppendLine("      </Row>");
            }

            if (footerRow != null)
            {
                sb.AppendLine("      <Row ss:Height=\"26\">");
                foreach (var c in footerRow)
                {
                    sb.AppendLine("        <Cell ss:StyleID=\"" + c.Style + "\"><Data ss:Type=\"" + c.Type + "\">" + EscapeXml(c.Value) + "</Data></Cell>");
                }
                sb.AppendLine("      </Row>");
            }

            sb.AppendLine("    </Table>");
            sb.AppendLine("  </Worksheet>");
            sb.AppendLine("</Workbook>");
            return sb.ToString();
        }

        private static void AppendWorkbookHeader(StringBuilder sb)
        {
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
            sb.AppendLine("  <Styles>");
            sb.AppendLine("    <Style ss:ID=\"Default\" ss:Name=\"Normal\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Color=\"#1F1D1A\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Brand\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#7A5434\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Title\"><Font ss:FontName=\"Calibri\" ss:Size=\"16\" ss:Bold=\"1\" ss:Color=\"#1F1D1A\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Subtitle\"><Font ss:FontName=\"Calibri\" ss:Size=\"10\" ss:Italic=\"1\" ss:Color=\"#6E6459\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Header\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#7A5434\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\" ss:WrapText=\"1\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#5E3E24\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#8C6645\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#8C6645\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Cell\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Color=\"#1F1D1A\"/><Alignment ss:Vertical=\"Center\" ss:WrapText=\"1\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E7DFD5\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Center\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Color=\"#1F1D1A\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E7DFD5\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Int\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Color=\"#1F1D1A\"/><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E7DFD5\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Money\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Color=\"#7A5434\"/><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E7DFD5\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#EFE7DC\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"InfoLabel\"><Font ss:FontName=\"Calibri\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#6E6459\"/><Interior ss:Color=\"#FAF7F2\" ss:Pattern=\"Solid\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"InfoVal\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Color=\"#1F1D1A\"/><Interior ss:Color=\"#FAF7F2\" ss:Pattern=\"Solid\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"TotalLabel\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#1F1D1A\"/><Interior ss:Color=\"#F3EAE0\" ss:Pattern=\"Solid\"/><Alignment ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#7A5434\"/><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#7A5434\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"TotalInt\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#1F1D1A\"/><Interior ss:Color=\"#F3EAE0\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0\"/><Borders><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#7A5434\"/><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#7A5434\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"TotalMoney\"><Font ss:FontName=\"Calibri\" ss:Size=\"12\" ss:Bold=\"1\" ss:Color=\"#7A5434\"/><Interior ss:Color=\"#F3EAE0\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0\"/><Borders><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#7A5434\"/><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#7A5434\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"Sign\"><Font ss:FontName=\"Calibri\" ss:Size=\"10\" ss:Italic=\"1\" ss:Color=\"#6E6459\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("  </Styles>");
        }

        private static void AppendMergedRow(StringBuilder sb, string text, string style, int mergeAcross, int height)
        {
            sb.AppendLine("      <Row ss:Height=\"" + height + "\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"" + mergeAcross + "\" ss:StyleID=\"" + style + "\"><Data ss:Type=\"String\">" + EscapeXml(text) + "</Data></Cell>");
            sb.AppendLine("      </Row>");
        }

        private static void AppendInfoRow(StringBuilder sb, string k1, string v1, string k2, string v2)
        {
            sb.AppendLine("      <Row ss:Height=\"21\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"1\" ss:StyleID=\"InfoLabel\"><Data ss:Type=\"String\">" + EscapeXml(k1) + "</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"InfoVal\"><Data ss:Type=\"String\">" + EscapeXml(v1 ?? "") + "</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"InfoLabel\"><Data ss:Type=\"String\">" + EscapeXml(k2) + "</Data></Cell>");
            sb.AppendLine("        <Cell ss:MergeAcross=\"1\" ss:StyleID=\"InfoVal\"><Data ss:Type=\"String\">" + EscapeXml(v2 ?? "") + "</Data></Cell>");
            sb.AppendLine("      </Row>");
        }

        private static void AppendSummaryMoneyRow(StringBuilder sb, string label, decimal amount, string labelStyle, string valStyle)
        {
            sb.AppendLine("      <Row ss:Height=\"24\">");
            sb.AppendLine("        <Cell ss:MergeAcross=\"4\" ss:StyleID=\"" + labelStyle + "\"><Data ss:Type=\"String\">" + EscapeXml(label) + "</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"" + valStyle + "\"><Data ss:Type=\"Number\">" + amount.ToString(CultureInfo.InvariantCulture) + "</Data></Cell>");
            sb.AppendLine("      </Row>");
        }

        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        private struct ExcelCell
        {
            public string Value;
            public string Type;
            public string Style;

            public static ExcelCell Text(string value, string style = "Cell")
            {
                return new ExcelCell { Value = value ?? "", Type = "String", Style = style };
            }

            public static ExcelCell Num(decimal value, string style = "Money")
            {
                return new ExcelCell { Value = value.ToString(CultureInfo.InvariantCulture), Type = "Number", Style = style };
            }
        }
    }
}
