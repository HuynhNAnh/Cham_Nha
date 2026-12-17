using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using ChamNha.Services;

namespace ChamNha.Controllers
{
    public class WishlistController : Controller
    {
        private XmlCoreService Service { get { return new XmlCoreService(Server.MapPath("~/")); } }
        private List<string> Wishlist
        {
            get { return Session["Wishlist"] as List<string> ?? new List<string>(); }
            set { Session["Wishlist"] = value; }
        }

        public ActionResult Index()
        {
            var ids = Wishlist;
            var products = Service.LayDanhSachSanPham().Where(x => ids.Contains(x.MaSP)).ToList();
            return View(products);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Toggle(string maSP, string returnUrl = null)
        {
            var product = Service.LaySanPham(maSP);
            if (product != null)
            {
                var list = Wishlist;
                if (list.Contains(maSP)) list.Remove(maSP); else list.Add(maSP);
                Wishlist = list;
            }
            return Redirect(string.IsNullOrEmpty(returnUrl) ? Url.Action("Index") : returnUrl);
        }
    }
}
