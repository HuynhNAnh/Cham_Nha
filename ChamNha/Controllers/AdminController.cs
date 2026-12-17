using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ChamNha.Models;
using ChamNha.Services;

namespace ChamNha.Controllers
{
    public class AdminController : Controller
    {
        private static readonly string[] AllStaffRoles = { "Admin", "Sales", "Warehouse", "Accountant" };
        private static readonly HashSet<string> SalesExports = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "donhang", "hoadon", "khachhang", "voucher", "tuvan", "danhgia" };
        private static readonly HashSet<string> WarehouseExports = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "sanpham", "tonkho", "danhmuc" };

        private XmlCoreService Service { get { return new XmlCoreService(Server.MapPath("~/")); } }
        private ExportService Exporter { get { return new ExportService(Server.MapPath("~/")); } }

        private string CurrentRole { get { return Session["Role"] as string ?? string.Empty; } }
        private bool IsStaff { get { return AllStaffRoles.Contains(CurrentRole); } }
        private bool HasRole(params string[] roles) { return roles != null && roles.Contains(CurrentRole); }

        private bool CanExportType(string loai)
        {
            if (CurrentRole == "Admin" || CurrentRole == "Accountant") return true;
            var key = (loai ?? string.Empty).Trim().ToLowerInvariant();
            if (CurrentRole == "Sales") return SalesExports.Contains(key);
            if (CurrentRole == "Warehouse") return WarehouseExports.Contains(key);
            return false;
        }

        private ActionResult GuardGet(string featureName, string returnAction, params string[] allowedRoles)
        {
            if (!IsStaff)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(returnAction, "Admin") });
            if (!HasRole(allowedRoles))
            {
                TempData["AdminError"] = "Vai trò \"" + XmlCoreService.LayTenVaiTro(CurrentRole) + "\" không có quyền truy cập phân hệ " + featureName + ".";
                return RedirectToAction("Index", "Admin");
            }
            return null;
        }

        private ActionResult GuardPost(string featureName, params string[] allowedRoles)
        {
            if (!IsStaff) return new HttpUnauthorizedResult();
            if (!HasRole(allowedRoles))
            {
                TempData["AdminError"] = "Vai trò \"" + XmlCoreService.LayTenVaiTro(CurrentRole) + "\" không có quyền thực hiện thao tác: " + featureName + ".";
                return RedirectToAction("Index", "Admin");
            }
            return null;
        }

        public ActionResult Index()
        {
            var deny = GuardGet("Bảng điều khiển", "Index", "Admin", "Sales", "Warehouse", "Accountant");
            if (deny != null) return deny;

            var products = Service.LayDanhSachSanPham();
            var allOrders = Service.LayDanhSachDonHangTongHop();
            var customers = Service.LayDanhSachKhachHang();
            var consultations = Service.LayDanhSachLienHe();
            var vouchers = Service.LayDanhSachVoucher();
            var reviews = Service.LayDanhGiaSanPham();
            var activeOrders = allOrders.Where(o => !string.Equals(o.TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase)).ToList();

            var vm = new AdminDashboardViewModel
            {
                Products = products,
                TongNodeDOM = Service.DemSoSanPhamDOM(),
                TotalRevenue = activeOrders.Sum(o => o.TongThanhToan),
                TotalOrders = allOrders.Count,
                PendingOrders = allOrders.Count(o => string.Equals(o.TrangThai, "Chờ duyệt", StringComparison.OrdinalIgnoreCase)),
                TotalCustomers = customers.Count,
                TotalStock = products.Sum(p => p.SoLuongTon),
                LowStockCount = products.Count(p => p.SoLuongTon <= 6),
                PendingConsultations = consultations.Count(c => string.Equals(c.TrangThai, "Chờ tư vấn", StringComparison.OrdinalIgnoreCase)),
                ActiveVouchers = vouchers.Count(v => string.Equals(v.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase) && v.SoLuotConLai > 0),
                TotalReviews = reviews.Count,
                RecentOrders = allOrders.Take(5).ToList(),
                LowStockProducts = products.OrderBy(p => p.SoLuongTon).Take(5).ToList(),
                CategoryStats = Service.LayThongKeDanhMuc()
            };
            return View(vm);
        }

        // ==================== QUẢN LÝ TÀI KHOẢN & PHÂN QUYỀN (ADMIN ONLY) ====================
        [HttpGet]
        public ActionResult TaiKhoan(string role = "All")
        {
            var deny = GuardGet("Quản lý Tài khoản & Phân quyền", "TaiKhoan", "Admin");
            if (deny != null) return deny;

            var staff = Service.LayDanhSachTaiKhoanNoiBo();
            if (!string.IsNullOrWhiteSpace(role) && !string.Equals(role, "All", StringComparison.OrdinalIgnoreCase))
                staff = staff.Where(x => string.Equals(x.MaVaiTro, role, StringComparison.OrdinalIgnoreCase)).ToList();

            return View(new AdminAccountsViewModel
            {
                StaffAccounts = staff,
                CustomerAccounts = Service.LayDanhSachKhachHang(),
                CustomerStats = Service.LayThongKeKhachHang(),
                RoleFilter = string.IsNullOrWhiteSpace(role) ? "All" : role
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemTaiKhoan(TaiKhoanHeThong model)
        {
            var deny = GuardPost("Tạo tài khoản nhân sự", "Admin");
            if (deny != null) return deny;

            string error;
            if (Service.ThemTaiKhoanNoiBo(model, out error))
                TempData["AdminMsg"] = "Đã tạo tài khoản nhân sự \"" + (model.TenDangNhap ?? "").Trim() + "\" (" + XmlCoreService.LayTenVaiTro(model.MaVaiTro) + ").";
            else
                TempData["AdminError"] = error ?? "Không thể tạo tài khoản.";
            return RedirectToAction("TaiKhoan");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatVaiTro(string maTK, string maVaiTro)
        {
            var deny = GuardPost("Thay đổi vai trò tài khoản", "Admin");
            if (deny != null) return deny;

            string error;
            if (Service.CapNhatVaiTroTaiKhoan(maTK, maVaiTro, out error))
                TempData["AdminMsg"] = "Đã cập nhật vai trò tài khoản " + maTK + " thành " + XmlCoreService.LayTenVaiTro(maVaiTro) + ".";
            else
                TempData["AdminError"] = error ?? "Không thể cập nhật vai trò.";
            return RedirectToAction("TaiKhoan");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChuyenTrangThaiTaiKhoan(string maTK)
        {
            var deny = GuardPost("Khóa/Mở khóa tài khoản", "Admin");
            if (deny != null) return deny;

            string error;
            if (Service.ChuyenTrangThaiTaiKhoan(maTK, out error))
                TempData["AdminMsg"] = "Đã chuyển đổi trạng thái hoạt động của tài khoản " + maTK + ".";
            else
                TempData["AdminError"] = error ?? "Không thể thay đổi trạng thái tài khoản.";
            return RedirectToAction("TaiKhoan");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaTaiKhoan(string maTK)
        {
            var deny = GuardPost("Xóa tài khoản nhân sự", "Admin");
            if (deny != null) return deny;

            string error;
            if (Service.XoaTaiKhoanNoiBo(maTK, out error))
                TempData["AdminMsg"] = "Đã xóa tài khoản " + maTK + " khỏi hệ thống.";
            else
                TempData["AdminError"] = error ?? "Không thể xóa tài khoản.";
            return RedirectToAction("TaiKhoan");
        }

        // ==================== ĐƠN HÀNG & HÓA ĐƠN ====================
        [HttpGet]
        public ActionResult DonHang(string maDH = "", string maKH = "", string view = "", string trangThai = "All")
        {
            var deny = GuardGet("Đơn hàng & Hóa đơn", "DonHang", "Admin", "Sales", "Accountant");
            if (deny != null) return deny;

            var mode = view;
            if (string.IsNullOrWhiteSpace(mode))
                mode = (!string.IsNullOrWhiteSpace(maDH) || !string.IsNullOrWhiteSpace(maKH)) ? "order" : "manage";

            var customers = Service.LayDanhSachKhachHang();
            var details = string.IsNullOrWhiteSpace(maDH) ? new List<ChiTietDonHangViewModel>() : Service.XemChiTietDonHang(maDH);
            var customerItems = string.IsNullOrWhiteSpace(maKH) ? new List<OrderAggregateRow>() : Service.TongHopMuaHangTheoKhach(maKH);
            var customer = customers.FirstOrDefault(x => x.MaKH == maKH);
            var firstDetail = details.FirstOrDefault();

            return View(new OrderLabViewModel
            {
                OrderNumbers = Service.LayMaDonHang(),
                Customers = customers,
                Items = Service.LayDanhSachMatHangBai6(),
                OrderDetails = details,
                CustomerItems = customerItems,
                AllOrders = Service.LayDanhSachDonHangTongHop(trangThai),
                CustomerStats = Service.LayThongKeKhachHang(),
                StatusFilter = string.IsNullOrWhiteSpace(trangThai) ? "All" : trangThai,
                SelectedOrder = maDH,
                SelectedCustomer = maKH,
                CustomerName = customer == null ? "" : customer.HoTen,
                OrderCustomerName = firstDetail == null ? "" : firstDetail.TenKhachHang,
                OrderDate = firstDetail == null ? "" : firstDetail.NgayDat,
                OrderStatus = firstDetail == null ? "" : firstDetail.TrangThai,
                ViewMode = mode,
                OrderTotal = details.Sum(x => x.ThanhTien),
                CustomerTotal = customerItems.Sum(x => x.ThanhTien),
            });
        }

        [HttpGet]
        public ActionResult InHoaDon(string maDH)
        {
            var deny = GuardGet("In hóa đơn", "DonHang", "Admin", "Sales", "Accountant");
            if (deny != null) return deny;

            var order = Service.LayDonHangTheoMa(maDH);
            if (order == null) return RedirectToAction("DonHang");
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThai(string maDH, string trangThai, string returnUrl = null)
        {
            var deny = GuardPost("Cập nhật trạng thái đơn hàng", "Admin", "Sales");
            if (deny != null) return deny;

            Service.CapNhatTrangThaiDonHang(maDH, trangThai);
            TempData["AdminMsg"] = "Đã cập nhật trạng thái đơn hàng " + maDH + " thành \"" + trangThai + "\".";
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("DonHang");
        }

        // ==================== KHÁCH HÀNG (CRM) ====================
        [HttpGet]
        public ActionResult KhachHang(string q = "")
        {
            var deny = GuardGet("Khách hàng (CRM)", "KhachHang", "Admin", "Sales", "Accountant");
            if (deny != null) return deny;

            var list = Service.LayDanhSachKhachHang();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                list = list.Where(c =>
                    (c.MaKH ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (c.HoTen ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (c.Email ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (c.SoDienThoai ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }
            return View(new AdminCustomersViewModel
            {
                Customers = list,
                CustomerStats = Service.LayThongKeKhachHang(),
                Query = q
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemKhachHang(RegisterViewModel model)
        {
            var deny = GuardPost("Thêm hồ sơ khách hàng", "Admin", "Sales");
            if (deny != null) return deny;

            if (model != null && string.IsNullOrWhiteSpace(model.XacNhanMatKhau))
                model.XacNhanMatKhau = model.MatKhau;
            string error;
            var created = Service.DangKyKhachHang(model, out error);
            TempData["AdminMsg"] = created != null
                ? "Đã thêm khách hàng mới " + created.HoTen + " (" + created.MaKH + ")."
                : (error ?? "Không thể thêm khách hàng.");
            return RedirectToAction("KhachHang");
        }

        // ==================== VOUCHER & KHUYẾN MÃI ====================
        [HttpGet]
        public ActionResult Voucher()
        {
            var deny = GuardGet("Khuyến mãi & Voucher", "Voucher", "Admin", "Sales");
            if (deny != null) return deny;
            return View(Service.LayDanhSachVoucher());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemVoucher(Voucher model)
        {
            var deny = GuardPost("Tạo mã ưu đãi", "Admin", "Sales");
            if (deny != null) return deny;

            TempData["AdminMsg"] = Service.ThemVoucher(model)
                ? "Đã tạo mã ưu đãi \"" + (model.MaVoucher ?? "").Trim().ToUpperInvariant() + "\"."
                : "Mã ưu đãi không hợp lệ hoặc đã tồn tại.";
            return RedirectToAction("Voucher");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChuyenTrangThaiVoucher(string maVoucher)
        {
            var deny = GuardPost("Cập nhật trạng thái Voucher", "Admin", "Sales");
            if (deny != null) return deny;

            Service.ChuyenTrangThaiVoucher(maVoucher);
            TempData["AdminMsg"] = "Đã cập nhật trạng thái mã ưu đãi " + maVoucher + ".";
            return RedirectToAction("Voucher");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaVoucher(string maVoucher)
        {
            var deny = GuardPost("Xóa mã ưu đãi", "Admin", "Sales");
            if (deny != null) return deny;

            Service.XoaVoucher(maVoucher);
            TempData["AdminMsg"] = "Đã xóa mã ưu đãi " + maVoucher + ".";
            return RedirectToAction("Voucher");
        }

        // ==================== TƯ VẤN & ĐÁNH GIÁ ====================
        [HttpGet]
        public ActionResult TuVan(string tab = "consult")
        {
            var deny = GuardGet("Tư vấn & Đánh giá", "TuVan", "Admin", "Sales");
            if (deny != null) return deny;

            return View(new AdminConsultationsViewModel
            {
                Consultations = Service.LayDanhSachLienHe(),
                Reviews = Service.LayDanhGiaSanPham(),
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "consult" : tab
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatLienHe(string maLH, string trangThai)
        {
            var deny = GuardPost("Cập nhật yêu cầu tư vấn", "Admin", "Sales");
            if (deny != null) return deny;

            Service.CapNhatTrangThaiLienHe(maLH, trangThai);
            TempData["AdminMsg"] = "Đã cập nhật trạng thái yêu cầu tư vấn " + maLH + ".";
            return RedirectToAction("TuVan", new { tab = "consult" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaLienHe(string maLH)
        {
            var deny = GuardPost("Xóa yêu cầu tư vấn", "Admin", "Sales");
            if (deny != null) return deny;

            Service.XoaLienHe(maLH);
            TempData["AdminMsg"] = "Đã xóa yêu cầu tư vấn " + maLH + ".";
            return RedirectToAction("TuVan", new { tab = "consult" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaDanhGia(string maDG)
        {
            var deny = GuardPost("Gỡ đánh giá sản phẩm", "Admin", "Sales");
            if (deny != null) return deny;

            Service.XoaDanhGia(maDG);
            TempData["AdminMsg"] = "Đã gỡ đánh giá " + maDG + ".";
            return RedirectToAction("TuVan", new { tab = "reviews" });
        }

        // ==================== SẢN PHẨM, DANH MỤC & KIỂM KÊ KHO ====================
        [HttpGet]
        public ActionResult SanPham()
        {
            var deny = GuardGet("Sản phẩm", "SanPham", "Admin", "Warehouse");
            if (deny != null) return deny;

            return View(new AdminProductsViewModel
            {
                Products = Service.LayDanhSachSanPham(),
                Categories = Service.LayDanhSachDanhMuc(),
                CodeSnippet = Service.LayQuanLySanPhamCodeSnippet()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemSanPham(SanPham sp, HttpPostedFileBase HinhAnhFile)
        {
            var deny = GuardPost("Thêm sản phẩm", "Admin", "Warehouse");
            if (deny != null) return deny;

            var uploaded = Service.LuuAnhSanPham(HinhAnhFile);
            if (!string.IsNullOrWhiteSpace(uploaded)) sp.HinhAnh = uploaded;
            if (ModelState.IsValid)
            {
                Service.ThemSanPham(sp);
                TempData["AdminMsg"] = "Đã thêm sản phẩm \"" + sp.TenSP + "\" vào hệ thống.";
            }
            return RedirectToAction("SanPham");
        }

        [HttpGet]
        public ActionResult SuaSanPham(string maSP)
        {
            var deny = GuardGet("Cập nhật sản phẩm", "SanPham", "Admin", "Warehouse");
            if (deny != null) return deny;

            ViewBag.DanhMucs = Service.LayDanhSachDanhMuc();
            return View(Service.LaySanPham(maSP));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaSanPham(SanPham sp, HttpPostedFileBase HinhAnhFile)
        {
            var deny = GuardPost("Sửa sản phẩm", "Admin", "Warehouse");
            if (deny != null) return deny;

            var uploaded = Service.LuuAnhSanPham(HinhAnhFile);
            if (!string.IsNullOrWhiteSpace(uploaded)) sp.HinhAnh = uploaded;
            if (ModelState.IsValid) Service.SuaSanPham(sp);
            TempData["AdminMsg"] = "Đã cập nhật thông tin sản phẩm " + sp.MaSP + ".";
            return RedirectToAction("SanPham");
        }

        public ActionResult XoaSanPham(string maSP)
        {
            var deny = GuardPost("Xóa sản phẩm", "Admin", "Warehouse");
            if (deny != null) return deny;

            Service.XoaSanPham(maSP);
            TempData["AdminMsg"] = "Đã xóa sản phẩm " + maSP + " khỏi kho hàng.";
            return RedirectToAction("SanPham");
        }

        [HttpGet]
        public ActionResult DanhMuc(string q = "", string sapXep = "name-asc", int page = 1)
        {
            var deny = GuardGet("Danh mục không gian", "DanhMuc", "Admin", "Warehouse");
            if (deny != null) return deny;

            var allCategories = Service.LayDanhSachDanhMuc();
            if (!string.IsNullOrWhiteSpace(q))
                allCategories = allCategories.Where(x => x.IndexOf(q.Trim(), StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            allCategories = sapXep == "name-desc" ? allCategories.OrderByDescending(x => x).ToList() : allCategories.OrderBy(x => x).ToList();
            const int pageSize = 6;
            var totalPages = Math.Max(1, (int)Math.Ceiling(allCategories.Count / (double)pageSize));
            page = Math.Max(1, Math.Min(page, totalPages));
            var visibleCategories = allCategories.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            ViewBag.DanhMucQuery = q;
            ViewBag.DanhMucSort = sapXep;
            ViewBag.DanhMucPage = page;
            ViewBag.DanhMucTotalPages = totalPages;
            return View(new AdminProductsViewModel
            {
                Products = Service.LayDanhSachSanPham(),
                Categories = visibleCategories,
                CodeSnippet = Service.LayDanhMucCodeSnippet()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemDanhMuc(string tenDanhMuc)
        {
            var deny = GuardPost("Thêm danh mục", "Admin", "Warehouse");
            if (deny != null) return deny;

            Service.ThemDanhMuc(tenDanhMuc);
            TempData["AdminMsg"] = "Đã thêm danh mục không gian mới.";
            return RedirectToAction("DanhMuc");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaDanhMuc(string tenCu, string tenMoi)
        {
            var deny = GuardPost("Đổi tên danh mục", "Admin", "Warehouse");
            if (deny != null) return deny;

            TempData["AdminMsg"] = Service.SuaDanhMuc(tenCu, tenMoi)
                ? "Đã cập nhật tên danh mục và đồng bộ cho toàn bộ sản phẩm liên quan."
                : "Không thể cập nhật danh mục. Tên mới có thể đã tồn tại.";
            return RedirectToAction("DanhMuc");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaDanhMuc(string tenDanhMuc)
        {
            var deny = GuardPost("Xóa danh mục", "Admin", "Warehouse");
            if (deny != null) return deny;

            Service.XoaDanhMuc(tenDanhMuc);
            TempData["AdminMsg"] = "Đã xóa danh mục \"" + tenDanhMuc + "\".";
            return RedirectToAction("DanhMuc");
        }

        [HttpGet]
        public ActionResult TraCuuKho(string maSP = "")
        {
            var deny = GuardGet("Kiểm kê & Tra cứu SKU", "TraCuuKho", "Admin", "Warehouse");
            if (deny != null) return deny;

            return View("ThaoTacXml", new XmlDocumentProductViewModel
            {
                Products = Service.LaySanPhamBangXmlDocument(maSP),
                SearchCode = maSP,
                CodeSnippet = Service.LayXmlDocumentCodeSnippet(),
                ExecutionLog = Service.TaoNhatKyBai1()
            });
        }

        [HttpGet]
        public ActionResult Bai1(string maSP = "")
        {
            return RedirectToAction("TraCuuKho", new { maSP = maSP });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemSanPhamXml(SanPham sp)
        {
            var deny = GuardPost("Thêm SKU kho", "Admin", "Warehouse");
            if (deny != null) return deny;

            TempData["XmlMessage"] = Service.ThemSanPhamBangXmlDocument(sp)
                ? "Đã thêm mới mã hàng " + sp.MaSP + " vào kho dữ liệu."
                : "Mã sản phẩm đã tồn tại trong kho.";
            return RedirectToAction("TraCuuKho");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaSanPhamXml(SanPham sp)
        {
            var deny = GuardPost("Cập nhật SKU kho", "Admin", "Warehouse");
            if (deny != null) return deny;

            TempData["XmlMessage"] = Service.SuaSanPhamBangXmlDocument(sp)
                ? "Đã cập nhật thông số mã hàng " + sp.MaSP + "."
                : "Không tìm thấy mã sản phẩm cần cập nhật.";
            return RedirectToAction("TraCuuKho");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaSanPhamXml(string maSP)
        {
            var deny = GuardPost("Xóa SKU kho", "Admin", "Warehouse");
            if (deny != null) return deny;

            TempData["XmlMessage"] = Service.XoaSanPhamBangXmlDocument(maSP)
                ? "Đã xóa mã hàng " + maSP + " khỏi kho dữ liệu."
                : "Không tìm thấy mã sản phẩm cần xóa.";
            return RedirectToAction("TraCuuKho");
        }

        // ==================== BÁO CÁO & XUẤT DỮ LIỆU ====================
        [HttpGet]
        public ActionResult BaoCao()
        {
            var deny = GuardGet("Báo cáo tồn kho", "BaoCao", "Admin", "Warehouse", "Accountant");
            if (deny != null) return deny;

            var model = Service.TaoBaoCaoTonKhoViewModel(Server.MapPath("~/"));
            model.ReportUrl = TempData["ReportUrl"] as string ?? model.ReportUrl;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TaoBaoCao()
        {
            var deny = GuardPost("Tạo bản in báo cáo tồn kho", "Admin", "Warehouse", "Accountant");
            if (deny != null) return deny;

            TempData["ReportUrl"] = Service.XuatBaoCaoHtmlXslt(Server.MapPath("~/"));
            TempData["AdminMsg"] = "Đã cập nhật bản báo cáo tồn kho sẵn sàng in ấn.";
            return RedirectToAction("BaoCao");
        }

        public ActionResult XuatBaoCaoXslt()
        {
            var deny = GuardGet("Báo cáo tồn kho XSLT", "BaoCao", "Admin", "Warehouse", "Accountant");
            if (deny != null) return deny;

            return Redirect(Service.XuatBaoCaoHtmlXslt(Server.MapPath("~/")));
        }

        [HttpGet]
        public ActionResult XuatDuLieu()
        {
            var deny = GuardGet("Xuất dữ liệu & Hóa đơn", "XuatDuLieu", "Admin", "Sales", "Warehouse", "Accountant");
            if (deny != null) return deny;

            ViewBag.Orders = Service.LayDanhSachDonHangTongHop();
            ViewBag.ProductCount = Service.LayDanhSachSanPham().Count;
            ViewBag.CategoryCount = Service.LayDanhSachDanhMuc().Count;
            ViewBag.CustomerCount = Service.LayDanhSachKhachHang().Count;
            ViewBag.VoucherCount = Service.LayDanhSachVoucher().Count;
            ViewBag.ConsultCount = Service.LayDanhSachLienHe().Count;
            ViewBag.ReviewCount = Service.LayDanhGiaSanPham().Count;
            return View();
        }

        [HttpGet]
        public ActionResult XuatExcel(string loai = "sanpham", string maDH = "")
        {
            var deny = GuardGet("Xuất Excel", "XuatDuLieu", "Admin", "Sales", "Warehouse", "Accountant");
            if (deny != null) return deny;
            if (!CanExportType(loai))
            {
                TempData["AdminError"] = "Vai trò \"" + XmlCoreService.LayTenVaiTro(CurrentRole) + "\" không có quyền xuất dữ liệu loại \"" + loai + "\".";
                return RedirectToAction("XuatDuLieu");
            }
            string fileName;
            var bytes = Exporter.BuildExcelFormBytes(loai, maDH, out fileName);
            return File(bytes, "application/vnd.ms-excel; charset=utf-8", fileName);
        }

        [HttpGet]
        public ActionResult XuatXml(string loai = "sanpham", string maDH = "")
        {
            var deny = GuardGet("Xuất XML", "XuatDuLieu", "Admin", "Sales", "Warehouse", "Accountant");
            if (deny != null) return deny;
            if (!CanExportType(loai))
            {
                TempData["AdminError"] = "Vai trò \"" + XmlCoreService.LayTenVaiTro(CurrentRole) + "\" không có quyền xuất dữ liệu loại \"" + loai + "\".";
                return RedirectToAction("XuatDuLieu");
            }
            string fileName;
            var bytes = Exporter.BuildXmlBytes(loai, maDH, out fileName);
            return File(bytes, "application/xml; charset=utf-8", fileName);
        }

        [HttpGet]
        public ActionResult XemXslt(string loai = "sanpham", string maDH = "")
        {
            var deny = GuardGet("Xem bản in XSLT", "XuatDuLieu", "Admin", "Sales", "Warehouse", "Accountant");
            if (deny != null) return deny;
            if (!CanExportType(loai))
            {
                TempData["AdminError"] = "Vai trò \"" + XmlCoreService.LayTenVaiTro(CurrentRole) + "\" không có quyền xem biểu mẫu XSLT loại \"" + loai + "\".";
                return RedirectToAction("XuatDuLieu");
            }
            var html = Exporter.TransformXsltToHtml(loai, maDH);
            return Content(html, "text/html", System.Text.Encoding.UTF8);
        }

        [HttpGet]
        public ActionResult TaiXslt(string loai = "sanpham")
        {
            var deny = GuardGet("Tải mẫu XSLT", "XuatDuLieu", "Admin", "Sales", "Warehouse", "Accountant");
            if (deny != null) return deny;
            if (!CanExportType(loai))
            {
                TempData["AdminError"] = "Vai trò \"" + XmlCoreService.LayTenVaiTro(CurrentRole) + "\" không có quyền tải mẫu XSLT loại \"" + loai + "\".";
                return RedirectToAction("XuatDuLieu");
            }
            string fileName;
            var bytes = Exporter.GetXsltBytes(loai, out fileName);
            return File(bytes, "application/xslt+xml; charset=utf-8", fileName);
        }

        // ==================== ĐỒNG BỘ SQL SERVER & VIEWS (KHÔNG SỬ DỤNG MYSQL) ====================
        [HttpGet]
        public ActionResult SqlXml(string xem = "", bool xemGrid = false)
        {
            var deny = GuardGet("Đồng bộ SQL Server & Views", "SqlXml", "Admin", "Accountant");
            if (deny != null) return deny;

            var selected = !string.IsNullOrWhiteSpace(xem)
                ? xem.Trim().ToLowerInvariant()
                : (xemGrid ? "sanpham" : "hoadon");

            var resultPath = Path.Combine(Server.MapPath("~/App_Data"), "sanpham_export_sql.xml");
            var model = new SqlXmlViewModel
            {
                Message = TempData["SqlXmlMessage"] as string,
                CodeSnippet = Service.LaySqlSangXmlCodeSnippet(),
                ResultFile = System.IO.File.Exists(resultPath) ? "sanpham_export_sql.xml" : "",
                ResultXml = System.IO.File.Exists(resultPath) ? System.IO.File.ReadAllText(resultPath) : "",
                SelectedView = selected,
                SqlObjects = Service.LayDanhSachDoiTuongSql()
            };

            try
            {
                string title;
                model.SqlTable = Service.LayBangSqlTheoTen(selected, out title);
                model.SelectedViewTitle = title;
            }
            catch (Exception ex)
            {
                model.Message = "Không thể kết nối SQL Server (QuanLyNoiThat): " + ex.Message;
            }
            return View(model);
        }

        [HttpGet]
        public ActionResult XemSqlXml()
        {
            var deny = GuardGet("Xem tập tin XML sao lưu từ SQL Server", "SqlXml", "Admin", "Accountant");
            if (deny != null) return deny;

            var resultPath = Path.Combine(Server.MapPath("~/App_Data"), "sanpham_export_sql.xml");
            if (!System.IO.File.Exists(resultPath)) return HttpNotFound();
            return Content(System.IO.File.ReadAllText(resultPath), "application/xml", System.Text.Encoding.UTF8);
        }

        public ActionResult DongBoXmlSangSql()
        {
            var deny = GuardPost("Đồng bộ dữ liệu lên SQL Server", "Admin");
            if (deny != null) return deny;

            try { TempData["SqlXmlMessage"] = Service.DongBoXmlSangSql(); }
            catch (Exception ex) { TempData["SqlXmlMessage"] = "Lỗi đồng bộ sang SQL Server: " + ex.Message; }
            return RedirectToAction("SqlXml", new { xem = "hoadon" });
        }

        public ActionResult XuatSqlSangXml()
        {
            var deny = GuardPost("Sao lưu SQL Server sang XML", "Admin");
            if (deny != null) return deny;

            try { TempData["SqlXmlMessage"] = Service.XuatSqlSangXml(); }
            catch (Exception ex) { TempData["SqlXmlMessage"] = "Lỗi xuất từ SQL Server: " + ex.Message; }
            return RedirectToAction("SqlXml", new { xem = "sanpham" });
        }
    }
}
