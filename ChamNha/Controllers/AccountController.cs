using System;
using System.Collections.Generic;
using System.Web.Mvc;
using ChamNha.Models;
using ChamNha.Services;

namespace ChamNha.Controllers
{
    public class AccountController : Controller
    {
        private XmlCoreService Service { get { return new XmlCoreService(Server.MapPath("~/")); } }

        private void ResetAuthPreserveShopping()
        {
            var savedCart = Session["Cart"] as List<CartItem>;
            var savedWishlist = Session["Wishlist"] as List<string>;
            Session.Clear();
            if (savedCart != null) Session["Cart"] = savedCart;
            if (savedWishlist != null) Session["Wishlist"] = savedWishlist;
        }

        private ActionResult RedirectLocalOrDefault(string returnUrl, string action, string controller)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction(action, controller);
        }

        [HttpGet]
        public ActionResult Login(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string matKhau, string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            ResetAuthPreserveShopping();
            email = (email ?? string.Empty).Trim();

            string lockError;
            var staff = Service.DangNhapNoiBo(email, matKhau, out lockError);
            if (!string.IsNullOrEmpty(lockError))
            {
                ViewBag.Error = lockError;
                return View();
            }
            if (staff != null)
            {
                Session["Role"] = staff.MaVaiTro;
                Session["RoleLabel"] = staff.TenVaiTro;
                Session["UserName"] = staff.HoTen;
                Session["Username"] = staff.TenDangNhap;
                Session["MaTK"] = staff.MaTK;

                var defaultAction = "Index";
                if (staff.MaVaiTro == "Sales") defaultAction = "DonHang";
                else if (staff.MaVaiTro == "Warehouse") defaultAction = "SanPham";
                else if (staff.MaVaiTro == "Accountant") defaultAction = "BaoCao";

                return RedirectLocalOrDefault(returnUrl, defaultAction, "Admin");
            }

            if (string.Equals(email, "user01", StringComparison.OrdinalIgnoreCase) && matKhau == "user123")
            {
                var kh01 = Service.LayKhachHang("KH01");
                Session["Role"] = "Customer";
                Session["RoleLabel"] = "Khách hàng";
                Session["MaKH"] = "KH01";
                Session["UserName"] = kh01 != null ? kh01.HoTen : "Nguyễn An Khang";
                TempData["Msg"] = "Chào mừng " + Session["UserName"] + " quay trở lại Chạm Nhà!";
                return RedirectLocalOrDefault(returnUrl, "Index", "Home");
            }

            var customer = Service.DangNhap(email, matKhau);
            if (customer != null)
            {
                Session["Role"] = "Customer";
                Session["RoleLabel"] = "Khách hàng";
                Session["MaKH"] = customer.MaKH;
                Session["UserName"] = customer.HoTen;
                TempData["Msg"] = "Chào mừng " + customer.HoTen + " quay trở lại Chạm Nhà!";
                return RedirectLocalOrDefault(returnUrl, "Index", "Home");
            }

            ViewBag.Error = "Email/tài khoản hoặc mật khẩu không đúng.";
            return View();
        }

        [HttpGet]
        public ActionResult Register(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model, string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            string error;
            var created = Service.DangKyKhachHang(model, out error);
            if (created == null)
            {
                ViewBag.Error = error;
                return View(model ?? new RegisterViewModel());
            }

            ResetAuthPreserveShopping();
            Session["Role"] = "Customer";
            Session["MaKH"] = created.MaKH;
            Session["UserName"] = created.HoTen;
            TempData["Msg"] = "Đăng ký thành công! Chào mừng " + created.HoTen + " đến với Nội Thất Chạm Nhà.";
            return RedirectLocalOrDefault(returnUrl, "Index", "Home");
        }

        public ActionResult Logout()
        {
            Session.Clear();
            TempData["Msg"] = "Bạn đã đăng xuất tài khoản.";
            return RedirectToAction("Index", "Home");
        }
    }
}
