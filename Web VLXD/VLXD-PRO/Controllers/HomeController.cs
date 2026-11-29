using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers
{
    public class HomeController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Home
        public ActionResult Index()
        {
            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var viewModel = CacheService.GetOrAdd(CacheService.PrefixHome + "index_vm", () =>
            {
                var vm = new HomeViewModel();

                // 1. Categories (detached plain objects, AsNoTracking)
                vm.Categories = db.DanhMucs
                    .AsNoTracking()
                    .Where(c => c.TrangThai)
                    .Select(c => new
                    {
                        c.MaDanhMuc,
                        c.TenDanhMuc,
                        c.MoTa,
                        c.HinhAnh,
                        c.TrangThai
                    })
                    .ToList()
                    .Select(c => new DanhMuc
                    {
                        MaDanhMuc = c.MaDanhMuc,
                        TenDanhMuc = c.TenDanhMuc,
                        MoTa = c.MoTa,
                        HinhAnh = c.HinhAnh,
                        TrangThai = c.TrangThai
                    })
                    .ToList();

                // 2. Fetch active products eagerly (no N+1 lazy loading)
                var activeProducts = db.SanPhams
                    .AsNoTracking()
                    .Include(p => p.DanhMuc)
                    .Include(p => p.GiaBans)
                    .Include(p => p.SanPham_KhuyenMais.Select(spkm => spkm.KhuyenMai.ChienDich))
                    .Include(p => p.DanhGias)
                    .Where(p => p.TrangThai)
                    .ToList();

                var now = DateTime.Now;
                var productViewModels = new List<ProductItemViewModel>(activeProducts.Count);

                foreach (var p in activeProducts)
                {
                    var activePriceObj = p.GiaBans
                        .Where(g => g.TrangThai && g.TuNgay <= now && (g.DenNgay == null || g.DenNgay >= now))
                        .OrderByDescending(g => g.TuNgay)
                        .FirstOrDefault();

                    decimal originalPrice = activePriceObj != null ? activePriceObj.Gia : 0;
                    decimal promoPrice = originalPrice;
                    int discountPercent = 0;
                    string promoName = null;

                    var pricing = PromotionHelper.CalculateItemPrice(p, originalPrice, 1);
                    if (pricing.IsDiscounted && pricing.AppliedPromotion != null)
                    {
                        var activePromoObj = pricing.AppliedPromotion;
                        promoName = activePromoObj.TenKhuyenMai;
                        promoPrice = pricing.FinalPrice;
                        discountPercent = activePromoObj.PhanTramGiam > 0
                            ? activePromoObj.PhanTramGiam
                            : (originalPrice > 0 ? (int)Math.Round((originalPrice - promoPrice) * 100 / originalPrice) : 0);
                    }

                    var reviews = p.DanhGias.Where(d => d.TrangThai).ToList();
                    double avgStar = reviews.Any() ? reviews.Average(d => d.SoSao) : 5.0;

                    productViewModels.Add(new ProductItemViewModel
                    {
                        MaSanPham = p.MaSanPham,
                        TenSanPham = p.TenSanPham,
                        DonViTinh = p.DonViTinh,
                        TenDanhMuc = p.DanhMuc != null ? p.DanhMuc.TenDanhMuc : "",
                        HinhAnh = p.HinhAnh,
                        SoLuongTon = p.SoLuongTon,
                        GiaGoc = originalPrice,
                        GiaKhuyenMai = promoPrice,
                        PhanTramGiam = discountPercent,
                        TenKhuyenMai = promoName,
                        SoSaoTrungBinh = avgStar,
                        SoLuotDanhGia = reviews.Count
                    });
                }

                vm.PromotionalProducts = productViewModels
                    .Where(p => p.CoKhuyenMai)
                    .OrderByDescending(p => p.PhanTramGiam)
                    .Take(8)
                    .ToList();

                vm.BestSellers = productViewModels
                    .OrderByDescending(p => p.SoLuotDanhGia)
                    .ThenByDescending(p => p.SoLuongTon)
                    .Take(8)
                    .ToList();

                vm.FeaturedProducts = productViewModels
                    .Take(12)
                    .ToList();

                return vm;
            }, TimeSpan.FromSeconds(90));

            return View(viewModel);
        }

        // GET: Home/Health (Availability & readiness probe for load balancer / uptime monitor)
        [AllowAnonymous]
        public ActionResult Health()
        {
            var sw = Stopwatch.StartNew();
            try
            {
                db.Database.SqlQuery<int>("SELECT 1").FirstOrDefault();
                sw.Stop();
                return Json(new
                {
                    status = "Healthy",
                    database = "Connected",
                    responseMs = sw.ElapsedMilliseconds,
                    timestamp = DateTime.UtcNow.ToString("o")
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                sw.Stop();
                Response.StatusCode = 503;
                return Json(new
                {
                    status = "Unhealthy",
                    database = "Error",
                    error = ex.Message,
                    responseMs = sw.ElapsedMilliseconds,
                    timestamp = DateTime.UtcNow.ToString("o")
                }, JsonRequestBehavior.AllowGet);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
