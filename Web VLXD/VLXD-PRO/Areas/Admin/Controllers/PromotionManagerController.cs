using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,SALES,EMPLOYEE")]
    public class PromotionManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        private void PopulatePromotionReferenceViewBags()
        {
            ViewBag.SanPhams = db.SanPhams
                .Include(s => s.DanhMuc)
                .Where(s => s.TrangThai)
                .OrderBy(s => s.TenSanPham)
                .ToList();

            ViewBag.DanhMucs = db.DanhMucs
                .Where(d => d.TrangThai)
                .OrderBy(d => d.TenDanhMuc)
                .ToList();

            ViewBag.Campaigns = db.ChienDichKhuyenMais
                .OrderByDescending(c => c.TrangThai)
                .ThenByDescending(c => c.NgayBatDau)
                .ToList();
        }

        private static DateTime NormalizeEndDate(DateTime date)
        {
            return date.TimeOfDay == TimeSpan.Zero
                ? date.Date.AddHours(23).AddMinutes(59).AddSeconds(59)
                : date;
        }

        private int[] ResolveSelectedProducts(int? maDanhMucApDung, int[] selectedProducts)
        {
            var distinct = (selectedProducts ?? new int[0])
                .Where(id => id > 0)
                .Distinct()
                .ToArray();

            if (distinct.Length == 0 && maDanhMucApDung.HasValue && maDanhMucApDung.Value > 0)
            {
                distinct = db.SanPhams
                    .Where(s => s.TrangThai && s.MaDanhMuc == maDanhMucApDung.Value)
                    .Select(s => s.MaSanPham)
                    .ToArray();
            }

            return distinct;
        }

        private void ValidateParentCampaignBounds(KhuyenMai km)
        {
            if (!km.MaChienDich.HasValue)
            {
                return;
            }

            var parent = db.ChienDichKhuyenMais.Find(km.MaChienDich.Value);
            if (parent == null)
            {
                ModelState.AddModelError("MaChienDich", "Chiến dịch khuyến mãi cha không tồn tại.");
                return;
            }

            if (parent.NgayKetThuc < DateTime.Now)
            {
                ModelState.AddModelError("MaChienDich",
                    $"Chiến dịch '{parent.TenChienDich}' đã hết hạn ({parent.NgayKetThuc:dd/MM/yyyy}). Không thể gắn khuyến mãi đang chạy vào chiến dịch đã kết thúc.");
            }

            if (km.TuNgay < parent.NgayBatDau.Date || km.DenNgay > NormalizeEndDate(parent.NgayKetThuc))
            {
                ModelState.AddModelError("",
                    $"Thời gian áp dụng ({km.TuNgay:dd/MM/yyyy} - {km.DenNgay:dd/MM/yyyy}) phải nằm trong khoảng thời gian của chiến dịch cha '{parent.TenChienDich}' ({parent.NgayBatDau:dd/MM/yyyy} - {parent.NgayKetThuc:dd/MM/yyyy}).");
            }
        }

        // GET: Admin/PromotionManager
        public ActionResult Index(string search = null, string status = null, int? campaignId = null)
        {
            int autoDeactivated = PromotionHelper.AutoDeactivateExpiredPromotions(db, force: true);

            var allCampaigns = db.ChienDichKhuyenMais
                .Include(c => c.KhuyenMais.Select(k => k.SanPham_KhuyenMais.Select(sk => sk.SanPham)))
                .Include(c => c.KhuyenMais.Select(k => k.DanhMucApDung))
                .OrderByDescending(c => c.TrangThai)
                .ThenByDescending(c => c.NgayBatDau)
                .ToList();

            var standalonePromotions = db.KhuyenMais
                .Include(k => k.SanPham_KhuyenMais.Select(sk => sk.SanPham))
                .Include(k => k.DanhMucApDung)
                .Where(k => k.MaChienDich == null)
                .OrderByDescending(k => k.TuNgay)
                .ToList();

            var now = DateTime.Now;
            var vm = new PromotionCampaignDashboardViewModel
            {
                TotalCampaigns = allCampaigns.Count,
                ActiveCampaigns = allCampaigns.Count(c => c.IsCurrentlyActive),
                ExpiredOrDisabledCampaigns = allCampaigns.Count(c => !c.IsCurrentlyActive),
                TotalRules = allCampaigns.Sum(c => c.KhuyenMais != null ? c.KhuyenMais.Count : 0) + standalonePromotions.Count,
                ActiveRules = allCampaigns.Where(c => c.IsCurrentlyActive)
                    .Sum(c => c.KhuyenMais != null ? c.KhuyenMais.Count(k => k.TrangThai && k.TuNgay <= now && k.DenNgay >= now) : 0)
                    + standalonePromotions.Count(k => k.TrangThai && k.TuNgay <= now && k.DenNgay >= now),
                AutoDeactivatedCount = autoDeactivated,
                CurrentSearch = search,
                CurrentStatus = status ?? "all",
                SelectedCampaignId = campaignId
            };

            IEnumerable<ChienDichKhuyenMai> filteredCampaigns = allCampaigns;

            if (campaignId.HasValue)
            {
                filteredCampaigns = filteredCampaigns.Where(c => c.MaChienDich == campaignId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                switch (status.ToLowerInvariant())
                {
                    case "active":
                        filteredCampaigns = filteredCampaigns.Where(c => c.IsCurrentlyActive);
                        break;
                    case "upcoming":
                        filteredCampaigns = filteredCampaigns.Where(c => c.TrangThai && c.IsNotStarted);
                        break;
                    case "expired":
                        filteredCampaigns = filteredCampaigns.Where(c => c.IsExpired);
                        break;
                    case "paused":
                        filteredCampaigns = filteredCampaigns.Where(c => !c.TrangThai && !c.IsExpired);
                        break;
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                filteredCampaigns = filteredCampaigns.Where(c =>
                    (!string.IsNullOrEmpty(c.TenChienDich) && c.TenChienDich.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrEmpty(c.MoTa) && c.MoTa.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (c.KhuyenMais != null && c.KhuyenMais.Any(k =>
                        (!string.IsNullOrEmpty(k.TenKhuyenMai) && k.TenKhuyenMai.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (k.DanhMucApDung != null && k.DanhMucApDung.TenDanhMuc.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0))));

                standalonePromotions = standalonePromotions
                    .Where(k =>
                        (!string.IsNullOrEmpty(k.TenKhuyenMai) && k.TenKhuyenMai.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (k.DanhMucApDung != null && k.DanhMucApDung.TenDanhMuc.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
            }

            vm.Campaigns = filteredCampaigns.ToList();
            vm.StandalonePromotions = campaignId.HasValue ? new List<KhuyenMai>() : standalonePromotions;

            return View(vm);
        }

        // ==================== CẤP 1: CHIẾN DỊCH KHUYẾN MÃI (CHA) ====================

        // GET: Admin/PromotionManager/CreateCampaign
        public ActionResult CreateCampaign()
        {
            var campaign = new ChienDichKhuyenMai
            {
                NgayBatDau = DateTime.Today,
                NgayKetThuc = DateTime.Today.AddDays(30),
                TrangThai = true
            };
            return View(campaign);
        }

        // POST: Admin/PromotionManager/CreateCampaign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateCampaign(ChienDichKhuyenMai campaign)
        {
            campaign.TenChienDich = campaign.TenChienDich != null ? campaign.TenChienDich.Trim() : null;
            campaign.MoTa = campaign.MoTa != null ? campaign.MoTa.Trim() : null;
            campaign.NgayKetThuc = NormalizeEndDate(campaign.NgayKetThuc);

            if (string.IsNullOrWhiteSpace(campaign.TenChienDich))
            {
                ModelState.AddModelError("TenChienDich", "Vui lòng nhập tên chiến dịch khuyến mãi.");
            }

            if (campaign.NgayKetThuc < campaign.NgayBatDau)
            {
                ModelState.AddModelError("NgayKetThuc", "Ngày kết thúc chiến dịch phải lớn hơn hoặc bằng ngày bắt đầu.");
            }

            if (!ModelState.IsValid)
            {
                return View(campaign);
            }

            bool forcedDisable = false;
            if (campaign.NgayKetThuc < DateTime.Now && campaign.TrangThai)
            {
                campaign.TrangThai = false;
                forcedDisable = true;
            }

            campaign.NgayTao = DateTime.Now;
            db.ChienDichKhuyenMais.Add(campaign);
            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();

            TempData["SuccessMessage"] = forcedDisable
                ? $"Đã tạo chiến dịch '{campaign.TenChienDich}' (tự động tắt do ngày kết thúc đã qua)."
                : $"Đã tạo chiến dịch khuyến mãi '{campaign.TenChienDich}' thành công! Bạn có thể thêm các quy tắc giảm giá con bên dưới.";

            return RedirectToAction("Index", new { campaignId = campaign.MaChienDich });
        }

        // GET: Admin/PromotionManager/EditCampaign/5
        public ActionResult EditCampaign(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            var campaign = db.ChienDichKhuyenMais
                .Include(c => c.KhuyenMais)
                .FirstOrDefault(c => c.MaChienDich == id.Value);

            if (campaign == null)
            {
                return HttpNotFound();
            }

            return View(campaign);
        }

        // POST: Admin/PromotionManager/EditCampaign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditCampaign(ChienDichKhuyenMai campaign)
        {
            campaign.TenChienDich = campaign.TenChienDich != null ? campaign.TenChienDich.Trim() : null;
            campaign.MoTa = campaign.MoTa != null ? campaign.MoTa.Trim() : null;
            campaign.NgayKetThuc = NormalizeEndDate(campaign.NgayKetThuc);

            if (string.IsNullOrWhiteSpace(campaign.TenChienDich))
            {
                ModelState.AddModelError("TenChienDich", "Vui lòng nhập tên chiến dịch khuyến mãi.");
            }

            if (campaign.NgayKetThuc < campaign.NgayBatDau)
            {
                ModelState.AddModelError("NgayKetThuc", "Ngày kết thúc chiến dịch phải lớn hơn hoặc bằng ngày bắt đầu.");
            }

            var existing = db.ChienDichKhuyenMais
                .Include(c => c.KhuyenMais)
                .FirstOrDefault(c => c.MaChienDich == campaign.MaChienDich);

            if (existing == null)
            {
                return HttpNotFound();
            }

            if (!ModelState.IsValid)
            {
                campaign.KhuyenMais = existing.KhuyenMais;
                return View(campaign);
            }

            existing.TenChienDich = campaign.TenChienDich;
            existing.MoTa = campaign.MoTa;
            existing.NgayBatDau = campaign.NgayBatDau;
            existing.NgayKetThuc = campaign.NgayKetThuc;

            bool forcedDisable = false;
            if (existing.NgayKetThuc < DateTime.Now)
            {
                existing.TrangThai = false;
                forcedDisable = true;
            }
            else
            {
                existing.TrangThai = campaign.TrangThai;
            }

            // Đồng bộ khung thời gian của các khuyến mãi con nằm gọn trong chiến dịch cha
            if (existing.KhuyenMais != null)
            {
                foreach (var child in existing.KhuyenMais)
                {
                    if (child.TuNgay < existing.NgayBatDau)
                    {
                        child.TuNgay = existing.NgayBatDau;
                    }
                    if (child.DenNgay > existing.NgayKetThuc)
                    {
                        child.DenNgay = existing.NgayKetThuc;
                    }
                    if (child.DenNgay < child.TuNgay)
                    {
                        child.TuNgay = existing.NgayBatDau;
                        child.DenNgay = existing.NgayKetThuc;
                    }
                    if (forcedDisable || child.DenNgay < DateTime.Now)
                    {
                        child.TrangThai = false;
                    }
                }
            }

            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();

            TempData["SuccessMessage"] = forcedDisable
                ? $"Đã cập nhật chiến dịch '{existing.TenChienDich}'. Do ngày kết thúc đã qua nên chiến dịch được tự động tắt."
                : $"Đã cập nhật chiến dịch '{existing.TenChienDich}' thành công!";

            return RedirectToAction("Index", new { campaignId = existing.MaChienDich });
        }

        // POST: Admin/PromotionManager/ToggleCampaignStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleCampaignStatus(int id)
        {
            var campaign = db.ChienDichKhuyenMais.Find(id);
            if (campaign == null)
            {
                return HttpNotFound();
            }

            if (!campaign.TrangThai && campaign.NgayKetThuc < DateTime.Now)
            {
                TempData["ErrorMessage"] = $"Chiến dịch '{campaign.TenChienDich}' đã hết hạn ({campaign.NgayKetThuc:dd/MM/yyyy}). Vui lòng gia hạn ngày kết thúc trước khi bật lại!";
                return RedirectToAction("Index", new { campaignId = id });
            }

            campaign.TrangThai = !campaign.TrangThai;
            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();

            TempData["SuccessMessage"] = $"Đã {(campaign.TrangThai ? "kích hoạt" : "tạm tắt")} chiến dịch '{campaign.TenChienDich}'.";
            return RedirectToAction("Index", new { campaignId = id });
        }

        // POST: Admin/PromotionManager/DeleteCampaign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteCampaign(int id)
        {
            var campaign = db.ChienDichKhuyenMais
                .Include(c => c.KhuyenMais.Select(k => k.SanPham_KhuyenMais))
                .FirstOrDefault(c => c.MaChienDich == id);

            if (campaign == null)
            {
                return HttpNotFound();
            }

            using (var trans = db.Database.BeginTransaction())
            {
                try
                {
                    if (campaign.KhuyenMais != null && campaign.KhuyenMais.Any())
                    {
                        foreach (var km in campaign.KhuyenMais.ToList())
                        {
                            if (km.SanPham_KhuyenMais != null && km.SanPham_KhuyenMais.Any())
                            {
                                db.SanPham_KhuyenMais.RemoveRange(km.SanPham_KhuyenMais.ToList());
                            }
                            db.KhuyenMais.Remove(km);
                        }
                    }

                    db.ChienDichKhuyenMais.Remove(campaign);
                    db.SaveChanges();
                    trans.Commit();
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    TempData["ErrorMessage"] = "Không thể xóa chiến dịch: " + ex.Message;
                    return RedirectToAction("Index");
                }
            }

            CacheService.InvalidateCatalogCaches();
            TempData["SuccessMessage"] = $"Đã xóa chiến dịch '{campaign.TenChienDich}' và các khuyến mãi con thành công!";
            return RedirectToAction("Index");
        }

        // ==================== CẤP 2: CHƯƠNG TRÌNH KHUYẾN MÃI CON ====================

        // GET: Admin/PromotionManager/Create
        public ActionResult Create(int? campaignId = null)
        {
            PopulatePromotionReferenceViewBags();

            var selectedCampaign = campaignId.HasValue
                ? db.ChienDichKhuyenMais.Find(campaignId.Value)
                : db.ChienDichKhuyenMais.OrderByDescending(c => c.TrangThai).ThenByDescending(c => c.NgayBatDau).FirstOrDefault();

            var km = new KhuyenMai
            {
                MaChienDich = selectedCampaign != null ? (int?)selectedCampaign.MaChienDich : null,
                TuNgay = selectedCampaign != null ? selectedCampaign.NgayBatDau : DateTime.Today,
                DenNgay = selectedCampaign != null ? selectedCampaign.NgayKetThuc : DateTime.Today.AddDays(30),
                LoaiKhuyenMai = "Giảm giá thông thường",
                SoLuongToiThieu = 1,
                TrangThai = true
            };
            return View(km);
        }

        // POST: Admin/PromotionManager/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(KhuyenMai km, int[] selectedProducts)
        {
            km.DenNgay = NormalizeEndDate(km.DenNgay);
            ValidatePromotionModel(km);
            ValidateParentCampaignBounds(km);

            selectedProducts = ResolveSelectedProducts(km.MaDanhMucApDung, selectedProducts);

            // Kiểm tra ràng buộc độc lập (Quy tắc vàng: Tối đa 1 Group A và 1 Group B trên mỗi SP)
            string independentError = ValidateIndependentPromotionRule(km, selectedProducts, 0);
            if (!string.IsNullOrEmpty(independentError))
            {
                ModelState.AddModelError("", independentError);
            }

            if (!ModelState.IsValid)
            {
                PopulatePromotionReferenceViewBags();
                ViewBag.SelectedProductIds = selectedProducts != null ? selectedProducts.ToList() : new List<int>();
                return View(km);
            }

            km.TrangThai = km.DenNgay >= DateTime.Now;
            db.KhuyenMais.Add(km);
            db.SaveChanges();

            if (selectedProducts != null && selectedProducts.Length > 0)
            {
                foreach (int spId in selectedProducts)
                {
                    db.SanPham_KhuyenMais.Add(new SanPham_KhuyenMai
                    {
                        MaKhuyenMai = km.MaKhuyenMai,
                        MaSanPham = spId
                    });
                }
                db.SaveChanges();
            }

            CacheService.InvalidateCatalogCaches();
            TempData["SuccessMessage"] = "Đã tạo chương trình khuyến mãi '" + km.TenKhuyenMai + "' thành công!";
            return RedirectToAction("Index", km.MaChienDich.HasValue ? new { campaignId = km.MaChienDich.Value } : null);
        }

        // GET: Admin/PromotionManager/CreateBatch
        public ActionResult CreateBatch(int? campaignId = null)
        {
            PopulatePromotionReferenceViewBags();

            var selectedCampaign = campaignId.HasValue
                ? db.ChienDichKhuyenMais.Find(campaignId.Value)
                : db.ChienDichKhuyenMais.OrderByDescending(c => c.TrangThai).ThenByDescending(c => c.NgayBatDau).FirstOrDefault();

            ViewBag.DefaultCampaignId = selectedCampaign != null ? (int?)selectedCampaign.MaChienDich : null;

            var initialList = new List<BatchPromotionRowViewModel>
            {
                new BatchPromotionRowViewModel
                {
                    MaChienDich = selectedCampaign != null ? (int?)selectedCampaign.MaChienDich : null,
                    TenKhuyenMai = "",
                    LoaiKhuyenMai = "Giảm giá thông thường",
                    SoLuongToiThieu = 1,
                    PhanTramGiam = 10,
                    SoTienGiam = 0,
                    TuNgay = selectedCampaign != null ? selectedCampaign.NgayBatDau : DateTime.Today,
                    DenNgay = selectedCampaign != null ? selectedCampaign.NgayKetThuc : DateTime.Today.AddDays(30)
                }
            };
            return View(initialList);
        }

        // POST: Admin/PromotionManager/CreateBatch
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateBatch(List<BatchPromotionRowViewModel> items)
        {
            PopulatePromotionReferenceViewBags();

            if (items == null || !items.Any())
            {
                ModelState.AddModelError("", "Vui lòng thêm ít nhất một chương trình khuyến mãi vào danh sách.");
                return View(new List<BatchPromotionRowViewModel>());
            }

            // Lọc ra các dòng hợp lệ có tên chương trình
            var validItems = items.Where(it => !string.IsNullOrWhiteSpace(it.TenKhuyenMai)).ToList();
            if (!validItems.Any())
            {
                ModelState.AddModelError("", "Vui lòng nhập tên cho ít nhất một chương trình khuyến mãi.");
                return View(items);
            }

            // Kiểm tra từng dòng
            for (int i = 0; i < validItems.Count; i++)
            {
                var item = validItems[i];
                item.DenNgay = NormalizeEndDate(item.DenNgay);
                string prefix = $"Dòng #{i + 1} ('{item.TenKhuyenMai}'): ";

                var resolvedIds = ResolveSelectedProducts(
                    item.MaDanhMucApDung,
                    item.SelectedProductIds != null ? item.SelectedProductIds.ToArray() : null);
                item.SelectedProductIds = resolvedIds.ToList();

                if (item.PhanTramGiam > 0 && item.SoTienGiam > 0)
                {
                    ModelState.AddModelError("", prefix + "Chỉ được chọn một trong hai hình thức: Giảm theo % HOẶC Giảm tiền mặt.");
                }
                else if (item.PhanTramGiam <= 0 && item.SoTienGiam <= 0)
                {
                    ModelState.AddModelError("", prefix + "Vui lòng nhập mức giảm % hoặc số tiền giảm.");
                }

                if (item.PhanTramGiam > 100)
                {
                    ModelState.AddModelError("", prefix + "Mức giảm % không được vượt quá 100%.");
                }

                if (item.DenNgay < item.TuNgay)
                {
                    ModelState.AddModelError("", prefix + "Thời gian kết thúc phải lớn hơn hoặc bằng thời gian bắt đầu.");
                }

                if (item.MaChienDich.HasValue)
                {
                    var parent = db.ChienDichKhuyenMais.Find(item.MaChienDich.Value);
                    if (parent == null)
                    {
                        ModelState.AddModelError("", prefix + "Chiến dịch cha không tồn tại.");
                    }
                    else
                    {
                        if (parent.NgayKetThuc < DateTime.Now)
                        {
                            ModelState.AddModelError("", prefix + $"Chiến dịch '{parent.TenChienDich}' đã hết hạn ({parent.NgayKetThuc:dd/MM/yyyy}).");
                        }
                        if (item.TuNgay < parent.NgayBatDau.Date || item.DenNgay > NormalizeEndDate(parent.NgayKetThuc))
                        {
                            ModelState.AddModelError("", prefix + $"Thời gian áp dụng phải nằm trong chiến dịch '{parent.TenChienDich}' ({parent.NgayBatDau:dd/MM/yyyy} - {parent.NgayKetThuc:dd/MM/yyyy}).");
                        }
                    }
                }

                if ((item.SelectedProductIds == null || !item.SelectedProductIds.Any())
                    && !PromotionHelper.IsOrderTotalPromotionType(item.LoaiKhuyenMai))
                {
                    ModelState.AddModelError("", prefix + "Vui lòng chọn ít nhất một sản phẩm hoặc danh mục áp dụng.");
                }

                // Check independent promotion rule against database
                var tempKm = new KhuyenMai
                {
                    MaChienDich = item.MaChienDich,
                    MaDanhMucApDung = item.MaDanhMucApDung,
                    TenKhuyenMai = item.TenKhuyenMai,
                    LoaiKhuyenMai = item.LoaiKhuyenMai,
                    TuNgay = item.TuNgay,
                    DenNgay = item.DenNgay
                };
                string ruleErr = ValidateIndependentPromotionRule(tempKm, item.SelectedProductIds, 0);
                if (!string.IsNullOrEmpty(ruleErr))
                {
                    ModelState.AddModelError("", prefix + ruleErr);
                }

                // Check conflict against previous items in the same batch
                bool isGroupA = string.IsNullOrEmpty(item.LoaiKhuyenMai) || item.LoaiKhuyenMai.Equals("Giảm giá thông thường", StringComparison.OrdinalIgnoreCase);
                for (int j = 0; j < i; j++)
                {
                    var prev = validItems[j];
                    bool prevIsGroupA = string.IsNullOrEmpty(prev.LoaiKhuyenMai) || prev.LoaiKhuyenMai.Equals("Giảm giá thông thường", StringComparison.OrdinalIgnoreCase);

                    if ((isGroupA && prevIsGroupA) || (!isGroupA && !prevIsGroupA))
                    {
                        if (item.TuNgay <= prev.DenNgay && item.DenNgay >= prev.TuNgay)
                        {
                            var commonProds = (item.SelectedProductIds ?? new List<int>()).Intersect(prev.SelectedProductIds ?? new List<int>()).ToList();
                            if (commonProds.Any())
                            {
                                ModelState.AddModelError("", prefix + $"Bị trùng lặp nhóm với dòng #{j + 1} ('{prev.TenKhuyenMai}') cho cùng sản phẩm trong cùng khoảng thời gian!");
                            }
                        }
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                return View(items);
            }

            // Lưu toàn bộ danh sách khuyến mãi
            using (var trans = db.Database.BeginTransaction())
            {
                try
                {
                    int createdCount = 0;
                    foreach (var it in validItems)
                    {
                        var km = new KhuyenMai
                        {
                            MaChienDich = it.MaChienDich,
                            MaDanhMucApDung = it.MaDanhMucApDung,
                            TenKhuyenMai = it.TenKhuyenMai.Trim(),
                            LoaiKhuyenMai = it.LoaiKhuyenMai,
                            SoLuongToiThieu = it.LoaiKhuyenMai == "Mua theo số lượng" ? Math.Max(1, it.SoLuongToiThieu) : (it.LoaiKhuyenMai == "Định mức tổng tiền" ? Math.Max(1000, it.SoLuongToiThieu) : 1),
                            PhanTramGiam = it.PhanTramGiam > 0 ? it.PhanTramGiam : 0,
                            SoTienGiam = it.SoTienGiam > 0 ? it.SoTienGiam : 0,
                            TuNgay = it.TuNgay,
                            DenNgay = it.DenNgay,
                            TrangThai = it.DenNgay >= DateTime.Now
                        };
                        db.KhuyenMais.Add(km);
                        db.SaveChanges();

                        if (it.SelectedProductIds != null)
                        {
                            foreach (int pId in it.SelectedProductIds)
                            {
                                db.SanPham_KhuyenMais.Add(new SanPham_KhuyenMai
                                {
                                    MaKhuyenMai = km.MaKhuyenMai,
                                    MaSanPham = pId
                                });
                            }
                            db.SaveChanges();
                        }
                        createdCount++;
                    }

                    trans.Commit();
                    CacheService.InvalidateCatalogCaches();
                    TempData["SuccessMessage"] = $"Đã tạo thành công {createdCount} chương trình khuyến mãi dạng danh sách!";
                    int? firstCampaignId = validItems.Select(v => v.MaChienDich).FirstOrDefault(id => id.HasValue);
                    return RedirectToAction("Index", firstCampaignId.HasValue ? new { campaignId = firstCampaignId.Value } : null);
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    ModelState.AddModelError("", "Lỗi khi lưu danh sách khuyến mãi: " + ex.Message);
                    return View(items);
                }
            }
        }

        // GET: Admin/PromotionManager/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            var km = db.KhuyenMais
                       .Include(k => k.SanPham_KhuyenMais)
                       .FirstOrDefault(k => k.MaKhuyenMai == id);

            if (km == null)
            {
                return HttpNotFound();
            }

            PopulatePromotionReferenceViewBags();
            ViewBag.SelectedProductIds = km.SanPham_KhuyenMais.Select(sk => sk.MaSanPham).ToList();

            return View(km);
        }

        // POST: Admin/PromotionManager/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(KhuyenMai km, int[] selectedProducts)
        {
            km.DenNgay = NormalizeEndDate(km.DenNgay);
            ValidatePromotionModel(km);
            ValidateParentCampaignBounds(km);

            selectedProducts = ResolveSelectedProducts(km.MaDanhMucApDung, selectedProducts);

            // Kiểm tra ràng buộc độc lập (Quy tắc vàng)
            string independentError = ValidateIndependentPromotionRule(km, selectedProducts, km.MaKhuyenMai);
            if (!string.IsNullOrEmpty(independentError))
            {
                ModelState.AddModelError("", independentError);
            }

            if (!ModelState.IsValid)
            {
                PopulatePromotionReferenceViewBags();
                ViewBag.SelectedProductIds = selectedProducts != null ? selectedProducts.ToList() : new List<int>();
                return View(km);
            }

            var existingKM = db.KhuyenMais.Include(k => k.SanPham_KhuyenMais).FirstOrDefault(k => k.MaKhuyenMai == km.MaKhuyenMai);
            if (existingKM == null)
            {
                return HttpNotFound();
            }

            // Cập nhật thông tin
            existingKM.MaChienDich = km.MaChienDich;
            existingKM.MaDanhMucApDung = km.MaDanhMucApDung;
            existingKM.TenKhuyenMai = km.TenKhuyenMai;
            existingKM.LoaiKhuyenMai = km.LoaiKhuyenMai;
            existingKM.SoLuongToiThieu = km.SoLuongToiThieu;
            existingKM.PhanTramGiam = km.PhanTramGiam;
            existingKM.SoTienGiam = km.SoTienGiam;
            existingKM.TuNgay = km.TuNgay;
            existingKM.DenNgay = km.DenNgay;
            if (existingKM.DenNgay < DateTime.Now)
            {
                existingKM.TrangThai = false;
            }

            // Xóa sản phẩm cũ và thêm lại danh sách sản phẩm mới chọn
            db.SanPham_KhuyenMais.RemoveRange(existingKM.SanPham_KhuyenMais);

            if (selectedProducts != null && selectedProducts.Length > 0)
            {
                foreach (int spId in selectedProducts)
                {
                    db.SanPham_KhuyenMais.Add(new SanPham_KhuyenMai
                    {
                        MaKhuyenMai = km.MaKhuyenMai,
                        MaSanPham = spId
                    });
                }
            }

            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();
            TempData["SuccessMessage"] = "Đã cập nhật chương trình khuyến mãi '" + km.TenKhuyenMai + "' thành công!";
            return RedirectToAction("Index", existingKM.MaChienDich.HasValue ? new { campaignId = existingKM.MaChienDich.Value } : null);
        }

        // POST: Admin/PromotionManager/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var km = db.KhuyenMais.Include(k => k.SanPham_KhuyenMais).FirstOrDefault(k => k.MaKhuyenMai == id);
            if (km == null)
            {
                return HttpNotFound();
            }

            int? parentId = km.MaChienDich;

            // Xóa dữ liệu bảng trung gian trước để tránh lỗi ràng buộc khóa ngoại
            db.SanPham_KhuyenMais.RemoveRange(km.SanPham_KhuyenMais);

            // Xóa chương trình khuyến mãi
            db.KhuyenMais.Remove(km);
            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();

            TempData["SuccessMessage"] = "Đã xóa chương trình khuyến mãi thành công!";
            return RedirectToAction("Index", parentId.HasValue ? new { campaignId = parentId.Value } : null);
        }

        // POST: Admin/PromotionManager/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(int id)
        {
            var km = db.KhuyenMais
                .Include(k => k.ChienDich)
                .Include(k => k.SanPham_KhuyenMais)
                .FirstOrDefault(k => k.MaKhuyenMai == id);

            if (km == null)
            {
                return HttpNotFound();
            }

            if (!km.TrangThai)
            {
                if (km.DenNgay < DateTime.Now)
                {
                    TempData["ErrorMessage"] = $"Khuyến mãi '{km.TenKhuyenMai}' đã hết hạn ({km.DenNgay:dd/MM/yyyy}). Vui lòng gia hạn thời gian trước khi bật lại!";
                    return RedirectToAction("Index", km.MaChienDich.HasValue ? new { campaignId = km.MaChienDich.Value } : null);
                }

                if (km.ChienDich != null && km.ChienDich.NgayKetThuc < DateTime.Now)
                {
                    TempData["ErrorMessage"] = $"Chiến dịch cha '{km.ChienDich.TenChienDich}' đã hết hạn ({km.ChienDich.NgayKetThuc:dd/MM/yyyy}). Vui lòng gia hạn chiến dịch trước!";
                    return RedirectToAction("Index", new { campaignId = km.ChienDich.MaChienDich });
                }

                var selectedIds = km.SanPham_KhuyenMais.Select(sk => sk.MaSanPham).ToArray();
                string conflict = ValidateIndependentPromotionRule(km, selectedIds, km.MaKhuyenMai);
                if (!string.IsNullOrEmpty(conflict))
                {
                    TempData["ErrorMessage"] = conflict;
                    return RedirectToAction("Index", km.MaChienDich.HasValue ? new { campaignId = km.MaChienDich.Value } : null);
                }
            }

            km.TrangThai = !km.TrangThai;
            db.SaveChanges();
            CacheService.InvalidateCatalogCaches();

            TempData["SuccessMessage"] = "Đã " + (km.TrangThai ? "bật" : "tắt") + " khuyến mãi '" + km.TenKhuyenMai + "'";
            return RedirectToAction("Index", km.MaChienDich.HasValue ? new { campaignId = km.MaChienDich.Value } : null);
        }

        /// <summary>
        /// Centralized validation for promotion rules (Part 1 & Part 2):
        /// - TenKhuyenMai is required.
        /// - Mutual exclusion: Exactly ONE of PhanTramGiam OR SoTienGiam must be greater than 0.
        /// - Cannot have both PhanTramGiam > 0 AND SoTienGiam > 0.
        /// - Cannot have both <= 0.
        /// - Quantity discount constraints: SoLuongToiThieu >= 1.
        /// </summary>
        private void ValidatePromotionModel(KhuyenMai km)
        {
            if (string.IsNullOrWhiteSpace(km.TenKhuyenMai))
            {
                ModelState.AddModelError("TenKhuyenMai", "Vui lòng nhập tên chương trình khuyến mãi.");
            }

            // 1. RÀNG BUỘC RÕ RÀNG: Chỉ được chọn một trong hai hình thức (% hoặc Tiền)
            if (km.PhanTramGiam > 0 && km.SoTienGiam > 0)
            {
                ModelState.AddModelError("", "Chỉ được chọn một trong hai hình thức: Giảm theo % HOẶC Giảm tiền mặt trực tiếp.");
            }
            else if (km.PhanTramGiam <= 0 && km.SoTienGiam <= 0)
            {
                ModelState.AddModelError("", "Vui lòng nhập mức giảm theo % hoặc số tiền giảm trực tiếp.");
            }

            if (km.PhanTramGiam > 100)
            {
                ModelState.AddModelError("PhanTramGiam", "Mức giảm theo % không được vượt quá 100%.");
            }
            else if (km.PhanTramGiam < 0)
            {
                ModelState.AddModelError("PhanTramGiam", "Mức giảm theo % không được là số âm.");
            }

            if (km.SoTienGiam < 0)
            {
                ModelState.AddModelError("SoTienGiam", "Số tiền giảm không được là số âm.");
            }

            // 2. RÀNG BUỘC LOẠI KHUYẾN MÃI (SỐ LƯỢNG MUA HOẶC ĐỊNH MỨC TỔNG TIỀN)
            bool isQuantityPromo = !string.IsNullOrEmpty(km.LoaiKhuyenMai) &&
                (km.LoaiKhuyenMai.Equals("Mua theo số lượng", StringComparison.OrdinalIgnoreCase) ||
                 km.LoaiKhuyenMai.Equals("QUANTITY_DISCOUNT", StringComparison.OrdinalIgnoreCase));

            bool isOrderTotalPromo = !string.IsNullOrEmpty(km.LoaiKhuyenMai) &&
                (km.LoaiKhuyenMai.Equals("Định mức tổng tiền", StringComparison.OrdinalIgnoreCase) ||
                 km.LoaiKhuyenMai.Equals("ORDER_TOTAL", StringComparison.OrdinalIgnoreCase) ||
                 km.LoaiKhuyenMai.Equals("Mua nhiều giảm giá", StringComparison.OrdinalIgnoreCase));

            if (isQuantityPromo)
            {
                km.LoaiKhuyenMai = "Mua theo số lượng";
                if (km.SoLuongToiThieu < 1)
                {
                    ModelState.AddModelError("SoLuongToiThieu", "Số lượng mua tối thiểu phải từ 1 trở lên khi chọn khuyến mãi theo số lượng.");
                    ModelState.AddModelError("", "Số lượng mua tối thiểu phải từ 1 trở lên khi chọn khuyến mãi theo số lượng.");
                }
            }
            else if (isOrderTotalPromo)
            {
                km.LoaiKhuyenMai = "Định mức tổng tiền";
                if (km.SoLuongToiThieu < 1000)
                {
                    ModelState.AddModelError("SoLuongToiThieu", "Định mức tổng tiền đơn hàng tối thiểu phải từ 1.000 đ trở lên.");
                    ModelState.AddModelError("", "Định mức tổng tiền đơn hàng tối thiểu phải từ 1.000 đ trở lên.");
                }
            }
            else
            {
                km.LoaiKhuyenMai = "Giảm giá thông thường";
                km.SoLuongToiThieu = 1;
            }

            // 3. RÀNG BUỘC THỜI GIAN
            if (km.DenNgay < km.TuNgay)
            {
                ModelState.AddModelError("DenNgay", "Thời gian kết thúc phải lớn hơn hoặc bằng thời gian bắt đầu.");
                ModelState.AddModelError("", "Thời gian kết thúc phải lớn hơn hoặc bằng thời gian bắt đầu.");
            }

            // 4. CHUẨN HÓA DỮ LIỆU ĐẢM BẢO KHÔNG TỒN TẠI ĐỒNG THỜI CẢ HAI
            if (km.PhanTramGiam > 0)
            {
                km.SoTienGiam = 0;
            }
            else if (km.SoTienGiam > 0)
            {
                km.PhanTramGiam = 0;
            }
        }

        /// <summary>
        /// Ràng buộc độc lập (Quy tắc vàng):
        /// - Group A: Giảm giá đơn lẻ cho sản phẩm ("Giảm giá thông thường")
        /// - Group B: Mua nhiều / định mức ("Mua theo số lượng", "Định mức tổng tiền")
        /// Một sản phẩm chỉ được có tối đa 1 chương trình Group A và 1 chương trình Group B đang hoạt động trong cùng khoảng thời gian giao nhau.
        /// </summary>
        private string ValidateIndependentPromotionRule(KhuyenMai km, IEnumerable<int> selectedProducts, int excludeKmId = 0)
        {
            if (selectedProducts == null || !selectedProducts.Any()) return null;

            bool isGroupA = string.IsNullOrEmpty(km.LoaiKhuyenMai) || km.LoaiKhuyenMai.Equals("Giảm giá thông thường", StringComparison.OrdinalIgnoreCase);

            var now = DateTime.Now;
            var activePromos = db.KhuyenMais
                .Include(k => k.ChienDich)
                .Include(k => k.SanPham_KhuyenMais.Select(sk => sk.SanPham))
                .Where(k => k.TrangThai
                         && k.DenNgay >= now
                         && (k.ChienDich == null || (k.ChienDich.TrangThai && k.ChienDich.NgayKetThuc >= now))
                         && k.MaKhuyenMai != excludeKmId)
                .Where(k => km.TuNgay <= k.DenNgay && km.DenNgay >= k.TuNgay)
                .ToList();

            foreach (var existing in activePromos)
            {
                bool existingIsGroupA = string.IsNullOrEmpty(existing.LoaiKhuyenMai) || existing.LoaiKhuyenMai.Equals("Giảm giá thông thường", StringComparison.OrdinalIgnoreCase);

                // Cùng thuộc Group A hoặc cùng thuộc Group B
                if ((isGroupA && existingIsGroupA) || (!isGroupA && !existingIsGroupA))
                {
                    var existingProductIds = existing.SanPham_KhuyenMais.Select(sk => sk.MaSanPham).ToList();
                    var commonProductIds = selectedProducts.Intersect(existingProductIds).ToList();

                    if (commonProductIds.Any())
                    {
                        var prodNames = existing.SanPham_KhuyenMais
                            .Where(sk => commonProductIds.Contains(sk.MaSanPham))
                            .Select(sk => sk.SanPham != null ? sk.SanPham.TenSanPham : ("SP #" + sk.MaSanPham))
                            .Take(3)
                            .ToList();

                        string groupName = isGroupA ? "Giảm giá thông thường đơn lẻ (Group A)" : "Mua theo số lượng / Định mức (Group B)";
                        return $"Quy tắc ràng buộc độc lập: Sản phẩm [{string.Join(", ", prodNames)}] đã có chương trình '{existing.TenKhuyenMai}' thuộc nhóm '{groupName}' đang hoạt động trong cùng khoảng thời gian ({existing.TuNgay:dd/MM/yyyy} - {existing.DenNgay:dd/MM/yyyy}). Mỗi sản phẩm chỉ được có tối đa 1 chương trình cùng nhóm trong cùng một khoảng thời gian!";
                    }
                }
            }

            return null;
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
