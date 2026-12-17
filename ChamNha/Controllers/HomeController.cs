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
    public class HomeController : Controller
    {
        private XmlCoreService Service { get { return new XmlCoreService(Server.MapPath("~/")); } }

        public ActionResult Index(string danhMuc = "All", string q = "", bool chiConHang = false, decimal? giaTu = null, decimal? giaDen = null, string sapXep = "", int page = 1)
        {
            ViewBag.DanhMuc = danhMuc;
            ViewBag.Query = q;
            ViewBag.ChiConHang = chiConHang;
            ViewBag.GiaTu = giaTu;
            ViewBag.GiaDen = giaDen;
            ViewBag.SapXep = sapXep;
            ViewBag.DanhMucs = Service.LayDanhSachDanhMuc();
            ViewBag.CategoryShowcase = Service.LayThongKeDanhMuc();

            var products = Service.LayDanhSachSanPham(q, danhMuc, chiConHang, giaTu, giaDen, sapXep);
            const int pageSize = 9;
            var totalPages = Math.Max(1, (int)Math.Ceiling(products.Count / (double)pageSize));
            page = Math.Max(1, Math.Min(page, totalPages));
            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalCount = products.Count;
            return View(products.Skip((page - 1) * pageSize).Take(pageSize).ToList());
        }

        [HttpGet]
        public ActionResult ChiTiet(string id = null, string maSP = null)
        {
            var code = !string.IsNullOrWhiteSpace(maSP) ? maSP : id;
            var product = Service.LaySanPham(code);
            if (product == null) return RedirectToAction("Index");

            var related = Service.LayDanhSachSanPham("", product.DanhMuc)
                .Where(x => !string.Equals(x.MaSP, product.MaSP, StringComparison.OrdinalIgnoreCase))
                .Take(4).ToList();
            if (related.Count < 4)
            {
                var extra = Service.LayDanhSachSanPham()
                    .Where(x => x.MaSP != product.MaSP && !related.Any(r => r.MaSP == x.MaSP))
                    .Take(4 - related.Count);
                related.AddRange(extra);
            }

            var wishlist = Session["Wishlist"] as List<string> ?? new List<string>();
            var reviews = Service.LayDanhGiaSanPham(product.MaSP);
            var avgRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.SoSao), 1) : 0;
            ViewBag.DanhMuc = product.DanhMuc;
            return View(new ProductDetailViewModel
            {
                Product = product,
                RelatedProducts = related,
                Reviews = reviews,
                AverageRating = avgRating,
                IsWishlisted = wishlist.Contains(product.MaSP)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemDanhGia(string maSP, string tenKhachHang, int soSao = 5, string noiDung = "")
        {
            var name = !string.IsNullOrWhiteSpace(Session["UserName"] as string)
                ? (Session["UserName"] as string)
                : tenKhachHang;
            if (string.IsNullOrWhiteSpace(noiDung))
            {
                TempData["Msg"] = "Vui lòng nhập nội dung nhận xét trước khi gửi đánh giá.";
            }
            else
            {
                Service.ThemDanhGia(maSP, name, soSao, noiDung);
                TempData["Msg"] = "Cảm ơn bạn đã gửi đánh giá sản phẩm!";
            }
            return RedirectToAction("ChiTiet", new { maSP = maSP });
        }

        [HttpGet]
        public ActionResult LiveSearch(string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return Content("");
            var products = Service.LayDanhSachSanPham(q).Take(8).ToList();
            if (!products.Any()) return Content("<div class=\"live-empty\">Không tìm thấy sản phẩm phù hợp</div>");

            var html = string.Join("", products.Select(x =>
                "<a class=\"live-item\" href=\"" + Url.Action("ChiTiet", "Home", new { maSP = x.MaSP }) + "\">" +
                "<img class=\"live-thumb\" src=\"" + Url.Action("HinhAnh", "Home", new { tenFile = x.HinhAnh }) + "\" alt=\"" + Server.HtmlEncode(x.TenSP) + "\" />" +
                "<span class=\"live-meta\"><b>" + Server.HtmlEncode(x.TenSP) + "</b><small>" + Server.HtmlEncode(x.DanhMuc + " · " + x.ChatLieu) + "</small></span>" +
                "<strong class=\"live-price\">" + x.GiaBan.ToString("N0") + " ₫</strong></a>"));
            return Content(html, "text/html");
        }

        [HttpGet]
        public ActionResult HinhAnh(string tenFile)
        {
            var fileName = Path.GetFileName(tenFile ?? string.Empty);
            if (string.IsNullOrWhiteSpace(fileName)) return HttpNotFound();

            var imagePath = Server.MapPath("~/App_Data/images/" + fileName);
            if (!System.IO.File.Exists(imagePath)) return HttpNotFound();

            return File(imagePath, MimeMapping.GetMimeMapping(fileName));
        }

        [HttpPost]
        public ActionResult DatHang(string maSP, int soLuong = 1)
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH)) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("ChiTiet", "Home", new { maSP = maSP }) });
            Service.DatHangMoi(maKH, maSP, soLuong);
            TempData["Msg"] = "Đặt hàng thành công! Đơn hàng đã được lưu vào hệ thống.";
            return RedirectToAction("LichSuDonHang");
        }

        public ActionResult TaiKhoan()
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH)) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("TaiKhoan", "Home") });
            var customer = Service.LayKhachHang(maKH);
            if (customer == null) return RedirectToAction("Logout", "Account");
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TaiKhoan(CapNhatKhachHangViewModel model)
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH)) return RedirectToAction("Login", "Account");

            if (!Service.CapNhatKhachHang(maKH, model))
            {
                ViewBag.Error = "Thông tin không hợp lệ hoặc email đã được sử dụng.";
                return View(Service.LayKhachHang(maKH));
            }

            Session["UserName"] = model.HoTen.Trim();
            TempData["Msg"] = "Thông tin tài khoản đã được cập nhật.";
            return RedirectToAction("TaiKhoan");
        }

        public ActionResult LichSuDonHang()
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH)) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("LichSuDonHang", "Home") });
            var orders = Service.LayDanhSachDonHangTongHop("", maKH);
            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHang(string maDH)
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH)) return RedirectToAction("Login", "Account");

            TempData["Msg"] = Service.HuyDonHangCuaKhach(maDH, maKH)
                ? "Đã hủy đơn hàng " + maDH + " và hoàn lại tồn kho sản phẩm."
                : "Chỉ có thể hủy đơn hàng đang ở trạng thái Chờ duyệt.";
            return RedirectToAction("LichSuDonHang");
        }

        public ActionResult About() { return View(); }
        [HttpGet]
        public ActionResult Contact() { return View(); }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Contact(LienHeTuVan model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.HoTen) || string.IsNullOrWhiteSpace(model.SoDienThoai))
            {
                ViewBag.ContactError = "Vui lòng nhập đầy đủ họ tên và số điện thoại liên hệ.";
                return View();
            }
            Service.ThemLienHe(model);
            TempData["ContactMsg"] = "Cảm ơn " + model.HoTen.Trim() + "! Yêu cầu tư vấn của bạn đã được ghi nhận, chuyên viên Chạm Nhà sẽ liên hệ trong 30 phút.";
            return RedirectToAction("Contact");
        }
    }
}
