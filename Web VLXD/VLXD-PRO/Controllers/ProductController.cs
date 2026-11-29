using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers
{
    public class ProductController : Controller
    {
        private VLXDContext db = new VLXDContext();

        private class CachedCatalogRow
        {
            public int MaDanhMuc { get; set; }
            public string SearchBlob { get; set; }
            public ProductItemViewModel Item { get; set; }
        }

        // GET: Product
        public ActionResult Index(int? categoryId, string search, decimal? minPrice, decimal? maxPrice, bool? inStock, bool? onSale, string sort = "moi-nhat", int page = 1)
        {
            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var categories = CacheService.GetOrAdd(CacheService.PrefixCategories + "active_poco", () =>
            {
                return db.DanhMucs
                    .AsNoTracking()
                    .Where(c => c.TrangThai)
                    .OrderBy(c => c.MaDanhMuc)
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
            }, TimeSpan.FromSeconds(120));

            var viewModel = new ProductListViewModel
            {
                CategoryId = categoryId,
                Search = search,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                InStock = inStock ?? false,
                OnSale = onSale ?? false,
                Sort = sort,
                CurrentPage = page,
                PageSize = 12,
                Categories = categories
            };

            if (categoryId.HasValue)
            {
                var cat = categories.FirstOrDefault(c => c.MaDanhMuc == categoryId.Value);
                if (cat != null)
                {
                    viewModel.SelectedCategoryName = cat.TenDanhMuc;
                }
            }

            var catalogRows = CacheService.GetOrAdd(CacheService.PrefixProducts + "catalog_rows", () =>
            {
                var now = DateTime.Now;
                var products = db.SanPhams
                    .AsNoTracking()
                    .Include(p => p.DanhMuc)
                    .Include(p => p.GiaBans)
                    .Include(p => p.SanPham_KhuyenMais.Select(spkm => spkm.KhuyenMai.ChienDich))
                    .Include(p => p.DanhGias)
                    .Where(p => p.TrangThai)
                    .ToList();

                var rows = new List<CachedCatalogRow>(products.Count);
                foreach (var p in products)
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

                    rows.Add(new CachedCatalogRow
                    {
                        MaDanhMuc = p.MaDanhMuc,
                        SearchBlob = ((p.TenSanPham ?? "") + " " + (p.MoTa ?? "")).ToLowerInvariant(),
                        Item = new ProductItemViewModel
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
                        }
                    });
                }
                return rows;
            }, TimeSpan.FromSeconds(60));

            IEnumerable<CachedCatalogRow> filtered = catalogRows;

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                filtered = filtered.Where(r => r.MaDanhMuc == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim().ToLowerInvariant();
                filtered = filtered.Where(r => r.SearchBlob.Contains(kw));
            }

            if (inStock.HasValue && inStock.Value)
            {
                filtered = filtered.Where(r => r.Item.SoLuongTon > 0);
            }

            if (minPrice.HasValue)
            {
                filtered = filtered.Where(r => r.Item.GiaKhuyenMai >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                filtered = filtered.Where(r => r.Item.GiaKhuyenMai <= maxPrice.Value);
            }

            if (onSale.HasValue && onSale.Value)
            {
                filtered = filtered.Where(r => r.Item.CoKhuyenMai);
            }

            var productViewModels = filtered.Select(r => r.Item).ToList();

            switch (sort)
            {
                case "gia-asc":
                    productViewModels = productViewModels.OrderBy(p => p.GiaKhuyenMai).ToList();
                    break;
                case "gia-desc":
                    productViewModels = productViewModels.OrderByDescending(p => p.GiaKhuyenMai).ToList();
                    break;
                case "ten-az":
                    productViewModels = productViewModels.OrderBy(p => p.TenSanPham).ToList();
                    break;
                case "moi-nhat":
                default:
                    productViewModels = productViewModels.OrderByDescending(p => p.MaSanPham).ToList();
                    break;
            }

            viewModel.TotalProducts = productViewModels.Count;
            viewModel.TotalPages = (int)Math.Ceiling((double)viewModel.TotalProducts / viewModel.PageSize);
            if (viewModel.TotalPages < 1) viewModel.TotalPages = 1;
            if (viewModel.CurrentPage > viewModel.TotalPages) viewModel.CurrentPage = viewModel.TotalPages;

            viewModel.Products = productViewModels
                .Skip((viewModel.CurrentPage - 1) * viewModel.PageSize)
                .Take(viewModel.PageSize)
                .ToList();

            return View(viewModel);
        }

        // GET: Product/Detail/5
        public ActionResult Detail(int id)
        {
            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var p = db.SanPhams
                .AsNoTracking()
                .Include(sp => sp.DanhMuc)
                .Include(sp => sp.GiaBans)
                .Include(sp => sp.DanhGias.Select(d => d.KhachHang))
                .Include(sp => sp.BienTheSanPhams)
                .FirstOrDefault(sp => sp.MaSanPham == id && sp.TrangThai);

            if (p == null)
            {
                return HttpNotFound();
            }

            var now = DateTime.Now;

            // Active Price
            var activePriceObj = p.GiaBans
                .Where(g => g.TrangThai && g.TuNgay <= now && (g.DenNgay == null || g.DenNgay >= now))
                .OrderByDescending(g => g.TuNgay)
                .FirstOrDefault();

            decimal originalPrice = activePriceObj != null ? activePriceObj.Gia : 0;
            decimal promoPrice = originalPrice;
            int discountPercent = 0;
            string promoName = null;

            // Active Promotions
            var allActivePromos = PromotionHelper.GetActivePromotions(db, p.MaSanPham);
            var qtyPromoObj = allActivePromos.FirstOrDefault(km => km.IsQuantityDiscount || km.SoLuongToiThieu > 1);
            var standardPromoObj = allActivePromos.FirstOrDefault(km => !km.IsQuantityDiscount && km.SoLuongToiThieu <= 1);
            var activePromoObj = standardPromoObj ?? allActivePromos.OrderByDescending(km => km.PhanTramGiam).FirstOrDefault();

            if (activePromoObj != null && (!activePromoObj.IsQuantityDiscount && activePromoObj.SoLuongToiThieu <= 1))
            {
                promoName = activePromoObj.TenKhuyenMai;
                if (activePromoObj.PhanTramGiam > 0)
                {
                    discountPercent = activePromoObj.PhanTramGiam;
                    promoPrice = originalPrice * (100 - discountPercent) / 100;
                }
                else if (activePromoObj.SoTienGiam > 0)
                {
                    promoPrice = Math.Max(0, originalPrice - activePromoObj.SoTienGiam);
                    if (originalPrice > 0)
                    {
                        discountPercent = (int)Math.Round((originalPrice - promoPrice) * 100 / originalPrice);
                    }
                }
            }

            // 1. Customer Review Eligibility Check (Multi-account tab supported)
            var currentKh = TabSessionManager.GetCurrentKhachHang(HttpContext);
            bool canReview = false;
            string reviewEligibilityMessage = "Vui lòng đăng nhập tài khoản khách hàng để viết đánh giá.";
            DateTime? customerPurchasedDate = null;

            if (currentKh != null)
            {
                var deliveredOrder = db.DonHangs
                    .AsNoTracking()
                    .Where(dh => dh.MaKhachHang == currentKh.MaKhachHang && dh.TrangThai == "Đã giao" && dh.ChiTietDonHangs.Any(ct => ct.MaSanPham == id))
                    .OrderByDescending(dh => dh.NgayDat)
                    .Select(dh => new { dh.NgayDat })
                    .FirstOrDefault();

                if (deliveredOrder != null)
                {
                    canReview = true;
                    reviewEligibilityMessage = "";
                    customerPurchasedDate = deliveredOrder.NgayDat;
                }
                else
                {
                    bool hasPendingOrder = db.DonHangs.AsNoTracking().Any(dh => dh.MaKhachHang == currentKh.MaKhachHang && dh.TrangThai != "Đã hủy" && dh.ChiTietDonHangs.Any(ct => ct.MaSanPham == id));
                    if (hasPendingOrder)
                    {
                        reviewEligibilityMessage = "Đơn hàng của bạn đang được điều phối vận chuyển. Bạn có thể gửi đánh giá sau khi đơn hàng được giao thành công.";
                    }
                    else
                    {
                        reviewEligibilityMessage = "Chỉ những khách hàng đã mua và nhận thành công sản phẩm này tại VLXD-PRO mới có thể gửi đánh giá.";
                    }
                }
            }

            // 2. Reviews with Purchase Verification Badges (single batch lookup instead of N+1)
            var rawReviews = p.DanhGias
                .Where(d => d.TrangThai)
                .OrderByDescending(d => d.NgayDanhGia)
                .Select(d => new
                {
                    d.MaDanhGia,
                    TenKhachHang = d.KhachHang != null ? d.KhachHang.HoTen : "Khách hàng",
                    d.SoSao,
                    d.NoiDung,
                    d.NgayDanhGia,
                    d.MaKhachHang
                })
                .ToList();

            var purchaseDatesByCustomer = db.ChiTietDonHangs
                .AsNoTracking()
                .Where(ct => ct.MaSanPham == id && ct.DonHang.TrangThai == "Đã giao")
                .Select(ct => new { ct.DonHang.MaKhachHang, ct.DonHang.NgayDat })
                .ToList()
                .GroupBy(x => x.MaKhachHang)
                .ToDictionary(g => g.Key, g => g.Min(x => x.NgayDat));

            var reviewsList = rawReviews.Select(d =>
            {
                DateTime purchaseDate;
                bool foundDate = purchaseDatesByCustomer.TryGetValue(d.MaKhachHang, out purchaseDate);

                return new ReviewItemViewModel
                {
                    MaDanhGia = d.MaDanhGia,
                    TenKhachHang = d.TenKhachHang,
                    SoSao = d.SoSao,
                    NoiDung = d.NoiDung,
                    NgayDanhGia = d.NgayDanhGia,
                    DaMuaHang = true,
                    NgayMuaHang = foundDate ? purchaseDate : d.NgayDanhGia.AddDays(-3)
                };
            }).ToList();

            double avgStar = reviewsList.Any() ? reviewsList.Average(r => r.SoSao) : 5.0;

            // 3. Price History
            var priceHistory = p.GiaBans.OrderByDescending(g => g.TuNgay).ToList();

            // 4. Flexible Retail Unit Conversions
            var unitConversions = db.QuyDoiDonVis
                .AsNoTracking()
                .Where(q => q.MaSanPham == id && q.TrangThai)
                .OrderBy(q => q.MaQuyDoi)
                .ToList();

            // 5. Related Products
            var relatedList = db.SanPhams
                .AsNoTracking()
                .Include(sp => sp.DanhMuc)
                .Include(sp => sp.GiaBans)
                .Where(sp => sp.TrangThai && sp.MaDanhMuc == p.MaDanhMuc && sp.MaSanPham != p.MaSanPham)
                .Take(4)
                .ToList()
                .Select(rel => {
                    var relPriceObj = rel.GiaBans
                        .Where(g => g.TrangThai && g.TuNgay <= now && (g.DenNgay == null || g.DenNgay >= now))
                        .OrderByDescending(g => g.TuNgay)
                        .FirstOrDefault();

                    decimal relOrigPrice = relPriceObj != null ? relPriceObj.Gia : 0;
                    decimal relPromoPrice = relOrigPrice;

                    return new ProductItemViewModel
                    {
                        MaSanPham = rel.MaSanPham,
                        TenSanPham = rel.TenSanPham,
                        DonViTinh = rel.DonViTinh,
                        TenDanhMuc = rel.DanhMuc != null ? rel.DanhMuc.TenDanhMuc : "",
                        HinhAnh = rel.HinhAnh,
                        SoLuongTon = rel.SoLuongTon,
                        GiaGoc = relOrigPrice,
                        GiaKhuyenMai = relPromoPrice
                    };
                }).ToList();

            var viewModel = new ProductDetailViewModel
            {
                MaSanPham = p.MaSanPham,
                MaDanhMuc = p.MaDanhMuc,
                TenDanhMuc = p.DanhMuc != null ? p.DanhMuc.TenDanhMuc : "",
                TenSanPham = p.TenSanPham,
                DonViTinh = p.DonViTinh,
                MoTa = p.MoTa,
                HinhAnh = p.HinhAnh,
                SoLuongTon = p.SoLuongTon,
                NgayTao = p.NgayTao,
                ChoPhepBanLe = p.ChoPhepBanLe,
                ApDungGioiHan = p.ApDungGioiHan,
                SoLuongToiThieu = p.SoLuongToiThieu,
                SoLuongToiDa = p.SoLuongToiDa,
                GiaGoc = originalPrice,
                GiaKhuyenMai = promoPrice,
                PhanTramGiam = discountPercent,
                TenKhuyenMai = promoName,
                LichSuGia = priceHistory,
                DanhGias = reviewsList,
                SoSaoTrungBinh = avgStar,
                TongSoDanhGia = reviewsList.Count,
                CanReview = canReview,
                ReviewEligibilityMessage = reviewEligibilityMessage,
                CustomerPurchasedDate = customerPurchasedDate,
                QuyDoiDonVis = unitConversions,
                BienThes = p.BienTheSanPhams.Where(b => b.TrangThai).OrderBy(b => b.MaBienThe).ToList(),
                ActivePromotions = allActivePromos,
                QuantityPromotion = qtyPromoObj,
                SanPhamLienQuan = relatedList
            };

            return View(viewModel);
        }

        // POST: Product/SubmitReview
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitReview(int maSanPham, int soSao, string noiDung)
        {
            var p = db.SanPhams.Find(maSanPham);
            if (p == null)
            {
                return HttpNotFound();
            }

            if (soSao < 1 || soSao > 5)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn số sao đánh giá từ 1 đến 5 sao.";
                return RedirectToAction("Detail", new { id = maSanPham });
            }

            if (string.IsNullOrWhiteSpace(noiDung))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập nội dung nhận xét đánh giá.";
                return RedirectToAction("Detail", new { id = maSanPham });
            }

            var currentKh = TabSessionManager.GetCurrentKhachHang(HttpContext);
            if (currentKh == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập tài khoản khách hàng để gửi đánh giá.";
                return RedirectToAction("Detail", new { id = maSanPham });
            }

            // Strict Purchase Verification: must have completed delivered order for this product
            bool hasDeliveredPurchase = db.DonHangs.Any(dh => dh.MaKhachHang == currentKh.MaKhachHang
                && dh.TrangThai == "Đã giao"
                && dh.ChiTietDonHangs.Any(ct => ct.MaSanPham == maSanPham));

            if (!hasDeliveredPurchase)
            {
                TempData["ErrorMessage"] = "Bạn chưa mua sản phẩm này hoặc đơn hàng chưa hoàn tất giao hàng. Chỉ khách hàng đã nhận hàng mới có thể đánh giá.";
                return RedirectToAction("Detail", new { id = maSanPham });
            }

            // Check if already reviewed
            var existingReview = db.DanhGias.FirstOrDefault(d => d.MaKhachHang == currentKh.MaKhachHang && d.MaSanPham == maSanPham);
            if (existingReview != null)
            {
                existingReview.SoSao = soSao;
                existingReview.NoiDung = noiDung.Trim();
                existingReview.NgayDanhGia = DateTime.Now;
                db.SaveChanges();
                CacheService.InvalidateCatalogCaches();
                TempData["SuccessMessage"] = "Đã cập nhật đánh giá của bạn cho sản phẩm!";
                return RedirectToAction("Detail", new { id = maSanPham });
            }

            var danhGia = new DanhGia
            {
                MaSanPham = maSanPham,
                MaKhachHang = currentKh.MaKhachHang,
                SoSao = soSao,
                NoiDung = noiDung.Trim(),
                NgayDanhGia = DateTime.Now,
                TrangThai = true
            };

            db.DanhGias.Add(danhGia);
            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();

            TempData["SuccessMessage"] = "Cảm ơn bạn đã gửi đánh giá chất lượng sản phẩm!";
            return RedirectToAction("Detail", new { id = maSanPham });
        }

        // GET: Product/Promotions
        public ActionResult Promotions()
        {
            return RedirectToAction("Index", new { onSale = true });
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
