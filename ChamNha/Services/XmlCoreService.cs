using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.XPath;
using System.Xml.Linq;
using System.Xml.Xsl;
using System.Text;
using System.Globalization;
using System.Web;
using ChamNha.Models;

namespace ChamNha.Services
{
    public class XmlCoreService
    {
        private readonly string appDataPath;
        private readonly string connectionString;

        public XmlCoreService(string applicationPath)
        {
            appDataPath = Path.Combine(applicationPath, "App_Data");
            connectionString = ConfigurationManager.ConnectionStrings["QuanLyNoiThat"] != null
                ? ConfigurationManager.ConnectionStrings["QuanLyNoiThat"].ConnectionString
                : @"Server=.;Database=QuanLyNoiThat;Integrated Security=True;";
        }

        public List<SanPham> LayDanhSachMatHangBai6()
        {
            return LayDanhSachSanPham().OrderBy(x => x.MaSP).ToList();
        }

        public string LayQuanLySanPhamCodeSnippet()
        {
            return @"var products = XDocument.Load(PathSP)
    .Descendants(""SanPham"")
    .Select(x => new SanPham { MaSP = (string)x.Element(""MaSP""), TenSP = (string)x.Element(""TenSP"") })
    .ToList();

// Them/Sua/Xoa: cập nhật XElement rồi gọi doc.Save(PathSP);";
        }

        public string LaySqlSangXmlCodeSnippet()
        {
            return @"var table = new DataTable(""SanPham"");
using (var adapter = new SqlDataAdapter(""SELECT * FROM SanPham"", connectionString))
    adapter.Fill(table);

var document = new XDocument(
    new XElement(""NoiThatStore"",
        table.Rows.Cast<DataRow>().Select(row =>
            new XElement(""SanPham"",
                table.Columns.Cast<DataColumn>().Select(column =>
                    new XElement(column.ColumnName, row[column].ToString()))))));
document.Save(Path.Combine(appDataPath, ""sanpham_export_sql.xml""));";
        }

        public string LayXsltCodeSnippet()
        {
            var xsltPath = Path.Combine(appDataPath, "BaoCaoTonKho.xslt");
            return File.Exists(xsltPath) ? File.ReadAllText(xsltPath) : string.Empty;
        }

        private string PathSP { get { return Path.Combine(appDataPath, "sanpham.xml"); } }
        private string PathKH { get { return Path.Combine(appDataPath, "khachhang.xml"); } }
        private string PathDH { get { return Path.Combine(appDataPath, "donhang.xml"); } }
        private string PathCT { get { return Path.Combine(appDataPath, "chitietdonhang.xml"); } }
        private string PathDM { get { return Path.Combine(appDataPath, "danhmuc.xml"); } }
        private string PathVC { get { return Path.Combine(appDataPath, "voucher.xml"); } }
        private string PathDG { get { return Path.Combine(appDataPath, "danhgia.xml"); } }
        private string PathLH { get { return Path.Combine(appDataPath, "lienhe.xml"); } }
        private string PathTK { get { return Path.Combine(appDataPath, "taikhoan.xml"); } }

        public static string LayTenVaiTro(string maVaiTro)
        {
            switch ((maVaiTro ?? string.Empty).Trim())
            {
                case "Admin": return "Quản trị viên";
                case "Sales": return "Bán hàng & CSKH";
                case "Warehouse": return "Thủ kho";
                case "Accountant": return "Kế toán";
                case "Customer": return "Khách hàng";
                default: return "Khách vãng lai";
            }
        }

        public List<TaiKhoanHeThong> LayDanhSachTaiKhoanNoiBo()
        {
            if (!File.Exists(PathTK))
                return new List<TaiKhoanHeThong>();

            return XDocument.Load(PathTK).Descendants("TaiKhoan").Select(x =>
            {
                var role = Value(x, "MaVaiTro");
                return new TaiKhoanHeThong
                {
                    MaTK = Value(x, "MaTK"),
                    TenDangNhap = Value(x, "TenDangNhap"),
                    HoTen = Value(x, "HoTen"),
                    Email = Value(x, "Email"),
                    MatKhau = Value(x, "MatKhau"),
                    MaVaiTro = role,
                    TenVaiTro = LayTenVaiTro(role),
                    SoDienThoai = Value(x, "SoDienThoai"),
                    TrangThai = string.IsNullOrWhiteSpace(Value(x, "TrangThai")) ? "Hoạt động" : Value(x, "TrangThai"),
                    NgayTao = Value(x, "NgayTao")
                };
            }).OrderBy(x => x.MaTK).ToList();
        }

        public TaiKhoanHeThong DangNhapNoiBo(string loginId, string matKhau, out string lockError)
        {
            lockError = null;
            if (string.IsNullOrWhiteSpace(loginId) || string.IsNullOrWhiteSpace(matKhau)) return null;
            var key = loginId.Trim();
            var account = LayDanhSachTaiKhoanNoiBo().FirstOrDefault(x =>
                (string.Equals(x.TenDangNhap, key, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(x.Email, key, StringComparison.OrdinalIgnoreCase)) &&
                string.Equals(x.MatKhau, matKhau, StringComparison.Ordinal));
            if (account == null) return null;
            if (!string.Equals(account.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase))
            {
                lockError = "Tài khoản \"" + account.TenDangNhap + "\" hiện đang bị tạm khóa. Vui lòng liên hệ Quản trị viên.";
                return null;
            }
            return account;
        }

        public bool ThemTaiKhoanNoiBo(TaiKhoanHeThong tk, out string error)
        {
            error = null;
            if (tk == null) { error = "Dữ liệu tài khoản không hợp lệ."; return false; }

            var username = (tk.TenDangNhap ?? string.Empty).Trim();
            var hoTen = (tk.HoTen ?? string.Empty).Trim();
            var email = (tk.Email ?? string.Empty).Trim();
            var matKhau = tk.MatKhau ?? string.Empty;
            var role = (tk.MaVaiTro ?? string.Empty).Trim();
            var sdt = (tk.SoDienThoai ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email))
            {
                error = "Vui lòng nhập đầy đủ tên đăng nhập, họ tên và email.";
                return false;
            }
            if (matKhau.Length < 6)
            {
                error = "Mật khẩu tối thiểu 6 ký tự.";
                return false;
            }
            if (role != "Admin" && role != "Sales" && role != "Warehouse" && role != "Accountant")
            {
                error = "Vai trò nội bộ không hợp lệ.";
                return false;
            }

            var doc = File.Exists(PathTK) ? XDocument.Load(PathTK) : new XDocument(new XElement("DanhSachTaiKhoan"));
            if (doc.Descendants("TaiKhoan").Any(x =>
                string.Equals(Value(x, "TenDangNhap"), username, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Value(x, "Email"), email, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Tên đăng nhập hoặc email đã tồn tại trong danh sách nhân sự.";
                return false;
            }

            var next = doc.Descendants("TaiKhoan")
                .Select(x => ParseInt((Value(x, "MaTK") ?? "").Replace("TK", "")))
                .DefaultIfEmpty(0).Max() + 1;
            var newId = "TK" + next.ToString("D2");

            doc.Root.Add(new XElement("TaiKhoan",
                new XElement("MaTK", newId),
                new XElement("TenDangNhap", username),
                new XElement("HoTen", hoTen),
                new XElement("Email", email),
                new XElement("MatKhau", matKhau),
                new XElement("MaVaiTro", role),
                new XElement("SoDienThoai", sdt),
                new XElement("TrangThai", "Hoạt động"),
                new XElement("NgayTao", DateTime.Now.ToString("dd/MM/yyyy"))));
            doc.Save(PathTK);
            return true;
        }

        public bool CapNhatVaiTroTaiKhoan(string maTK, string maVaiTro, out string error)
        {
            error = null;
            if (!File.Exists(PathTK) || string.IsNullOrWhiteSpace(maTK)) { error = "Không tìm thấy tài khoản."; return false; }
            if (maVaiTro != "Admin" && maVaiTro != "Sales" && maVaiTro != "Warehouse" && maVaiTro != "Accountant")
            {
                error = "Vai trò không hợp lệ.";
                return false;
            }
            var doc = XDocument.Load(PathTK);
            var node = doc.Descendants("TaiKhoan").FirstOrDefault(x => string.Equals(Value(x, "MaTK"), maTK.Trim(), StringComparison.OrdinalIgnoreCase));
            if (node == null) { error = "Không tìm thấy tài khoản."; return false; }
            if (string.Equals(Value(node, "TenDangNhap"), "admin01", StringComparison.OrdinalIgnoreCase) && maVaiTro != "Admin")
            {
                error = "Không thể thay đổi vai trò của tài khoản quản trị mặc định admin01.";
                return false;
            }
            node.SetElementValue("MaVaiTro", maVaiTro);
            doc.Save(PathTK);
            return true;
        }

        public bool ChuyenTrangThaiTaiKhoan(string maTK, out string error)
        {
            error = null;
            if (!File.Exists(PathTK) || string.IsNullOrWhiteSpace(maTK)) { error = "Không tìm thấy tài khoản."; return false; }
            var doc = XDocument.Load(PathTK);
            var node = doc.Descendants("TaiKhoan").FirstOrDefault(x => string.Equals(Value(x, "MaTK"), maTK.Trim(), StringComparison.OrdinalIgnoreCase));
            if (node == null) { error = "Không tìm thấy tài khoản."; return false; }
            if (string.Equals(Value(node, "TenDangNhap"), "admin01", StringComparison.OrdinalIgnoreCase))
            {
                error = "Không thể tạm khóa tài khoản quản trị mặc định admin01.";
                return false;
            }
            var current = Value(node, "TrangThai");
            node.SetElementValue("TrangThai", string.Equals(current, "Hoạt động", StringComparison.OrdinalIgnoreCase) ? "Tạm khóa" : "Hoạt động");
            doc.Save(PathTK);
            return true;
        }

        public bool XoaTaiKhoanNoiBo(string maTK, out string error)
        {
            error = null;
            if (!File.Exists(PathTK) || string.IsNullOrWhiteSpace(maTK)) { error = "Không tìm thấy tài khoản."; return false; }
            var doc = XDocument.Load(PathTK);
            var node = doc.Descendants("TaiKhoan").FirstOrDefault(x => string.Equals(Value(x, "MaTK"), maTK.Trim(), StringComparison.OrdinalIgnoreCase));
            if (node == null) { error = "Không tìm thấy tài khoản."; return false; }
            if (string.Equals(Value(node, "TenDangNhap"), "admin01", StringComparison.OrdinalIgnoreCase))
            {
                error = "Không thể xóa tài khoản quản trị mặc định admin01.";
                return false;
            }
            node.Remove();
            doc.Save(PathTK);
            return true;
        }

        public int DemSoSanPhamDOM()
        {
            var doc = new XmlDocument();
            doc.Load(PathSP);
            var nodes = doc.SelectNodes("/NoiThatStore/SanPham");
            return nodes == null ? 0 : nodes.Count;
        }

        public List<SanPham> LayDanhSachSanPham(string tuKhoa = "", string danhMuc = "")
        {
            return LayDanhSachSanPham(tuKhoa, danhMuc, false, null, null, "");
        }

        public List<SanPham> LayDanhSachSanPham(string tuKhoa, string danhMuc, bool chiConHang, decimal? giaTu, decimal? giaDen, string sapXep)
        {
            var doc = XDocument.Load(PathSP);
            var query = doc.Descendants("SanPham").Select(sp => new SanPham
            {
                MaSP = Value(sp, "MaSP"), TenSP = Value(sp, "TenSP"), DanhMuc = Value(sp, "DanhMuc"),
                ChatLieu = Value(sp, "ChatLieu"), KichThuoc = Value(sp, "KichThuoc"), MauSac = Value(sp, "MauSac"),
                GiaBan = ParseDecimal(Value(sp, "GiaBan")), SoLuongTon = ParseInt(Value(sp, "SoLuongTon")),
                BaoHanh = Value(sp, "BaoHanh"), XuatXu = Value(sp, "XuatXu"), HinhAnh = Value(sp, "HinhAnh")
            });

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                tuKhoa = BoDau(tuKhoa.Trim());
                query = query.Where(x => BoDau(x.MaSP).Contains(tuKhoa) ||
                                         BoDau(x.TenSP).Contains(tuKhoa) ||
                                         BoDau(x.ChatLieu).Contains(tuKhoa));
            }

            if (!string.IsNullOrWhiteSpace(danhMuc) && danhMuc != "All")
                query = query.Where(x => x.DanhMuc == danhMuc);
            if (chiConHang)
                query = query.Where(x => x.SoLuongTon > 0);
            if (giaTu.HasValue)
                query = query.Where(x => x.GiaBan >= giaTu.Value);
            if (giaDen.HasValue)
                query = query.Where(x => x.GiaBan <= giaDen.Value);

            switch (sapXep)
            {
                case "name-desc": query = query.OrderByDescending(x => x.TenSP); break;
                case "price-asc": query = query.OrderBy(x => x.GiaBan); break;
                case "price-desc": query = query.OrderByDescending(x => x.GiaBan); break;
                default: query = query.OrderBy(x => x.TenSP); break;
            }
            return query.ToList();
        }

        private string BoDau(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var normalized = value.Normalize(NormalizationForm.FormD);
            var result = new StringBuilder();
            foreach (var character in normalized)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    result.Append(character);
            return result.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        public List<string> LayMaDonHang()
        {
            return XDocument.Load(PathDH).Descendants("DonHang")
                .Select(x => (string)x.Attribute("MaDH"))
                .Where(x => !string.IsNullOrWhiteSpace(x)).OrderByDescending(x => x).ToList();
        }

        public List<KhachHang> LayDanhSachKhachHang()
        {
            return XDocument.Load(PathKH).Descendants("KhachHang").Select(x => new KhachHang
            {
                MaKH = Value(x, "MaKH"), HoTen = Value(x, "HoTen"), Email = Value(x, "Email"),
                SoDienThoai = Value(x, "SoDienThoai"), DiaChi = Value(x, "DiaChi")
            }).OrderBy(x => x.MaKH).ToList();
        }

        public KhachHang LayKhachHang(string maKH)
        {
            return XDocument.Load(PathKH).Descendants("KhachHang")
                .Where(x => Value(x, "MaKH") == maKH)
                .Select(x => new KhachHang
                {
                    MaKH = Value(x, "MaKH"), HoTen = Value(x, "HoTen"), Email = Value(x, "Email"),
                    MatKhau = Value(x, "MatKhau"), SoDienThoai = Value(x, "SoDienThoai"), DiaChi = Value(x, "DiaChi")
                }).FirstOrDefault();
        }

        public bool CapNhatKhachHang(string maKH, CapNhatKhachHangViewModel customer)
        {
            if (customer == null) return false;

            var doc = XDocument.Load(PathKH);
            var node = doc.Descendants("KhachHang").FirstOrDefault(x => Value(x, "MaKH") == maKH);
            if (node == null) return false;

            var email = (customer.Email ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(customer.HoTen) || string.IsNullOrWhiteSpace(email)) return false;
            if (doc.Descendants("KhachHang").Any(x => Value(x, "MaKH") != maKH &&
                string.Equals(Value(x, "Email"), email, StringComparison.OrdinalIgnoreCase))) return false;

            node.SetElementValue("HoTen", customer.HoTen.Trim());
            node.SetElementValue("Email", email);
            node.SetElementValue("SoDienThoai", (customer.SoDienThoai ?? string.Empty).Trim());
            node.SetElementValue("DiaChi", (customer.DiaChi ?? string.Empty).Trim());
            if (!string.IsNullOrWhiteSpace(customer.MatKhau))
                node.SetElementValue("MatKhau", customer.MatKhau);
            doc.Save(PathKH);
            return true;
        }

        public KhachHang DangKyKhachHang(RegisterViewModel model, out string error)
        {
            error = null;
            if (model == null)
            {
                error = "Dữ liệu đăng ký không hợp lệ.";
                return null;
            }

            var hoTen = (model.HoTen ?? string.Empty).Trim();
            var email = (model.Email ?? string.Empty).Trim();
            var sdt = (model.SoDienThoai ?? string.Empty).Trim();
            var diaChi = (model.DiaChi ?? string.Empty).Trim();
            var matKhau = model.MatKhau ?? string.Empty;

            if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email))
            {
                error = "Vui lòng nhập đầy đủ họ tên và email.";
                return null;
            }
            if (matKhau.Length < 6)
            {
                error = "Mật khẩu cần tối thiểu 6 ký tự.";
                return null;
            }
            if (!string.Equals(matKhau, model.XacNhanMatKhau, StringComparison.Ordinal))
            {
                error = "Mật khẩu xác nhận không khớp.";
                return null;
            }

            var doc = XDocument.Load(PathKH);
            if (doc.Descendants("KhachHang").Any(x => string.Equals(Value(x, "Email"), email, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Email này đã được đăng ký. Vui lòng dùng email khác hoặc đăng nhập.";
                return null;
            }

            var nextNum = doc.Descendants("KhachHang")
                .Select(x => ParseInt((Value(x, "MaKH") ?? "").Replace("KH", "")))
                .DefaultIfEmpty(0).Max() + 1;
            var newCode = "KH" + nextNum.ToString("D2");

            doc.Root.Add(new XElement("KhachHang",
                new XElement("MaKH", newCode),
                new XElement("HoTen", hoTen),
                new XElement("Email", email),
                new XElement("MatKhau", matKhau),
                new XElement("SoDienThoai", sdt),
                new XElement("DiaChi", diaChi)));
            doc.Save(PathKH);

            return new KhachHang
            {
                MaKH = newCode,
                HoTen = hoTen,
                Email = email,
                MatKhau = matKhau,
                SoDienThoai = sdt,
                DiaChi = diaChi
            };
        }

        public List<CategorySummaryItem> LayThongKeDanhMuc()
        {
            var products = LayDanhSachSanPham();
            var categories = LayDanhSachDanhMuc();
            return categories.Select(cat =>
            {
                var items = products.Where(p => string.Equals(p.DanhMuc, cat, StringComparison.OrdinalIgnoreCase)).ToList();
                var firstWithImg = items.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.HinhAnh));
                return new CategorySummaryItem
                {
                    DanhMuc = cat,
                    SoSanPham = items.Count,
                    TongTon = items.Sum(p => p.SoLuongTon),
                    GiaTriTon = items.Sum(p => p.GiaBan * p.SoLuongTon),
                    AnhDaiDien = firstWithImg != null ? firstWithImg.HinhAnh : "NewCollection.png"
                };
            }).ToList();
        }

        public string LuuAnhSanPham(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength <= 0) return null;
            var ext = (Path.GetExtension(file.FileName) ?? string.Empty).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp") return null;

            var imagesDir = Path.Combine(appDataPath, "images");
            if (!Directory.Exists(imagesDir)) Directory.CreateDirectory(imagesDir);

            var baseName = Path.GetFileNameWithoutExtension(file.FileName) ?? "product";
            var clean = new string(baseName.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
            if (string.IsNullOrWhiteSpace(clean)) clean = "sp";
            var fileName = clean + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ext;
            file.SaveAs(Path.Combine(imagesDir, fileName));
            return fileName;
        }

        public List<OrderAggregateRow> TongHopMuaHangTheoKhach(string maKH)
        {
            var orders = XDocument.Load(PathDH).Descendants("DonHang");
            var details = XDocument.Load(PathCT).Descendants("ChiTiet");
            var products = XDocument.Load(PathSP).Descendants("SanPham");
            return (from order in orders
                    join detail in details on (string)order.Attribute("MaDH") equals (string)detail.Attribute("MaDH")
                    join product in products on (string)detail.Attribute("MaSP") equals Value(product, "MaSP")
                    where (string)order.Attribute("MaKH") == maKH
                    group new { detail, product } by new { Code = Value(product, "MaSP"), Name = Value(product, "TenSP") } into grouped
                    select new OrderAggregateRow
                    {
                        MaSP = grouped.Key.Code,
                        TenSP = grouped.Key.Name,
                        SoLuong = grouped.Sum(x => ParseInt((string)x.detail.Attribute("SoLuong"))),
                        ThanhTien = grouped.Sum(x => ParseInt((string)x.detail.Attribute("SoLuong")) * ParseDecimal((string)x.detail.Attribute("DonGia")))
                    }).OrderBy(x => x.MaSP).ToList();
        }

        public List<string> LayDanhMuc()
        {
            return LayDanhSachSanPham().Select(x => x.DanhMuc).Distinct().OrderBy(x => x).ToList();
        }

        public SanPham LaySanPham(string maSP)
        {
            return LayDanhSachSanPham().FirstOrDefault(x => x.MaSP == maSP);
        }

        public void ThemSanPham(SanPham sp)
        {
            var doc = XDocument.Load(PathSP);
            doc.Root.Add(new XElement("SanPham",
                new XElement("MaSP", sp.MaSP), new XElement("TenSP", sp.TenSP), new XElement("DanhMuc", sp.DanhMuc),
                new XElement("ChatLieu", sp.ChatLieu), new XElement("KichThuoc", sp.KichThuoc), new XElement("MauSac", sp.MauSac),
                new XElement("GiaBan", sp.GiaBan), new XElement("SoLuongTon", sp.SoLuongTon), new XElement("BaoHanh", sp.BaoHanh),
                new XElement("XuatXu", sp.XuatXu), new XElement("HinhAnh", sp.HinhAnh)));
            doc.Save(PathSP);
        }

        public void SuaSanPham(SanPham sp)
        {
            var doc = XDocument.Load(PathSP);
            var node = doc.Descendants("SanPham").FirstOrDefault(x => Value(x, "MaSP") == sp.MaSP);
            if (node == null) return;
            node.SetElementValue("TenSP", sp.TenSP);
            node.SetElementValue("DanhMuc", sp.DanhMuc);
            node.SetElementValue("ChatLieu", sp.ChatLieu);
            node.SetElementValue("KichThuoc", sp.KichThuoc);
            node.SetElementValue("MauSac", sp.MauSac);
            node.SetElementValue("GiaBan", sp.GiaBan);
            node.SetElementValue("SoLuongTon", sp.SoLuongTon);
            node.SetElementValue("BaoHanh", sp.BaoHanh);
            node.SetElementValue("XuatXu", sp.XuatXu);
            if (!string.IsNullOrWhiteSpace(sp.HinhAnh)) node.SetElementValue("HinhAnh", sp.HinhAnh);
            doc.Save(PathSP);
        }

        public List<string> LayDanhSachDanhMuc()
        {
            if (File.Exists(PathDM))
                return XDocument.Load(PathDM).Descendants("DanhMuc").Select(x => x.Value).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToList();
            return LayDanhMuc();
        }

        public void ThemDanhMuc(string tenDanhMuc)
        {
            var name = (tenDanhMuc ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name) || LayDanhSachDanhMuc().Any(x => x.Equals(name, StringComparison.OrdinalIgnoreCase))) return;
            var doc = File.Exists(PathDM) ? XDocument.Load(PathDM) : new XDocument(new XElement("DanhMucs"));
            doc.Root.Add(new XElement("DanhMuc", name));
            doc.Save(PathDM);
        }

        public bool SuaDanhMuc(string tenCu, string tenMoi)
        {
            var oldName = (tenCu ?? string.Empty).Trim();
            var newName = (tenMoi ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName)) return false;
            var doc = File.Exists(PathDM) ? XDocument.Load(PathDM) : null;
            if (doc == null) return false;
            if (doc.Descendants("DanhMuc").Any(x => x.Value.Equals(newName, StringComparison.OrdinalIgnoreCase) && x.Value != oldName)) return false;
            var node = doc.Descendants("DanhMuc").FirstOrDefault(x => x.Value == oldName);
            if (node == null) return false;
            node.Value = newName;
            doc.Save(PathDM);
            if (File.Exists(PathSP))
            {
                var productDoc = XDocument.Load(PathSP);
                foreach (var product in productDoc.Descendants("SanPham").Where(x => Value(x, "DanhMuc") == oldName))
                    product.SetElementValue("DanhMuc", newName);
                productDoc.Save(PathSP);
            }
            return true;
        }

        public string LayDanhMucCodeSnippet()
        {
            return "var doc = XDocument.Load(PathDM);\n" +
                   "var categories = doc.Descendants(\"DanhMuc\")\n" +
                   "    .Select(x => x.Value).OrderBy(x => x).ToList();\n" +
                   "doc.Root.Add(new XElement(\"DanhMuc\", tenMoi));\n" +
                   "doc.Save(PathDM);";
        }

        public void XoaDanhMuc(string tenDanhMuc)
        {
            if (!File.Exists(PathDM)) return;
            var doc = XDocument.Load(PathDM);
            var node = doc.Descendants("DanhMuc").FirstOrDefault(x => x.Value == tenDanhMuc);
            if (node != null) { node.Remove(); doc.Save(PathDM); }
        }

        public void XoaSanPham(string maSP)
        {
            var doc = XDocument.Load(PathSP);
            var node = doc.Descendants("SanPham").FirstOrDefault(x => Value(x, "MaSP") == maSP);
            if (node != null) { node.Remove(); doc.Save(PathSP); }
        }

        public List<ChiTietDonHangViewModel> XemChiTietDonHang(string maDH)
        {
            var dh = XDocument.Load(PathDH).Descendants("DonHang");
            var ct = XDocument.Load(PathCT).Descendants("ChiTiet");
            var sp = XDocument.Load(PathSP).Descendants("SanPham");
            var kh = XDocument.Load(PathKH).Descendants("KhachHang");
            var query = from d in dh
                        join k in kh on (string)d.Attribute("MaKH") equals Value(k, "MaKH")
                        join c in ct on (string)d.Attribute("MaDH") equals (string)c.Attribute("MaDH")
                        join s in sp on (string)c.Attribute("MaSP") equals Value(s, "MaSP")
                        where string.IsNullOrEmpty(maDH) || (string)d.Attribute("MaDH") == maDH
                        select new ChiTietDonHangViewModel
                        {
                            MaDH = (string)d.Attribute("MaDH"), TenKhachHang = Value(k, "HoTen"), NgayDat = (string)d.Attribute("NgayDat"), TrangThai = (string)d.Attribute("TrangThai") ?? "Chờ duyệt",
                            MaSP = Value(s, "MaSP"), TenSP = Value(s, "TenSP"), HinhAnh = Value(s, "HinhAnh"), SoLuong = ParseInt((string)c.Attribute("SoLuong")),
                            DonGia = ParseDecimal((string)c.Attribute("DonGia"))
                        };
            return query.ToList();
        }

        public List<OrderSummaryViewModel> LayDanhSachDonHangTongHop(string trangThai = "", string maKH = "")
        {
            var orders = XDocument.Load(PathDH).Descendants("DonHang").ToList();
            var details = XDocument.Load(PathCT).Descendants("ChiTiet").ToList();
            var products = LayDanhSachSanPham().ToDictionary(x => x.MaSP, x => x);
            var customers = LayDanhSachKhachHang().ToDictionary(x => x.MaKH, x => x);

            var list = new List<OrderSummaryViewModel>();
            foreach (var d in orders)
            {
                var orderId = (string)d.Attribute("MaDH") ?? "";
                var customerId = (string)d.Attribute("MaKH") ?? "";
                var status = (string)d.Attribute("TrangThai") ?? "Chờ duyệt";

                if (!string.IsNullOrWhiteSpace(maKH) && !string.Equals(customerId, maKH, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrWhiteSpace(trangThai) && !string.Equals(trangThai, "All", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(status, trangThai, StringComparison.OrdinalIgnoreCase)) continue;

                KhachHang kh;
                customers.TryGetValue(customerId, out kh);

                var orderItems = details
                    .Where(c => string.Equals((string)c.Attribute("MaDH"), orderId, StringComparison.OrdinalIgnoreCase))
                    .Select(c =>
                    {
                        var spCode = (string)c.Attribute("MaSP") ?? "";
                        SanPham sp;
                        products.TryGetValue(spCode, out sp);
                        return new ChiTietDonHangViewModel
                        {
                            MaDH = orderId,
                            TenKhachHang = kh != null ? kh.HoTen : customerId,
                            NgayDat = (string)d.Attribute("NgayDat") ?? "",
                            TrangThai = status,
                            MaSP = spCode,
                            TenSP = sp != null ? sp.TenSP : spCode,
                            HinhAnh = sp != null ? sp.HinhAnh : "",
                            SoLuong = ParseInt((string)c.Attribute("SoLuong")),
                            DonGia = ParseDecimal((string)c.Attribute("DonGia"))
                        };
                    }).ToList();

                var nguoiNhan = (string)d.Attribute("NguoiNhan");
                var sdt = (string)d.Attribute("SoDienThoai");
                var diaChi = (string)d.Attribute("DiaChiGiaoHang");
                var payment = (string)d.Attribute("PhuongThucThanhToan");

                list.Add(new OrderSummaryViewModel
                {
                    MaDH = orderId,
                    MaKH = customerId,
                    TenKhachHang = !string.IsNullOrWhiteSpace(nguoiNhan) ? nguoiNhan : (kh != null ? kh.HoTen : customerId),
                    SoDienThoai = !string.IsNullOrWhiteSpace(sdt) ? sdt : (kh != null ? kh.SoDienThoai : ""),
                    DiaChiGiaoHang = !string.IsNullOrWhiteSpace(diaChi) ? diaChi : (kh != null ? kh.DiaChi : ""),
                    NgayDat = (string)d.Attribute("NgayDat") ?? "",
                    TrangThai = status,
                    PhuongThucThanhToan = string.IsNullOrWhiteSpace(payment) ? "Thanh toán khi nhận hàng (COD)" : payment,
                    GhiChu = (string)d.Attribute("GhiChu") ?? "",
                    MaVoucher = (string)d.Attribute("MaVoucher") ?? "",
                    GiamGia = ParseDecimal((string)d.Attribute("GiamGia")),
                    PhiVanChuyen = ParseDecimal((string)d.Attribute("PhiVanChuyen")),
                    Items = orderItems
                });
            }

            return list.OrderByDescending(x => ParseInt((x.MaDH ?? "").Replace("DH", ""))).ToList();
        }

        public OrderSummaryViewModel LayDonHangTheoMa(string maDH)
        {
            if (string.IsNullOrWhiteSpace(maDH)) return null;
            return LayDanhSachDonHangTongHop().FirstOrDefault(x => string.Equals(x.MaDH, maDH, StringComparison.OrdinalIgnoreCase));
        }

        public bool HuyDonHangCuaKhach(string maDH, string maKH)
        {
            if (string.IsNullOrWhiteSpace(maDH) || string.IsNullOrWhiteSpace(maKH)) return false;
            var dhDoc = XDocument.Load(PathDH);
            var order = dhDoc.Descendants("DonHang").FirstOrDefault(x =>
                string.Equals((string)x.Attribute("MaDH"), maDH, StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string)x.Attribute("MaKH"), maKH, StringComparison.OrdinalIgnoreCase));
            if (order == null) return false;

            var status = (string)order.Attribute("TrangThai") ?? "Chờ duyệt";
            if (!string.Equals(status, "Chờ duyệt", StringComparison.OrdinalIgnoreCase)) return false;

            order.SetAttributeValue("TrangThai", "Đã hủy");
            dhDoc.Save(PathDH);

            // Hoàn tồn kho sản phẩm
            var ctDoc = XDocument.Load(PathCT);
            var spDoc = XDocument.Load(PathSP);
            var details = ctDoc.Descendants("ChiTiet").Where(c => string.Equals((string)c.Attribute("MaDH"), maDH, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var detail in details)
            {
                var spCode = (string)detail.Attribute("MaSP");
                var qty = ParseInt((string)detail.Attribute("SoLuong"));
                var spNode = spDoc.Descendants("SanPham").FirstOrDefault(x => Value(x, "MaSP") == spCode);
                if (spNode != null && qty > 0)
                    spNode.SetElementValue("SoLuongTon", ParseInt(Value(spNode, "SoLuongTon")) + qty);
            }
            spDoc.Save(PathSP);
            return true;
        }

        public Dictionary<string, CustomerOrderStat> LayThongKeKhachHang()
        {
            var orders = LayDanhSachDonHangTongHop()
                .Where(o => !string.Equals(o.TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                .ToList();
            return orders.GroupBy(o => o.MaKH)
                .ToDictionary(g => g.Key, g => new CustomerOrderStat
                {
                    SoDonHang = g.Count(),
                    TongChiTieu = g.Sum(x => x.TongThanhToan)
                });
        }

        public List<ChiTietDonHangViewModel> XemDonHangCuaKhachHang(string maKH)
        {
            var customerOrders = from order in XDocument.Load(PathDH).Descendants("DonHang")
                                  where (string)order.Attribute("MaKH") == maKH
                                  select (string)order.Attribute("MaDH");
            return customerOrders.SelectMany(id => XemChiTietDonHang(id)).ToList();
        }

        public void CapNhatTrangThaiDonHang(string maDH, string trangThai)
        {
            var doc = XDocument.Load(PathDH);
            var order = doc.Descendants("DonHang").FirstOrDefault(x => (string)x.Attribute("MaDH") == maDH);
            if (order == null) return;
            order.SetAttributeValue("TrangThai", string.IsNullOrWhiteSpace(trangThai) ? "Chờ duyệt" : trangThai);
            doc.Save(PathDH);
        }

        public void DatHangMoi(string maKH, string maSP, int soLuong)
        {
            if (soLuong < 1) return;
            var dh = XDocument.Load(PathDH); var ct = XDocument.Load(PathCT); var spDoc = XDocument.Load(PathSP);
            var sp = spDoc.Descendants("SanPham").FirstOrDefault(x => Value(x, "MaSP") == maSP);
            if (sp == null || soLuong > ParseInt(Value(sp, "SoLuongTon"))) return;
            var number = dh.Descendants("DonHang").Select(x => ParseInt(((string)x.Attribute("MaDH") ?? "").Replace("DH", ""))).DefaultIfEmpty(0).Max() + 1;
            var newId = "DH" + number.ToString("D2");
            dh.Root.Add(new XElement("DonHang", new XAttribute("MaDH", newId), new XAttribute("MaKH", maKH),
                new XAttribute("NgayDat", DateTime.Now.ToString("dd/MM/yyyy")), new XAttribute("TrangThai", "Chờ duyệt")));
            ct.Root.Add(new XElement("ChiTiet", new XAttribute("MaDH", newId), new XAttribute("MaSP", maSP),
                new XAttribute("SoLuong", soLuong), new XAttribute("DonGia", Value(sp, "GiaBan"))));
            dh.Save(PathDH); ct.Save(PathCT);
        }

        public string DatNhieuHang(string maKH, IEnumerable<CartItem> items, CheckoutViewModel checkout = null)
        {
            var validItems = items.Where(x => x != null && !string.IsNullOrEmpty(x.MaSP) && x.SoLuong > 0)
                                  .GroupBy(x => x.MaSP)
                                  .Select(x => new CartItem { MaSP = x.Key, SoLuong = x.Sum(y => y.SoLuong) })
                                  .ToList();
            if (validItems.Count == 0) return null;

            var dh = XDocument.Load(PathDH);
            var ct = XDocument.Load(PathCT);
            var spDoc = XDocument.Load(PathSP);
            var products = validItems.Select(item => new
            {
                Item = item,
                Node = spDoc.Descendants("SanPham").FirstOrDefault(x => Value(x, "MaSP") == item.MaSP)
            }).ToList();

            if (products.Any(x => x.Node == null || x.Item.SoLuong > ParseInt(Value(x.Node, "SoLuongTon")))) return null;

            var number = dh.Descendants("DonHang")
                .Select(x => ParseInt(((string)x.Attribute("MaDH") ?? "").Replace("DH", "")))
                .DefaultIfEmpty(0).Max() + 1;
            var newId = "DH" + number.ToString("D2");
            var orderEl = new XElement("DonHang",
                new XAttribute("MaDH", newId),
                new XAttribute("MaKH", maKH),
                new XAttribute("NgayDat", DateTime.Now.ToString("dd/MM/yyyy")),
                new XAttribute("TrangThai", "Chờ duyệt"));

            if (checkout != null)
            {
                if (!string.IsNullOrWhiteSpace(checkout.NguoiNhan)) orderEl.SetAttributeValue("NguoiNhan", checkout.NguoiNhan.Trim());
                if (!string.IsNullOrWhiteSpace(checkout.SoDienThoai)) orderEl.SetAttributeValue("SoDienThoai", checkout.SoDienThoai.Trim());
                if (!string.IsNullOrWhiteSpace(checkout.DiaChiGiaoHang)) orderEl.SetAttributeValue("DiaChiGiaoHang", checkout.DiaChiGiaoHang.Trim());
                if (!string.IsNullOrWhiteSpace(checkout.PhuongThucThanhToan)) orderEl.SetAttributeValue("PhuongThucThanhToan", checkout.PhuongThucThanhToan.Trim());
                if (!string.IsNullOrWhiteSpace(checkout.GhiChu)) orderEl.SetAttributeValue("GhiChu", checkout.GhiChu.Trim());
                if (!string.IsNullOrWhiteSpace(checkout.MaVoucher) && checkout.GiamGia > 0)
                {
                    orderEl.SetAttributeValue("MaVoucher", checkout.MaVoucher.Trim().ToUpperInvariant());
                    orderEl.SetAttributeValue("GiamGia", checkout.GiamGia.ToString(CultureInfo.InvariantCulture));
                    TruLuotVoucher(checkout.MaVoucher.Trim());
                }
                if (checkout.ShippingFee > 0) orderEl.SetAttributeValue("PhiVanChuyen", checkout.ShippingFee.ToString(CultureInfo.InvariantCulture));
            }
            dh.Root.Add(orderEl);

            foreach (var product in products)
            {
                var price = Value(product.Node, "GiaBan");
                ct.Root.Add(new XElement("ChiTiet", new XAttribute("MaDH", newId), new XAttribute("MaSP", product.Item.MaSP),
                    new XAttribute("SoLuong", product.Item.SoLuong), new XAttribute("DonGia", price)));
                product.Node.SetElementValue("SoLuongTon", ParseInt(Value(product.Node, "SoLuongTon")) - product.Item.SoLuong);
            }
            dh.Save(PathDH);
            ct.Save(PathCT);
            spDoc.Save(PathSP);
            return newId;
        }

        public string DongBoXmlSangSql()
        {
            var products = LayDanhSachSanPham();
            var categories = LayDanhSachDanhMuc();
            var customers = XDocument.Load(PathKH).Descendants("KhachHang").Select(x => new KhachHang
            {
                MaKH = Value(x, "MaKH"),
                HoTen = Value(x, "HoTen"),
                Email = Value(x, "Email"),
                MatKhau = Value(x, "MatKhau"),
                SoDienThoai = Value(x, "SoDienThoai"),
                DiaChi = Value(x, "DiaChi")
            }).OrderBy(x => x.MaKH).ToList();
            var staffAccounts = LayDanhSachTaiKhoanNoiBo();
            var vouchers = LayDanhSachVoucher();
            var orders = LayDanhSachDonHangTongHop();

            var productCodes = new HashSet<string>(products.Select(p => p.MaSP), StringComparer.OrdinalIgnoreCase);
            var customerCodes = new HashSet<string>(customers.Select(c => c.MaKH), StringComparer.OrdinalIgnoreCase);
            var voucherCodes = new HashSet<string>(vouchers.Select(v => v.MaVoucher), StringComparer.OrdinalIgnoreCase);

            using (var con = new SqlConnection(connectionString))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    // Bật chế độ đồng bộ: Trigger tồn kho/voucher bỏ qua trừ lặp, nhưng Trigger tính tiền hóa đơn VẪN tự tính!
                    using (var syncOn = new SqlCommand("EXEC sp_set_session_context @key = N'IsSyncMode', @value = 1;", con, tx))
                        syncOn.ExecuteNonQuery();

                    // Xóa theo đúng thứ tự khóa ngoại (bảng con trước, bảng cha sau)
                    var deleteOrder = new[] { "LichSuTonKho", "ChiTietDonHang", "DonHang", "Voucher", "SanPham", "KhachHang", "TaiKhoan", "DanhMuc" };
                    foreach (var tbl in deleteOrder)
                    {
                        if (TableExists(con, tx, tbl))
                            new SqlCommand("DELETE FROM dbo." + tbl, con, tx).ExecuteNonQuery();
                    }

                    // 1. Đảm bảo bảng VaiTro có đủ 5 vai trò chuẩn
                    if (TableExists(con, tx, "VaiTro"))
                    {
                        var roles = new[]
                        {
                            new[] { "Admin", "Quản trị viên hệ thống", "Toàn quyền quản trị nhân sự, kho hàng, bán hàng, báo cáo và đồng bộ CSDL" },
                            new[] { "Sales", "Nhân viên Bán hàng & CSKH", "Duyệt đơn hàng, quản lý khách hàng CRM, khuyến mãi voucher và tư vấn showroom" },
                            new[] { "Warehouse", "Thủ kho", "Quản lý sản phẩm, danh mục không gian, kiểm kê mã SKU và báo cáo tồn kho" },
                            new[] { "Accountant", "Kế toán", "Theo dõi doanh thu, in/xuất hóa đơn, báo cáo tồn kho và xuất dữ liệu Excel/XML/XSLT" },
                            new[] { "Customer", "Khách hàng thành viên", "Mua sắm trực tuyến, áp mã ưu đãi, theo dõi đơn hàng và đánh giá sản phẩm" }
                        };
                        foreach (var r in roles)
                        using (var cmd = new SqlCommand(
                            "IF NOT EXISTS (SELECT 1 FROM dbo.VaiTro WHERE MaVaiTro = @Ma) " +
                            "INSERT INTO dbo.VaiTro (MaVaiTro, TenVaiTro, MoTa) VALUES (@Ma, @Ten, @MoTa)", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@Ma", r[0]);
                            cmd.Parameters.AddWithValue("@Ten", r[1]);
                            cmd.Parameters.AddWithValue("@MoTa", r[2]);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 2. Đồng bộ DanhMuc
                    if (TableExists(con, tx, "DanhMuc"))
                    {
                        foreach (var cat in categories)
                        using (var cmd = new SqlCommand("INSERT INTO dbo.DanhMuc (TenDanhMuc) VALUES (@Ten)", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@Ten", cat);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 3. Đồng bộ TaiKhoan (nhân sự nội bộ)
                    if (TableExists(con, tx, "TaiKhoan"))
                    {
                        foreach (var tk in staffAccounts)
                        using (var cmd = new SqlCommand(
                            "INSERT INTO dbo.TaiKhoan (MaTK,TenDangNhap,HoTen,Email,MatKhau,MaVaiTro,SoDienThoai,TrangThai) " +
                            "VALUES (@MaTK,@User,@HoTen,@Email,@MatKhau,@Role,@SDT,@TrangThai)", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@MaTK", tk.MaTK ?? "");
                            cmd.Parameters.AddWithValue("@User", tk.TenDangNhap ?? "");
                            cmd.Parameters.AddWithValue("@HoTen", tk.HoTen ?? "");
                            cmd.Parameters.AddWithValue("@Email", tk.Email ?? "");
                            cmd.Parameters.AddWithValue("@MatKhau", tk.MatKhau ?? "");
                            cmd.Parameters.AddWithValue("@Role", tk.MaVaiTro ?? "Sales");
                            cmd.Parameters.AddWithValue("@SDT", tk.SoDienThoai ?? "");
                            cmd.Parameters.AddWithValue("@TrangThai", string.IsNullOrWhiteSpace(tk.TrangThai) ? "Hoạt động" : tk.TrangThai);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 4. Đồng bộ KhachHang
                    if (TableExists(con, tx, "KhachHang"))
                    {
                        foreach (var kh in customers)
                        using (var cmd = new SqlCommand(
                            "INSERT INTO dbo.KhachHang (MaKH,HoTen,Email,MatKhau,SoDienThoai,DiaChi) VALUES (@MaKH,@HoTen,@Email,@MatKhau,@SDT,@DiaChi)", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@MaKH", kh.MaKH ?? "");
                            cmd.Parameters.AddWithValue("@HoTen", kh.HoTen ?? "");
                            cmd.Parameters.AddWithValue("@Email", kh.Email ?? "");
                            cmd.Parameters.AddWithValue("@MatKhau", kh.MatKhau ?? "");
                            cmd.Parameters.AddWithValue("@SDT", kh.SoDienThoai ?? "");
                            cmd.Parameters.AddWithValue("@DiaChi", kh.DiaChi ?? "");
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 5. Đồng bộ SanPham
                    foreach (var p in products)
                    using (var cmd = new SqlCommand(
                        "INSERT INTO dbo.SanPham (MaSP,TenSP,DanhMuc,ChatLieu,KichThuoc,MauSac,GiaBan,SoLuongTon,BaoHanh,XuatXu,HinhAnh) " +
                        "VALUES (@MaSP,@TenSP,@DanhMuc,@ChatLieu,@KichThuoc,@MauSac,@GiaBan,@SoLuongTon,@BaoHanh,@XuatXu,@HinhAnh)", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@MaSP", p.MaSP ?? "");
                        cmd.Parameters.AddWithValue("@TenSP", p.TenSP ?? "");
                        cmd.Parameters.AddWithValue("@DanhMuc", p.DanhMuc ?? "");
                        cmd.Parameters.AddWithValue("@ChatLieu", p.ChatLieu ?? "");
                        cmd.Parameters.AddWithValue("@KichThuoc", p.KichThuoc ?? "");
                        cmd.Parameters.AddWithValue("@MauSac", p.MauSac ?? "");
                        cmd.Parameters.AddWithValue("@GiaBan", p.GiaBan);
                        cmd.Parameters.AddWithValue("@SoLuongTon", p.SoLuongTon);
                        cmd.Parameters.AddWithValue("@BaoHanh", p.BaoHanh ?? "");
                        cmd.Parameters.AddWithValue("@XuatXu", p.XuatXu ?? "");
                        cmd.Parameters.AddWithValue("@HinhAnh", p.HinhAnh ?? "");
                        cmd.ExecuteNonQuery();
                    }

                    // 6. Đồng bộ Voucher
                    if (TableExists(con, tx, "Voucher"))
                    {
                        foreach (var v in vouchers)
                        using (var cmd = new SqlCommand(
                            "INSERT INTO dbo.Voucher (MaVoucher,MoTa,LoaiGiam,GiaTri,GiamToiDa,DonToiThieu,SoLuotConLai,TrangThai) " +
                            "VALUES (@Ma,@MoTa,@Loai,@GiaTri,@ToiDa,@ToiThieu,@Luot,@TrangThai)", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@Ma", v.MaVoucher ?? "");
                            cmd.Parameters.AddWithValue("@MoTa", v.MoTa ?? "");
                            cmd.Parameters.AddWithValue("@Loai", string.Equals(v.LoaiGiam, "PhanTram", StringComparison.OrdinalIgnoreCase) ? "PhanTram" : "TienMat");
                            cmd.Parameters.AddWithValue("@GiaTri", v.GiaTri);
                            cmd.Parameters.AddWithValue("@ToiDa", v.GiamToiDa);
                            cmd.Parameters.AddWithValue("@ToiThieu", v.DonToiThieu);
                            cmd.Parameters.AddWithValue("@Luot", Math.Max(0, v.SoLuotConLai));
                            cmd.Parameters.AddWithValue("@TrangThai", string.IsNullOrWhiteSpace(v.TrangThai) ? "Hoạt động" : v.TrangThai);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 7. Đồng bộ DonHang & ChiTietDonHang (để Trigger trg_ChiTietDonHang_TuDongTinhTien tự động tính TamTinh/GiamGia/PhiVanChuyen/TongTien)
                    if (TableExists(con, tx, "DonHang"))
                    {
                        foreach (var dh in orders)
                        {
                            if (!customerCodes.Contains(dh.MaKH ?? "")) continue;
                            var validVoucher = !string.IsNullOrWhiteSpace(dh.MaVoucher) && voucherCodes.Contains(dh.MaVoucher.Trim())
                                ? (object)dh.MaVoucher.Trim().ToUpperInvariant()
                                : DBNull.Value;

                            using (var cmd = new SqlCommand(
                                "INSERT INTO dbo.DonHang (MaDH,MaKH,NgayDat,TrangThai,PhuongThucThanhToan,MaVoucher,TamTinh,GiamGia,PhiVanChuyen,TongTien) " +
                                "VALUES (@MaDH,@MaKH,@NgayDat,@TrangThai,@PTTT,@MaVoucher,0,0,0,0)", con, tx))
                            {
                                cmd.Parameters.AddWithValue("@MaDH", dh.MaDH ?? "");
                                cmd.Parameters.AddWithValue("@MaKH", dh.MaKH ?? "");
                                cmd.Parameters.AddWithValue("@NgayDat", dh.NgayDat ?? "");
                                cmd.Parameters.AddWithValue("@TrangThai", string.IsNullOrWhiteSpace(dh.TrangThai) ? "Chờ duyệt" : dh.TrangThai);
                                cmd.Parameters.AddWithValue("@PTTT", dh.PhuongThucThanhToan ?? "");
                                cmd.Parameters.AddWithValue("@MaVoucher", validVoucher);
                                cmd.ExecuteNonQuery();
                            }

                            if (TableExists(con, tx, "ChiTietDonHang") && dh.Items != null)
                            {
                                foreach (var item in dh.Items)
                                {
                                    if (!productCodes.Contains(item.MaSP ?? "")) continue;
                                    using (var cmd = new SqlCommand(
                                        "INSERT INTO dbo.ChiTietDonHang (MaDH,MaSP,SoLuong,DonGia) VALUES (@MaDH,@MaSP,@SoLuong,@DonGia)", con, tx))
                                    {
                                        cmd.Parameters.AddWithValue("@MaDH", dh.MaDH ?? "");
                                        cmd.Parameters.AddWithValue("@MaSP", item.MaSP ?? "");
                                        cmd.Parameters.AddWithValue("@SoLuong", Math.Max(1, item.SoLuong));
                                        cmd.Parameters.AddWithValue("@DonGia", item.DonGia);
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }
                    }

                    // Tắt cờ đồng bộ trước khi commit
                    using (var syncOff = new SqlCommand("EXEC sp_set_session_context @key = N'IsSyncMode', @value = 0;", con, tx))
                        syncOff.ExecuteNonQuery();

                    tx.Commit();
                }
            }
            return string.Format("Đã đồng bộ thành công {0} sản phẩm, {1} danh mục, {2} tài khoản nhân sự, {3} khách hàng, {4} voucher và {5} đơn hàng sang SQL Server (QuanLyNoiThat) — Trigger tự động đã tính lại toàn bộ hóa đơn!",
                products.Count, categories.Count, staffAccounts.Count, customers.Count, vouchers.Count, orders.Count);
        }

        public DataTable LayBangSqlTheoTen(string viewKey, out string viewTitle)
        {
            string sql;
            switch ((viewKey ?? "sanpham").Trim().ToLowerInvariant())
            {
                case "hoadon":
                    viewTitle = "View Hóa đơn tổng hợp (vw_HoaDonTongHop — Trigger tự động tính tiền)";
                    sql = "SELECT MaDH, NgayDat, KhachHang, HangThanhVien, TongSoLuong, TamTinh, MaVoucher, GiamGia, PhiVanChuyen, TongThanhToan, TrangThai FROM dbo.vw_HoaDonTongHop ORDER BY MaDH DESC";
                    break;
                case "khachhang":
                    viewTitle = "View Xếp hạng Khách hàng (vw_KhachHangXepHang — fn_XepHangKhachHang)";
                    sql = "SELECT MaKH, HoTen, Email, SoDienThoai, SoDonHopLe, TongChiTieu, HangThanhVien FROM dbo.vw_KhachHangXepHang ORDER BY TongChiTieu DESC, MaKH ASC";
                    break;
                case "doanhthu":
                    viewTitle = "View Doanh thu theo Danh mục (vw_DoanhThuTheoDanhMuc)";
                    sql = "SELECT DanhMuc, SoMauSanPham, SoLuongDaBan, DoanhThuBanHang FROM dbo.vw_DoanhThuTheoDanhMuc ORDER BY DoanhThuBanHang DESC";
                    break;
                case "taikhoan":
                    viewTitle = "View Tài khoản Hệ thống đa Actor (vw_DanhSachTaiKhoanHeThong)";
                    sql = "SELECT MaNguoiDung, TenDangNhap, HoTen, Email, SoDienThoai, MaVaiTro, TenVaiTro, TrangThai FROM dbo.vw_DanhSachTaiKhoanHeThong ORDER BY CASE MaVaiTro WHEN N'Admin' THEN 1 WHEN N'Sales' THEN 2 WHEN N'Warehouse' THEN 3 WHEN N'Accountant' THEN 4 ELSE 5 END, MaNguoiDung";
                    break;
                case "tonkho_log":
                    viewTitle = "Bảng Nhật ký Biến động Tồn kho (LichSuTonKho)";
                    sql = "SELECT TOP 50 MaLog, MaSP, MaDH, BienDong, TonTruoc, TonSau, LyDo, NguoiThucHien, ThoiGian FROM dbo.LichSuTonKho ORDER BY MaLog DESC";
                    break;
                default:
                    viewTitle = "Bảng Sản phẩm trên SQL Server (dbo.SanPham)";
                    sql = "SELECT MaSP, TenSP, DanhMuc, ChatLieu, GiaBan, SoLuongTon, BaoHanh, XuatXu FROM dbo.SanPham ORDER BY MaSP";
                    break;
            }
            var table = new DataTable("SqlView");
            using (var da = new SqlDataAdapter(sql, connectionString)) da.Fill(table);
            return table;
        }

        public List<SqlObjectInfo> LayDanhSachDoiTuongSql()
        {
            var descriptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "fn_TinhThanhTien", "Tính thành tiền dòng hàng (SoLuong × DonGia)" },
                { "fn_TinhPhiVanChuyen", "Miễn phí vận chuyển cho đơn từ 10.000.000 ₫, ngược lại 250.000 ₫" },
                { "fn_TinhGiamGiaVoucher", "Tính mức giảm theo mã Voucher (% hoặc tiền mặt, trần tối đa)" },
                { "fn_TinhTongThanhToanDonHang", "Tính tổng thanh toán cuối cùng của đơn hàng" },
                { "fn_XepHangKhachHang", "Tự động xếp hạng VIP (≥30tr), Thân thiết (≥10tr), Thành viên" },
                { "fn_BangChiTietHoaDon", "Hàm bảng (ITVF) trả về chi tiết hóa đơn kèm hạng khách hàng" },
                { "trg_ChiTietDonHang_TuDongTinhTien", "Tự điền đơn giá từ SanPham và tính lại TamTinh, GiamGia, PhiVanChuyen, TongTien" },
                { "trg_DonHang_CapNhatKhiDoiVoucher", "Tự động tính lại tổng hóa đơn khi thay đổi mã Voucher" },
                { "trg_ChiTietDonHang_QuanLyTonKho", "Kiểm soát chặn bán vượt tồn, tự trừ/hoàn kho & ghi LichSuTonKho" },
                { "trg_DonHang_HoanKhoKhiHuy", "Tự động hoàn tồn kho và ghi nhật ký khi đơn chuyển trạng thái 'Đã hủy'" },
                { "trg_DonHang_TruLuotVoucher", "Tự động trừ 1 lượt sử dụng Voucher khi phát sinh đơn mới" },
                { "vw_HoaDonTongHop", "Tổng hợp hóa đơn, hạng khách hàng, voucher và tổng tiền thanh toán" },
                { "vw_KhachHangXepHang", "Thống kê số đơn hợp lệ, tổng chi tiêu và hạng thành viên" },
                { "vw_DoanhThuTheoDanhMuc", "Báo cáo doanh thu và số lượng bán ra theo từng danh mục không gian" },
                { "vw_DanhSachTaiKhoanHeThong", "Hợp nhất tài khoản nhân sự nội bộ và khách hàng theo từng Actor" },
                { "sp_TinhLaiToanBoHoaDon", "Thủ tục tính lại toàn bộ hóa đơn sau khi cập nhật dữ liệu" },
                { "sp_ThemChiTietHoaDon", "Thủ tục thêm sản phẩm vào đơn hàng để Trigger tự điền giá & tính tiền" }
            };

            var list = new List<SqlObjectInfo>();
            try
            {
                using (var con = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(
                    "SELECT name, RTRIM(type) AS ObjType FROM sys.objects WHERE is_ms_shipped = 0 AND type IN ('TR','FN','IF','V','P') " +
                    "ORDER BY CASE RTRIM(type) WHEN 'TR' THEN 1 WHEN 'FN' THEN 2 WHEN 'IF' THEN 3 WHEN 'V' THEN 4 ELSE 5 END, name", con))
                {
                    con.Open();
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            var name = r.GetString(0);
                            var code = r.GetString(1);
                            string label;
                            switch (code)
                            {
                                case "TR": label = "Trigger tự động"; break;
                                case "FN": label = "Scalar Function"; break;
                                case "IF": label = "Table Function"; break;
                                case "V": label = "SQL View"; break;
                                default: label = "Stored Procedure"; break;
                            }
                            string desc;
                            descriptions.TryGetValue(name, out desc);
                            list.Add(new SqlObjectInfo
                            {
                                TenDoiTuong = name,
                                MaLoai = code,
                                LoaiHienThi = label,
                                MoTa = desc ?? "Đối tượng tự động hóa trên SQL Server QuanLyNoiThat"
                            });
                        }
                    }
                }
            }
            catch
            {
                // Nếu chưa kết nối SQL Server thì trả về danh sách rỗng để giao diện vẫn hiển thị ổn định
            }
            return list;
        }

        private static bool TableExists(SqlConnection con, SqlTransaction tx, string tableName)
        {
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @Name", con, tx))
            {
                cmd.Parameters.AddWithValue("@Name", tableName);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public string XuatSqlSangXml()
        {
            var table = new DataTable("SanPham");
            using (var da = new SqlDataAdapter("SELECT * FROM SanPham", connectionString)) da.Fill(table);
            var document = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("NoiThatStore",
                    table.Rows.Cast<DataRow>().Select(row =>
                        new XElement("SanPham",
                            table.Columns.Cast<DataColumn>().Select(column =>
                                new XElement(column.ColumnName,
                                    row[column] == DBNull.Value ? string.Empty : row[column].ToString()))))));
            document.Save(Path.Combine(appDataPath, "sanpham_export_sql.xml"));
            return "Đã xuất dữ liệu từ SQL Server ra file sanpham_export_sql.xml!";
        }

        public DataTable LayBangSanPhamSql()
        {
            var table = new DataTable("SanPham");
            using (var da = new SqlDataAdapter("SELECT * FROM SanPham", connectionString)) da.Fill(table);
            return table;
        }

        public string XuatBaoCaoHtmlXslt(string applicationPath)
        {
            var sourceProducts = LayDanhSachSanPham();
            var products = sourceProducts.Select(x => new XElement("SanPham",
                new XElement("MaSP", x.MaSP),
                new XElement("TenSP", x.TenSP),
                new XElement("DanhMuc", x.DanhMuc),
                new XElement("ChatLieu", x.ChatLieu),
                new XElement("GiaBan", x.GiaBan.ToString("N0")),
                new XElement("SoLuongTon", x.SoLuongTon),
                new XElement("ThanhTien", (x.GiaBan * x.SoLuongTon).ToString("N0")))).ToList();
            var report = new XDocument(new XElement("BaoCao",
                new XAttribute("NgayXuat", DateTime.Now.ToString("dd/MM/yyyy HH:mm")),
                products,
                new XElement("TongGiaTriTatCaSanPham", sourceProducts.Sum(x => x.GiaBan * x.SoLuongTon).ToString(CultureInfo.InvariantCulture))));
            var temp = Path.Combine(appDataPath, "temp_report.xml");
            var output = Path.Combine(applicationPath, "BaoCaoTonKho.html");
            report.Save(temp);
            var transform = new XslCompiledTransform();
            transform.Load(Path.Combine(appDataPath, "BaoCaoTonKho.xslt"));
            transform.Transform(temp, output);
            return "/BaoCaoTonKho.html";
        }

        public InventoryReportViewModel TaoBaoCaoTonKhoViewModel(string applicationPath)
        {
            var products = LayDanhSachSanPham();
            return new InventoryReportViewModel
            {
                Products = products,
                TotalStock = products.Sum(x => x.SoLuongTon),
                TotalValue = products.Sum(x => x.GiaBan * x.SoLuongTon),
                ReportUrl = "/BaoCaoTonKho.html",
                CodeSnippet = @"var products = service.LayDanhSachSanPham();
var totalStock = products.Sum(p => p.SoLuongTon);
var totalValue = products.Sum(p => p.GiaBan * p.SoLuongTon);
service.XuatBaoCaoHtmlXslt(Server.MapPath(""~/""));",
                XsltSnippet = LayXsltCodeSnippet()
            };
        }

        public List<SanPham> LaySanPhamBangXmlDocument(string maSP = "")
        {
            var doc = new XmlDocument();
            doc.Load(PathSP);
            var products = new List<SanPham>();
            var nodes = doc.SelectNodes("/NoiThatStore/SanPham");
            if (nodes == null) return products;

            foreach (XmlElement node in nodes)
            {
                if (!string.IsNullOrWhiteSpace(maSP) && !string.Equals(DocValue(node, "MaSP"), maSP.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                products.Add(new SanPham
                {
                    MaSP = DocValue(node, "MaSP"), TenSP = DocValue(node, "TenSP"), DanhMuc = DocValue(node, "DanhMuc"),
                    ChatLieu = DocValue(node, "ChatLieu"), KichThuoc = DocValue(node, "KichThuoc"), MauSac = DocValue(node, "MauSac"),
                    GiaBan = ParseDecimal(DocValue(node, "GiaBan")), SoLuongTon = ParseInt(DocValue(node, "SoLuongTon")),
                    BaoHanh = DocValue(node, "BaoHanh"), XuatXu = DocValue(node, "XuatXu"), HinhAnh = DocValue(node, "HinhAnh")
                });
            }
            return products;
        }

        public bool ThemSanPhamBangXmlDocument(SanPham sp)
        {
            var doc = new XmlDocument();
            doc.Load(PathSP);
            if (doc.SelectSingleNode("/NoiThatStore/SanPham[MaSP=" + XPathLiteral(sp.MaSP) + "]") != null) return false;
            var node = doc.CreateElement("SanPham");
            SetDocValue(doc, node, "MaSP", sp.MaSP);
            SetDocValue(doc, node, "TenSP", sp.TenSP);
            SetDocValue(doc, node, "DanhMuc", sp.DanhMuc);
            SetDocValue(doc, node, "ChatLieu", sp.ChatLieu);
            SetDocValue(doc, node, "KichThuoc", sp.KichThuoc);
            SetDocValue(doc, node, "MauSac", sp.MauSac);
            SetDocValue(doc, node, "GiaBan", sp.GiaBan.ToString(System.Globalization.CultureInfo.InvariantCulture));
            SetDocValue(doc, node, "SoLuongTon", sp.SoLuongTon.ToString());
            SetDocValue(doc, node, "BaoHanh", sp.BaoHanh);
            SetDocValue(doc, node, "XuatXu", sp.XuatXu);
            SetDocValue(doc, node, "HinhAnh", sp.HinhAnh);
            doc.DocumentElement.AppendChild(node);
            doc.Save(PathSP);
            return true;
        }

        public bool SuaSanPhamBangXmlDocument(SanPham sp)
        {
            var doc = new XmlDocument();
            doc.Load(PathSP);
            var node = doc.SelectSingleNode("/NoiThatStore/SanPham[MaSP=" + XPathLiteral(sp.MaSP) + "]") as XmlElement;
            if (node == null) return false;
            SetDocValue(doc, node, "TenSP", sp.TenSP);
            SetDocValue(doc, node, "DanhMuc", sp.DanhMuc);
            SetDocValue(doc, node, "ChatLieu", sp.ChatLieu);
            SetDocValue(doc, node, "KichThuoc", sp.KichThuoc);
            SetDocValue(doc, node, "MauSac", sp.MauSac);
            SetDocValue(doc, node, "GiaBan", sp.GiaBan.ToString(System.Globalization.CultureInfo.InvariantCulture));
            SetDocValue(doc, node, "SoLuongTon", sp.SoLuongTon.ToString());
            SetDocValue(doc, node, "BaoHanh", sp.BaoHanh);
            SetDocValue(doc, node, "XuatXu", sp.XuatXu);
            if (!string.IsNullOrWhiteSpace(sp.HinhAnh)) SetDocValue(doc, node, "HinhAnh", sp.HinhAnh);
            doc.Save(PathSP);
            return true;
        }

        public bool XoaSanPhamBangXmlDocument(string maSP)
        {
            var doc = new XmlDocument();
            doc.Load(PathSP);
            var node = doc.SelectSingleNode("/NoiThatStore/SanPham[MaSP=" + XPathLiteral(maSP) + "]");
            if (node == null) return false;
            node.ParentNode.RemoveChild(node);
            doc.Save(PathSP);
            return true;
        }

        public string LayXmlDocumentCodeSnippet()
        {
            return "var doc = new XmlDocument();\n" +
                   "doc.Load(PathSP);\n" +
                   "var node = doc.SelectSingleNode(\"/NoiThatStore/SanPham[MaSP='NT01']\");\n" +
                   "node.SelectSingleNode(\"TenSP\").InnerText = \"Tên mới\";\n" +
                   "doc.Save(PathSP);";
        }

        public string TaoNhatKyBai1()
        {
            var doc = new XmlDocument();
            doc.Load(PathSP);
            var products = doc.SelectNodes("/NoiThatStore/SanPham");
            var log = new StringBuilder();
            log.AppendLine("Trạng thái kho dữ liệu: Sẵn sàng (" + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + ")");
            log.AppendLine("Tổng số mã sản phẩm đang quản lý: " + products.Count + " SKU");
            var lowCount = 0;
            foreach (XmlElement product in products.Cast<XmlElement>())
            {
                if (ParseInt(DocValue(product, "SoLuongTon")) <= 6) lowCount++;
            }
            log.AppendLine("Cảnh báo tồn kho thấp (<= 6 sp): " + lowCount + " mã hàng");
            log.AppendLine("-------------------------------------------");
            foreach (XmlElement product in products.Cast<XmlElement>().Take(6))
                log.AppendLine("[" + DocValue(product, "MaSP") + "] " + DocValue(product, "TenSP") + " — Tồn: " + DocValue(product, "SoLuongTon"));
            if (products.Count > 6) log.AppendLine("... và " + (products.Count - 6) + " mã hàng khác.");
            return log.ToString();
        }

        // ==================== VOUCHER / KHUYẾN MÃI ====================
        public List<Voucher> LayDanhSachVoucher()
        {
            if (!File.Exists(PathVC)) return new List<Voucher>();
            return XDocument.Load(PathVC).Descendants("Voucher").Select(v => new Voucher
            {
                MaVoucher = Value(v, "MaVoucher"),
                MoTa = Value(v, "MoTa"),
                LoaiGiam = Value(v, "LoaiGiam"),
                GiaTri = ParseDecimal(Value(v, "GiaTri")),
                GiamToiDa = ParseDecimal(Value(v, "GiamToiDa")),
                DonToiThieu = ParseDecimal(Value(v, "DonToiThieu")),
                SoLuotConLai = ParseInt(Value(v, "SoLuotConLai")),
                TrangThai = string.IsNullOrWhiteSpace(Value(v, "TrangThai")) ? "Hoạt động" : Value(v, "TrangThai")
            }).ToList();
        }

        public decimal TinhGiamGiaVoucher(string code, decimal subTotal, out string message)
        {
            message = null;
            if (string.IsNullOrWhiteSpace(code)) return 0m;
            var normalized = code.Trim().ToUpperInvariant();
            var voucher = LayDanhSachVoucher().FirstOrDefault(v => string.Equals(v.MaVoucher, normalized, StringComparison.OrdinalIgnoreCase));
            if (voucher == null)
            {
                message = "Mã ưu đãi \"" + normalized + "\" không tồn tại.";
                return 0m;
            }
            if (!string.Equals(voucher.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase))
            {
                message = "Mã ưu đãi \"" + normalized + "\" hiện đang tạm dừng.";
                return 0m;
            }
            if (voucher.SoLuotConLai <= 0)
            {
                message = "Mã ưu đãi \"" + normalized + "\" đã hết lượt sử dụng.";
                return 0m;
            }
            if (subTotal < voucher.DonToiThieu)
            {
                message = "Mã \"" + normalized + "\" áp dụng cho đơn từ " + voucher.DonToiThieu.ToString("N0") + " ₫.";
                return 0m;
            }

            decimal discount = string.Equals(voucher.LoaiGiam, "PhanTram", StringComparison.OrdinalIgnoreCase)
                ? Math.Round(subTotal * voucher.GiaTri / 100m, 0)
                : voucher.GiaTri;

            if (voucher.GiamToiDa > 0 && discount > voucher.GiamToiDa) discount = voucher.GiamToiDa;
            if (discount > subTotal) discount = subTotal;
            message = "Áp dụng thành công mã " + voucher.MaVoucher + " (giảm " + discount.ToString("N0") + " ₫).";
            return discount;
        }

        private void TruLuotVoucher(string code)
        {
            if (!File.Exists(PathVC) || string.IsNullOrWhiteSpace(code)) return;
            var doc = XDocument.Load(PathVC);
            var node = doc.Descendants("Voucher").FirstOrDefault(v => string.Equals(Value(v, "MaVoucher"), code.Trim(), StringComparison.OrdinalIgnoreCase));
            if (node == null) return;
            var left = Math.Max(0, ParseInt(Value(node, "SoLuotConLai")) - 1);
            node.SetElementValue("SoLuotConLai", left);
            doc.Save(PathVC);
        }

        public bool ThemVoucher(Voucher v)
        {
            if (v == null || string.IsNullOrWhiteSpace(v.MaVoucher)) return false;
            var code = v.MaVoucher.Trim().ToUpperInvariant();
            var doc = File.Exists(PathVC) ? XDocument.Load(PathVC) : new XDocument(new XElement("Vouchers"));
            if (doc.Descendants("Voucher").Any(x => string.Equals(Value(x, "MaVoucher"), code, StringComparison.OrdinalIgnoreCase))) return false;
            var loai = string.Equals(v.LoaiGiam, "PhanTram", StringComparison.OrdinalIgnoreCase) ? "PhanTram" : "TienMat";
            var giamToiDa = v.GiamToiDa > 0 ? v.GiamToiDa : (loai == "TienMat" ? v.GiaTri : 2000000m);
            doc.Root.Add(new XElement("Voucher",
                new XElement("MaVoucher", code),
                new XElement("MoTa", (v.MoTa ?? string.Empty).Trim()),
                new XElement("LoaiGiam", loai),
                new XElement("GiaTri", v.GiaTri.ToString(CultureInfo.InvariantCulture)),
                new XElement("GiamToiDa", giamToiDa.ToString(CultureInfo.InvariantCulture)),
                new XElement("DonToiThieu", v.DonToiThieu.ToString(CultureInfo.InvariantCulture)),
                new XElement("SoLuotConLai", Math.Max(1, v.SoLuotConLai)),
                new XElement("TrangThai", "Hoạt động")));
            doc.Save(PathVC);
            return true;
        }

        public void ChuyenTrangThaiVoucher(string code)
        {
            if (!File.Exists(PathVC) || string.IsNullOrWhiteSpace(code)) return;
            var doc = XDocument.Load(PathVC);
            var node = doc.Descendants("Voucher").FirstOrDefault(x => string.Equals(Value(x, "MaVoucher"), code.Trim(), StringComparison.OrdinalIgnoreCase));
            if (node == null) return;
            var current = Value(node, "TrangThai");
            node.SetElementValue("TrangThai", string.Equals(current, "Hoạt động", StringComparison.OrdinalIgnoreCase) ? "Tạm dừng" : "Hoạt động");
            doc.Save(PathVC);
        }

        public void XoaVoucher(string code)
        {
            if (!File.Exists(PathVC) || string.IsNullOrWhiteSpace(code)) return;
            var doc = XDocument.Load(PathVC);
            var node = doc.Descendants("Voucher").FirstOrDefault(x => string.Equals(Value(x, "MaVoucher"), code.Trim(), StringComparison.OrdinalIgnoreCase));
            if (node != null) { node.Remove(); doc.Save(PathVC); }
        }

        // ==================== ĐÁNH GIÁ SẢN PHẨM ====================
        public List<DanhGiaSanPham> LayDanhGiaSanPham(string maSP = "")
        {
            if (!File.Exists(PathDG)) return new List<DanhGiaSanPham>();
            var prodMap = LayDanhSachSanPham().ToDictionary(p => p.MaSP, p => p.TenSP);
            var query = XDocument.Load(PathDG).Descendants("DanhGia").Select(x =>
            {
                var code = Value(x, "MaSP");
                string prodName;
                prodMap.TryGetValue(code, out prodName);
                return new DanhGiaSanPham
                {
                    MaDG = Value(x, "MaDG"),
                    MaSP = code,
                    TenSP = prodName ?? code,
                    TenKhachHang = Value(x, "TenKhachHang"),
                    SoSao = Math.Max(1, Math.Min(5, ParseInt(Value(x, "SoSao")))),
                    NoiDung = Value(x, "NoiDung"),
                    NgayDanhGia = Value(x, "NgayDanhGia")
                };
            });
            if (!string.IsNullOrWhiteSpace(maSP))
                query = query.Where(x => string.Equals(x.MaSP, maSP, StringComparison.OrdinalIgnoreCase));
            return query.OrderByDescending(x => ParseInt((x.MaDG ?? "").Replace("DG", ""))).ToList();
        }

        public void ThemDanhGia(string maSP, string tenKhachHang, int soSao, string noiDung)
        {
            if (string.IsNullOrWhiteSpace(maSP) || string.IsNullOrWhiteSpace(noiDung)) return;
            var doc = File.Exists(PathDG) ? XDocument.Load(PathDG) : new XDocument(new XElement("DanhGias"));
            var next = doc.Descendants("DanhGia").Select(x => ParseInt((Value(x, "MaDG") ?? "").Replace("DG", ""))).DefaultIfEmpty(0).Max() + 1;
            doc.Root.Add(new XElement("DanhGia",
                new XElement("MaDG", "DG" + next.ToString("D2")),
                new XElement("MaSP", maSP.Trim()),
                new XElement("TenKhachHang", string.IsNullOrWhiteSpace(tenKhachHang) ? "Khách hàng Chạm Nhà" : tenKhachHang.Trim()),
                new XElement("SoSao", Math.Max(1, Math.Min(5, soSao))),
                new XElement("NoiDung", noiDung.Trim()),
                new XElement("NgayDanhGia", DateTime.Now.ToString("dd/MM/yyyy"))));
            doc.Save(PathDG);
        }

        public void XoaDanhGia(string maDG)
        {
            if (!File.Exists(PathDG) || string.IsNullOrWhiteSpace(maDG)) return;
            var doc = XDocument.Load(PathDG);
            var node = doc.Descendants("DanhGia").FirstOrDefault(x => string.Equals(Value(x, "MaDG"), maDG, StringComparison.OrdinalIgnoreCase));
            if (node != null) { node.Remove(); doc.Save(PathDG); }
        }

        // ==================== LIÊN HỆ / ĐẶT LỊCH TƯ VẤN ====================
        public List<LienHeTuVan> LayDanhSachLienHe()
        {
            if (!File.Exists(PathLH)) return new List<LienHeTuVan>();
            return XDocument.Load(PathLH).Descendants("LienHe").Select(x => new LienHeTuVan
            {
                MaLH = Value(x, "MaLH"),
                HoTen = Value(x, "HoTen"),
                SoDienThoai = Value(x, "SoDienThoai"),
                KhongGian = Value(x, "KhongGian"),
                GhiChu = Value(x, "GhiChu"),
                NgayGui = Value(x, "NgayGui"),
                TrangThai = string.IsNullOrWhiteSpace(Value(x, "TrangThai")) ? "Chờ tư vấn" : Value(x, "TrangThai")
            }).OrderByDescending(x => ParseInt((x.MaLH ?? "").Replace("LH", ""))).ToList();
        }

        public void ThemLienHe(LienHeTuVan item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.HoTen) || string.IsNullOrWhiteSpace(item.SoDienThoai)) return;
            var doc = File.Exists(PathLH) ? XDocument.Load(PathLH) : new XDocument(new XElement("LienHes"));
            var next = doc.Descendants("LienHe").Select(x => ParseInt((Value(x, "MaLH") ?? "").Replace("LH", ""))).DefaultIfEmpty(0).Max() + 1;
            doc.Root.Add(new XElement("LienHe",
                new XElement("MaLH", "LH" + next.ToString("D2")),
                new XElement("HoTen", item.HoTen.Trim()),
                new XElement("SoDienThoai", item.SoDienThoai.Trim()),
                new XElement("KhongGian", (item.KhongGian ?? "Tư vấn chung").Trim()),
                new XElement("GhiChu", (item.GhiChu ?? string.Empty).Trim()),
                new XElement("NgayGui", DateTime.Now.ToString("dd/MM/yyyy HH:mm")),
                new XElement("TrangThai", "Chờ tư vấn")));
            doc.Save(PathLH);
        }

        public void CapNhatTrangThaiLienHe(string maLH, string trangThai)
        {
            if (!File.Exists(PathLH) || string.IsNullOrWhiteSpace(maLH)) return;
            var doc = XDocument.Load(PathLH);
            var node = doc.Descendants("LienHe").FirstOrDefault(x => string.Equals(Value(x, "MaLH"), maLH, StringComparison.OrdinalIgnoreCase));
            if (node == null) return;
            node.SetElementValue("TrangThai", string.IsNullOrWhiteSpace(trangThai) ? "Chờ tư vấn" : trangThai);
            doc.Save(PathLH);
        }

        public void XoaLienHe(string maLH)
        {
            if (!File.Exists(PathLH) || string.IsNullOrWhiteSpace(maLH)) return;
            var doc = XDocument.Load(PathLH);
            var node = doc.Descendants("LienHe").FirstOrDefault(x => string.Equals(Value(x, "MaLH"), maLH, StringComparison.OrdinalIgnoreCase));
            if (node != null) { node.Remove(); doc.Save(PathLH); }
        }

        private static string DocValue(XmlElement node, string name)
        {
            var child = node == null ? null : node.SelectSingleNode(name);
            return child == null ? string.Empty : child.InnerText;
        }

        private static void SetDocValue(XmlDocument doc, XmlElement node, string name, object value)
        {
            var child = node.SelectSingleNode(name) as XmlElement;
            if (child == null)
            {
                child = doc.CreateElement(name);
                node.AppendChild(child);
            }
            child.InnerText = value == null ? string.Empty : value.ToString();
        }

        private static string XPathLiteral(string value)
        {
            return "'" + (value ?? string.Empty).Replace("'", "&apos;") + "'";
        }

        public KhachHang DangNhap(string email, string matKhau)
        {
            return XDocument.Load(PathKH).Descendants("KhachHang").Where(x => Value(x, "Email") == email && Value(x, "MatKhau") == matKhau)
                .Select(x => new KhachHang { MaKH = Value(x, "MaKH"), HoTen = Value(x, "HoTen"), Email = Value(x, "Email") }).FirstOrDefault();
        }

        private static string Value(XElement element, string name) { return element == null || element.Element(name) == null ? "" : element.Element(name).Value; }
        private static int ParseInt(string value) { int result; return int.TryParse(value, out result) ? result : 0; }
        private static decimal ParseDecimal(string value) { decimal result; return decimal.TryParse(value, out result) ? result : 0m; }
    }
}
