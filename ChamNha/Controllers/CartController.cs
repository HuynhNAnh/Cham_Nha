using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using ChamNha.Models;
using ChamNha.Services;

namespace ChamNha.Controllers
{
    public class CartController : Controller
    {
        private const decimal FreeShippingThreshold = 10000000m;
        private const decimal StandardShippingFee = 250000m;

        private XmlCoreService Service { get { return new XmlCoreService(Server.MapPath("~/")); } }
        private List<CartItem> Cart
        {
            get { return Session["Cart"] as List<CartItem> ?? new List<CartItem>(); }
            set { Session["Cart"] = value; }
        }

        private List<CartLineViewModel> BuildCartLines()
        {
            return Cart.Select(item => new CartLineViewModel
            {
                Product = Service.LaySanPham(item.MaSP),
                Quantity = item.SoLuong
            }).Where(x => x.Product != null).ToList();
        }

        private decimal CalcShippingFee(decimal subTotal)
        {
            return subTotal <= 0 || subTotal >= FreeShippingThreshold ? 0m : StandardShippingFee;
        }

        public ActionResult Index()
        {
            var lines = BuildCartLines();
            var total = lines.Sum(x => x.Total);
            var voucherCode = Session["VoucherCode"] as string ?? "";
            string vMsg;
            var discount = string.IsNullOrWhiteSpace(voucherCode) ? 0m : Service.TinhGiamGiaVoucher(voucherCode, total, out vMsg);
            if (discount == 0m && !string.IsNullOrWhiteSpace(voucherCode)) voucherCode = "";

            ViewBag.CartTotal = total;
            ViewBag.ShippingFee = CalcShippingFee(total);
            ViewBag.FreeShippingThreshold = FreeShippingThreshold;
            ViewBag.VoucherCode = voucherCode;
            ViewBag.Discount = discount;
            ViewBag.AvailableVouchers = Service.LayDanhSachVoucher().Where(v => v.TrangThai == "Hoạt động" && v.SoLuotConLai > 0).ToList();
            return View(lines);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApplyVoucher(string maVoucher, string returnUrl = null)
        {
            var lines = BuildCartLines();
            var total = lines.Sum(x => x.Total);
            string msg;
            var discount = Service.TinhGiamGiaVoucher(maVoucher, total, out msg);
            if (discount > 0m)
            {
                Session["VoucherCode"] = (maVoucher ?? "").Trim().ToUpperInvariant();
                TempData["Msg"] = msg;
            }
            else
            {
                Session["VoucherCode"] = null;
                TempData["CartError"] = msg ?? "Mã ưu đãi không hợp lệ.";
            }
            return Redirect(!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveVoucher(string returnUrl = null)
        {
            Session["VoucherCode"] = null;
            TempData["Msg"] = "Đã gỡ mã ưu đãi khỏi đơn hàng.";
            return Redirect(!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(string maSP, int soLuong = 1, string returnUrl = null)
        {
            var product = Service.LaySanPham(maSP);
            if (product == null || product.SoLuongTon < 1) return RedirectToAction("Index", "Home");
            var cart = Cart;
            var item = cart.FirstOrDefault(x => x.MaSP == maSP);
            if (item == null) cart.Add(new CartItem { MaSP = maSP, SoLuong = 0 });
            item = cart.First(x => x.MaSP == maSP);
            item.SoLuong = Math.Min(product.SoLuongTon, item.SoLuong + Math.Max(1, soLuong));
            Cart = cart;
            TempData["Msg"] = "Đã thêm \"" + product.TenSP + "\" vào giỏ hàng.";
            return Redirect(string.IsNullOrEmpty(returnUrl) ? Url.Action("Index") : returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult BuyNow(string maSP, int soLuong = 1)
        {
            var product = Service.LaySanPham(maSP);
            if (product == null || product.SoLuongTon < 1) return RedirectToAction("Index", "Home");
            var cart = Cart;
            var item = cart.FirstOrDefault(x => x.MaSP == maSP);
            if (item == null) cart.Add(new CartItem { MaSP = maSP, SoLuong = 0 });
            item = cart.First(x => x.MaSP == maSP);
            item.SoLuong = Math.Min(product.SoLuongTon, item.SoLuong + Math.Max(1, soLuong));
            Cart = cart;
            return RedirectToAction("Checkout");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Update(string maSP, int soLuong)
        {
            var cart = Cart;
            var item = cart.FirstOrDefault(x => x.MaSP == maSP);
            var product = Service.LaySanPham(maSP);
            if (item != null)
            {
                if (soLuong <= 0) cart.Remove(item);
                else item.SoLuong = product == null ? soLuong : Math.Min(product.SoLuongTon, soLuong);
            }
            Cart = cart;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Remove(string maSP)
        {
            var cart = Cart;
            cart.RemoveAll(x => x.MaSP == maSP);
            Cart = cart;
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Checkout()
        {
            var lines = BuildCartLines();
            if (lines.Count == 0)
            {
                TempData["CartError"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction("Index");
            }

            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH))
            {
                TempData["Msg"] = "Vui lòng đăng nhập hoặc đăng ký tài khoản để tiến hành đặt hàng.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Cart") });
            }

            var customer = Service.LayKhachHang(maKH);
            var subTotal = lines.Sum(x => x.Total);
            var voucherCode = Session["VoucherCode"] as string ?? "";
            string vMsg;
            var discount = string.IsNullOrWhiteSpace(voucherCode) ? 0m : Service.TinhGiamGiaVoucher(voucherCode, subTotal, out vMsg);
            if (discount == 0m) voucherCode = "";

            ViewBag.AvailableVouchers = Service.LayDanhSachVoucher().Where(v => v.TrangThai == "Hoạt động" && v.SoLuotConLai > 0).ToList();
            return View(new CheckoutViewModel
            {
                NguoiNhan = customer != null ? customer.HoTen : (Session["UserName"] as string ?? ""),
                Email = customer != null ? customer.Email : "",
                SoDienThoai = customer != null ? customer.SoDienThoai : "",
                DiaChiGiaoHang = customer != null ? customer.DiaChi : "",
                PhuongThucThanhToan = "Thanh toán khi nhận hàng (COD)",
                MaVoucher = voucherCode,
                GiamGia = discount,
                Items = lines,
                SubTotal = subTotal,
                ShippingFee = CalcShippingFee(subTotal)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH))
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Cart") });

            var lines = BuildCartLines();
            if (lines.Count == 0)
            {
                TempData["CartError"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Index");
            }

            var subTotal = lines.Sum(x => x.Total);
            model = model ?? new CheckoutViewModel();
            var voucherCode = !string.IsNullOrWhiteSpace(model.MaVoucher) ? model.MaVoucher : (Session["VoucherCode"] as string ?? "");
            string vMsg;
            var discount = string.IsNullOrWhiteSpace(voucherCode) ? 0m : Service.TinhGiamGiaVoucher(voucherCode, subTotal, out vMsg);

            model.MaVoucher = discount > 0m ? voucherCode.Trim().ToUpperInvariant() : "";
            model.GiamGia = discount;
            model.Items = lines;
            model.SubTotal = subTotal;
            model.ShippingFee = CalcShippingFee(subTotal);

            if (string.IsNullOrWhiteSpace(model.NguoiNhan) ||
                string.IsNullOrWhiteSpace(model.SoDienThoai) ||
                string.IsNullOrWhiteSpace(model.DiaChiGiaoHang))
            {
                ViewBag.CheckoutError = "Vui lòng điền đầy đủ họ tên người nhận, số điện thoại và địa chỉ giao hàng.";
                ViewBag.AvailableVouchers = Service.LayDanhSachVoucher().Where(v => v.TrangThai == "Hoạt động" && v.SoLuotConLai > 0).ToList();
                return View(model);
            }

            var orderId = Service.DatNhieuHang(maKH, Cart, model);
            if (orderId == null)
            {
                TempData["CartError"] = "Một số sản phẩm trong giỏ không còn đủ số lượng tồn kho. Vui lòng kiểm tra lại.";
                return RedirectToAction("Index");
            }

            Session["Cart"] = new List<CartItem>();
            Session["VoucherCode"] = null;
            return RedirectToAction("OrderSuccess", new { id = orderId });
        }

        [HttpGet]
        public ActionResult OrderSuccess(string id)
        {
            var maKH = Session["MaKH"] as string;
            if (string.IsNullOrEmpty(maKH)) return RedirectToAction("Index", "Home");
            var order = Service.LayDonHangTheoMa(id);
            if (order == null || !string.Equals(order.MaKH, maKH, StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("LichSuDonHang", "Home");
            return View(order);
        }
    }
}
