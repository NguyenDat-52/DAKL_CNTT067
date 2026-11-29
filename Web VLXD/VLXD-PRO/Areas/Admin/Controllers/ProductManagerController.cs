using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,SALES,EMPLOYEE")]
    public class ProductManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/ProductManager
        public ActionResult Index(string search, int? categoryId, bool? inStockOnly)
        {
            var query = db.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.GiaBans)
                .Include(s => s.BienTheSanPhams)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                query = query.Where(s => s.TenSanPham.Contains(kw) || s.DonViTinh.Contains(kw));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(s => s.MaDanhMuc == categoryId.Value);
            }

            if (inStockOnly.HasValue && inStockOnly.Value)
            {
                query = query.Where(s => s.SoLuongTon > 0);
            }

            var list = query.OrderByDescending(s => s.MaSanPham).ToList();

            PopulateCatalogViewBags(selectedCategoryId: categoryId);
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentCategory = categoryId;
            ViewBag.InStockOnly = inStockOnly ?? false;

            return View(list);
        }

        private void PopulateCatalogViewBags(int? selectedCategoryId = null, int? selectedSpecId = null, int? editProductId = null)
        {
            var categories = db.DanhMucs.Where(d => d.TrangThai).OrderBy(d => d.MaDanhMuc).ToList();
            var specs = db.QuyCachKyThuats.Include(q => q.DanhMuc).Where(q => q.TrangThai)
                .OrderBy(q => q.MaDanhMuc ?? 9999).ThenBy(q => q.TenQuyCach).ToList();
            var units = db.DonViTinhs.Where(u => u.TrangThai).OrderBy(u => u.TenDonVi).ToList();

            ViewBag.Categories = categories;
            ViewBag.Specs = specs;
            ViewBag.Units = units;
            ViewBag.MaDanhMuc = new SelectList(categories, "MaDanhMuc", "TenDanhMuc", selectedCategoryId);
            ViewBag.MaQuyCach = new SelectList(specs, "MaQuyCach", "TenQuyCach", selectedSpecId);
            ViewBag.RetailMethods = editProductId.HasValue
                ? db.QuyDoiDonVis.Where(q => q.MaSanPham == editProductId.Value && q.TrangThai).OrderBy(q => q.MaQuyDoi).ToList()
                : new List<QuyDoiDonVi>();

            var bootstrapPayload = new
            {
                categories = categories.Select(c => new { Id = c.MaDanhMuc, Name = c.TenDanhMuc, Description = c.MoTa }).ToList(),
                specs = specs.Select(s => new
                {
                    Id = s.MaQuyCach,
                    Name = s.TenQuyCach,
                    CategoryId = s.MaDanhMuc,
                    CategoryName = s.DanhMuc != null ? s.DanhMuc.TenDanhMuc : "Dùng chung",
                    Description = s.MoTa
                }).ToList(),
                units = units.Select(u => new { Id = u.MaDonVi, Name = u.TenDonVi, Description = u.MoTa }).ToList()
            };
            ViewBag.CatalogJson = Newtonsoft.Json.JsonConvert.SerializeObject(bootstrapPayload);
        }

        private string ResolveSpecName(int? maQuyCach, string tenQuyCach)
        {
            if (!string.IsNullOrWhiteSpace(tenQuyCach))
            {
                return tenQuyCach.Trim();
            }
            if (maQuyCach.HasValue && maQuyCach.Value > 0)
            {
                return db.QuyCachKyThuats
                    .Where(q => q.MaQuyCach == maQuyCach.Value)
                    .Select(q => q.TenQuyCach)
                    .FirstOrDefault();
            }
            return null;
        }

        private void SaveRetailConversions(int maSanPham, string baseUnit, bool choPhepBanLe,
            string[] retailUnits, decimal[] retailFactors, decimal[] retailPrices, string[] retailNotes, bool replaceExisting)
        {
            if (replaceExisting)
            {
                var existing = db.QuyDoiDonVis.Where(q => q.MaSanPham == maSanPham && q.TrangThai).ToList();
                foreach (var q in existing)
                {
                    q.TrangThai = false;
                }
            }

            if (!choPhepBanLe || retailUnits == null || retailUnits.Length == 0)
            {
                return;
            }

            string normalizedBase = (baseUnit ?? "").Trim();
            for (int i = 0; i < retailUnits.Length; i++)
            {
                string unitName = (retailUnits[i] ?? "").Trim();
                if (string.IsNullOrWhiteSpace(unitName)) continue;

                decimal factor = (retailFactors != null && i < retailFactors.Length && retailFactors[i] > 0) ? retailFactors[i] : 1m;
                decimal price = (retailPrices != null && i < retailPrices.Length && retailPrices[i] > 0) ? retailPrices[i] : 0m;
                string note = (retailNotes != null && i < retailNotes.Length) ? (retailNotes[i] ?? "").Trim() : "";

                if (price <= 0) continue;

                db.QuyDoiDonVis.Add(new QuyDoiDonVi
                {
                    MaSanPham = maSanPham,
                    TenDonViQuyDoi = unitName,
                    TenDonViGoc = string.IsNullOrWhiteSpace(normalizedBase) ? "Cái" : normalizedBase,
                    HeSoQuyDoi = factor,
                    GiaBanQuyDoi = price,
                    GhiChu = string.IsNullOrWhiteSpace(note) ? $"Quy đổi bán lẻ ({unitName} từ {normalizedBase})" : note,
                    TrangThai = true
                });
            }
        }

        public static string GetDefaultImageByCategory(int maDanhMuc)
        {
            switch (maDanhMuc)
            {
                case 1: return "/Content/images/products/xi-mang-ha-tien.jpg";
                case 2: return "/Content/images/products/cat-vang.jpg";
                case 3: return "/Content/images/products/da-1x2.jpg";
                case 4: return "/Content/images/products/gach-4-lo.jpg";
                case 5: return "/Content/images/products/thep-hoa-phat-d10.jpg";
                case 6: return "/Content/images/products/son-dulux-ngoai-that.jpg";
                case 7: return "/Content/images/products/ong-nuoc-pvc.jpg";
                default: return "/Content/images/products/no-image.jpg";
            }
        }

        private string SaveProductImage(HttpPostedFileBase imageFile)
        {
            if (imageFile == null || imageFile.ContentLength == 0) return null;
            string ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = ".jpg";
            string uniqueName = "sp_" + DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
            string folder = Server.MapPath("~/Content/images/products");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            string fullPath = Path.Combine(folder, uniqueName);
            imageFile.SaveAs(fullPath);
            return "/Content/images/products/" + uniqueName;
        }

        // POST: Admin/ProductManager/UploadProductImage
        [HttpPost]
        public JsonResult UploadProductImage(HttpPostedFileBase file)
        {
            try
            {
                if (file == null || file.ContentLength == 0)
                {
                    return Json(new { success = false, message = "Vui lòng chọn file hình ảnh hợp lệ." });
                }
                string url = SaveProductImage(file);
                return Json(new { success = true, url = url, message = "Tải ảnh sản phẩm thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi khi upload ảnh: " + ex.Message });
            }
        }

        // GET: Admin/ProductManager/Create
        public ActionResult Create()
        {
            PopulateCatalogViewBags();
            return View();
        }

        // POST: Admin/ProductManager/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(SanPham sp, decimal giaBan, HttpPostedFileBase imageFile = null,
            string[] variantNames = null, string[] variantSkus = null, decimal[] variantPrices = null,
            string[] retailUnits = null, decimal[] retailFactors = null, decimal[] retailPrices = null, string[] retailNotes = null)
        {
            if (string.IsNullOrWhiteSpace(sp.TenSanPham))
            {
                ModelState.AddModelError("TenSanPham", "Tên sản phẩm không được để trống.");
            }
            if (giaBan <= 0)
            {
                ModelState.AddModelError("", "Giá bán sản phẩm phải lớn hơn 0 đ.");
            }
            if (sp.ApDungGioiHan && sp.SoLuongToiThieu.HasValue && sp.SoLuongToiDa.HasValue && sp.SoLuongToiThieu > sp.SoLuongToiDa)
            {
                ModelState.AddModelError("", "Số lượng mua tối thiểu không được lớn hơn số lượng tối đa.");
            }

            if (!ModelState.IsValid)
            {
                PopulateCatalogViewBags(sp.MaDanhMuc, sp.MaQuyCach);
                return View(sp);
            }

            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string savedPath = SaveProductImage(imageFile);
                if (!string.IsNullOrEmpty(savedPath))
                {
                    sp.HinhAnh = savedPath;
                }
            }

            if (string.IsNullOrWhiteSpace(sp.HinhAnh))
            {
                sp.HinhAnh = GetDefaultImageByCategory(sp.MaDanhMuc);
            }

            sp.MaQuyCach = (sp.MaQuyCach.HasValue && sp.MaQuyCach.Value > 0) ? sp.MaQuyCach : null;
            sp.TenQuyCach = ResolveSpecName(sp.MaQuyCach, sp.TenQuyCach);
            sp.SoLuongTon = 0; // Initial stock is formed strictly via Import Management
            sp.SoLuongToiThieu = sp.ApDungGioiHan ? sp.SoLuongToiThieu : null;
            sp.SoLuongToiDa = sp.ApDungGioiHan ? sp.SoLuongToiDa : null;
            sp.TrangThai = true;
            sp.NgayTao = DateTime.Now;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    db.SanPhams.Add(sp);
                    db.SaveChanges(); // get MaSanPham

                    db.GiaBans.Add(new GiaBan
                    {
                        MaSanPham = sp.MaSanPham,
                        Gia = giaBan,
                        TuNgay = DateTime.Now,
                        TrangThai = true
                    });

                    if (variantNames != null && variantNames.Length > 0)
                    {
                        for (int i = 0; i < variantNames.Length; i++)
                        {
                            string vName = variantNames[i]?.Trim();
                            if (string.IsNullOrWhiteSpace(vName)) continue;

                            string vSku = (variantSkus != null && i < variantSkus.Length) ? variantSkus[i]?.Trim() : "";
                            decimal vGiaBan = (variantPrices != null && i < variantPrices.Length && variantPrices[i] > 0) ? variantPrices[i] : giaBan;

                            db.BienTheSanPhams.Add(new BienTheSanPham
                            {
                                MaSanPham = sp.MaSanPham,
                                TenBienThe = vName,
                                MaSKU = string.IsNullOrWhiteSpace(vSku) ? $"SKU-{sp.MaSanPham}-{i + 1}" : vSku,
                                GiaNhap = 0m, // Formed via Import Management
                                GiaBan = vGiaBan,
                                SoLuongTon = 0, // Formed via Import Management
                                TrangThai = true,
                                NgayTao = DateTime.Now
                            });
                        }
                    }

                    SaveRetailConversions(sp.MaSanPham, sp.DonViTinh, sp.ChoPhepBanLe,
                        retailUnits, retailFactors, retailPrices, retailNotes, replaceExisting: false);

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = "Đã thêm sản phẩm '" + sp.TenSanPham + "' thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Lỗi khi lưu sản phẩm: " + ex.Message);
                    PopulateCatalogViewBags(sp.MaDanhMuc, sp.MaQuyCach);
                    return View(sp);
                }
            }
        }

        // GET: Admin/ProductManager/CreateBatch
        public ActionResult CreateBatch()
        {
            PopulateCatalogViewBags();
            return View();
        }

        // POST: Admin/ProductManager/CreateBatch
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateBatch(BatchProductCreateViewModel model)
        {
            if (model == null || model.Products == null || !model.Products.Any())
            {
                ModelState.AddModelError("", "Vui lòng thêm ít nhất 1 dòng sản phẩm.");
                PopulateCatalogViewBags();
                return View(model);
            }

            var validProducts = model.Products.Where(p => !string.IsNullOrWhiteSpace(p.TenSanPham) && p.MaDanhMuc > 0 && p.GiaBan > 0).ToList();
            if (!validProducts.Any())
            {
                ModelState.AddModelError("", "Không có sản phẩm hợp lệ để lưu. Vui lòng kiểm tra tên sản phẩm, danh mục và giá bán.");
                PopulateCatalogViewBags();
                return View(model);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    int count = 0;
                    int variantTotal = 0;
                    foreach (var item in validProducts)
                    {
                        int? specId = (item.MaQuyCach.HasValue && item.MaQuyCach.Value > 0) ? item.MaQuyCach : null;
                        string specName = ResolveSpecName(specId, item.QuyCach);

                        var sp = new SanPham
                        {
                            TenSanPham = item.TenSanPham.Trim(),
                            MaDanhMuc = item.MaDanhMuc,
                            DonViTinh = string.IsNullOrWhiteSpace(item.DonViTinh) ? "Cái" : item.DonViTinh.Trim(),
                            MaQuyCach = specId,
                            TenQuyCach = specName,
                            MoTa = string.IsNullOrWhiteSpace(item.MoTa)
                                ? (!string.IsNullOrEmpty(specName) ? "Quy cách: " + specName : "")
                                : item.MoTa.Trim(),
                            HinhAnh = string.IsNullOrWhiteSpace(item.HinhAnh) ? GetDefaultImageByCategory(item.MaDanhMuc) : item.HinhAnh.Trim(),
                            SoLuongTon = 0, // Stock starts at 0, updated via Import Management
                            ChoPhepBanLe = item.ChoPhepBanLe,
                            TrangThai = true,
                            NgayTao = DateTime.Now
                        };

                        db.SanPhams.Add(sp);
                        db.SaveChanges(); // get MaSanPham

                        db.GiaBans.Add(new GiaBan
                        {
                            MaSanPham = sp.MaSanPham,
                            Gia = item.GiaBan,
                            TuNgay = DateTime.Now,
                            TrangThai = true
                        });

                        if (!string.IsNullOrWhiteSpace(item.TenBienThe))
                        {
                            var rawVariants = item.TenBienThe
                                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                                .Select(x => x.Trim())
                                .Where(x => !string.IsNullOrEmpty(x))
                                .ToList();

                            int vIdx = 1;
                            foreach (var vName in rawVariants)
                            {
                                db.BienTheSanPhams.Add(new BienTheSanPham
                                {
                                    MaSanPham = sp.MaSanPham,
                                    TenBienThe = vName,
                                    MaSKU = !string.IsNullOrWhiteSpace(item.MaSKU) && rawVariants.Count == 1
                                        ? item.MaSKU.Trim()
                                        : $"SKU-{sp.MaSanPham}-{vIdx}",
                                    GiaNhap = 0m,
                                    GiaBan = (item.GiaBanBienThe.HasValue && item.GiaBanBienThe.Value > 0) ? item.GiaBanBienThe.Value : item.GiaBan,
                                    SoLuongTon = 0,
                                    TrangThai = true,
                                    NgayTao = DateTime.Now
                                });
                                vIdx++;
                                variantTotal++;
                            }
                        }

                        count++;
                    }
                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Đã thêm thành công {count} sản phẩm mới" + (variantTotal > 0 ? $" kèm {variantTotal} biến thể!" : "!");
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Lỗi khi lưu danh sách sản phẩm: " + ex.Message);
                    PopulateCatalogViewBags();
                    return View(model);
                }
            }
        }

        // GET: Admin/ProductManager/Edit/5
        public ActionResult Edit(int id)
        {
            var sp = db.SanPhams
                .Include(s => s.GiaBans)
                .Include(s => s.BienTheSanPhams)
                .FirstOrDefault(s => s.MaSanPham == id);
            if (sp == null)
            {
                return HttpNotFound();
            }

            var activeGia = sp.GiaBans.Where(g => g.TrangThai).OrderByDescending(g => g.TuNgay).FirstOrDefault();
            ViewBag.GiaBanHienTai = activeGia != null ? activeGia.Gia : 0;
            ViewBag.Variants = sp.BienTheSanPhams.Where(v => v.TrangThai).ToList();
            PopulateCatalogViewBags(sp.MaDanhMuc, sp.MaQuyCach, sp.MaSanPham);

            return View(sp);
        }

        // POST: Admin/ProductManager/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(SanPham sp, decimal giaBan, HttpPostedFileBase imageFile = null,
            int[] variantIds = null, string[] variantNames = null, string[] variantSkus = null, decimal[] variantPrices = null,
            string[] retailUnits = null, decimal[] retailFactors = null, decimal[] retailPrices = null, string[] retailNotes = null)
        {
            if (sp.ApDungGioiHan && sp.SoLuongToiThieu.HasValue && sp.SoLuongToiDa.HasValue && sp.SoLuongToiThieu > sp.SoLuongToiDa)
            {
                ModelState.AddModelError("", "Số lượng mua tối thiểu không được lớn hơn số lượng tối đa.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.GiaBanHienTai = giaBan;
                ViewBag.Variants = db.BienTheSanPhams.Where(v => v.MaSanPham == sp.MaSanPham && v.TrangThai).ToList();
                PopulateCatalogViewBags(sp.MaDanhMuc, sp.MaQuyCach, sp.MaSanPham);
                return View(sp);
            }

            var dbSp = db.SanPhams.Include(s => s.BienTheSanPhams).FirstOrDefault(s => s.MaSanPham == sp.MaSanPham);
            if (dbSp == null)
            {
                return HttpNotFound();
            }

            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string savedPath = SaveProductImage(imageFile);
                if (!string.IsNullOrEmpty(savedPath))
                {
                    sp.HinhAnh = savedPath;
                }
            }

            dbSp.TenSanPham = sp.TenSanPham;
            dbSp.DonViTinh = sp.DonViTinh;
            dbSp.MaQuyCach = (sp.MaQuyCach.HasValue && sp.MaQuyCach.Value > 0) ? sp.MaQuyCach : null;
            dbSp.TenQuyCach = ResolveSpecName(dbSp.MaQuyCach, sp.TenQuyCach);
            dbSp.MoTa = sp.MoTa;
            if (!string.IsNullOrWhiteSpace(sp.HinhAnh))
            {
                dbSp.HinhAnh = sp.HinhAnh.Trim();
            }
            else if (string.IsNullOrWhiteSpace(dbSp.HinhAnh))
            {
                dbSp.HinhAnh = GetDefaultImageByCategory(sp.MaDanhMuc);
            }
            dbSp.MaDanhMuc = sp.MaDanhMuc;
            dbSp.TrangThai = sp.TrangThai;
            dbSp.ChoPhepBanLe = sp.ChoPhepBanLe;
            dbSp.ApDungGioiHan = sp.ApDungGioiHan;
            dbSp.SoLuongToiThieu = sp.ApDungGioiHan ? sp.SoLuongToiThieu : null;
            dbSp.SoLuongToiDa = sp.ApDungGioiHan ? sp.SoLuongToiDa : null;

            // Update price if changed
            var activeGia = db.GiaBans.FirstOrDefault(g => g.MaSanPham == sp.MaSanPham && g.TrangThai);
            if (activeGia == null || activeGia.Gia != giaBan)
            {
                if (activeGia != null)
                {
                    activeGia.TrangThai = false;
                    activeGia.DenNgay = DateTime.Now;
                }
                db.GiaBans.Add(new GiaBan
                {
                    MaSanPham = sp.MaSanPham,
                    Gia = giaBan,
                    TuNgay = DateTime.Now,
                    TrangThai = true
                });
            }

            // Update or add variants (stock & import cost remain governed by Import Management)
            if (variantNames != null && variantNames.Length > 0)
            {
                for (int i = 0; i < variantNames.Length; i++)
                {
                    string vName = variantNames[i]?.Trim();
                    if (string.IsNullOrWhiteSpace(vName)) continue;

                    int vId = (variantIds != null && i < variantIds.Length) ? variantIds[i] : 0;
                    string vSku = (variantSkus != null && i < variantSkus.Length) ? variantSkus[i]?.Trim() : "";
                    decimal vGiaBan = (variantPrices != null && i < variantPrices.Length && variantPrices[i] > 0) ? variantPrices[i] : giaBan;

                    if (vId > 0)
                    {
                        var dbVariant = dbSp.BienTheSanPhams.FirstOrDefault(v => v.MaBienThe == vId);
                        if (dbVariant != null)
                        {
                            dbVariant.TenBienThe = vName;
                            dbVariant.MaSKU = vSku;
                            dbVariant.GiaBan = vGiaBan;
                            dbVariant.TrangThai = true;
                        }
                    }
                    else
                    {
                        db.BienTheSanPhams.Add(new BienTheSanPham
                        {
                            MaSanPham = sp.MaSanPham,
                            TenBienThe = vName,
                            MaSKU = string.IsNullOrWhiteSpace(vSku) ? $"SKU-{sp.MaSanPham}-{DateTime.Now.Ticks % 10000}" : vSku,
                            GiaNhap = 0m,
                            GiaBan = vGiaBan,
                            SoLuongTon = 0,
                            TrangThai = true,
                            NgayTao = DateTime.Now
                        });
                    }
                }
            }

            SaveRetailConversions(dbSp.MaSanPham, dbSp.DonViTinh, dbSp.ChoPhepBanLe,
                retailUnits, retailFactors, retailPrices, retailNotes, replaceExisting: true);

            db.SaveChanges();
            TempData["SuccessMessage"] = "Đã cập nhật sản phẩm '" + sp.TenSanPham + "' thành công!";
            return RedirectToAction("Index");
        }

        // ==========================================
        // AJAX ENDPOINTS FOR PRODUCT VARIANTS (PART 1)
        // ==========================================

        [HttpGet]
        public JsonResult GetVariantsJson(int id)
        {
            var variants = db.BienTheSanPhams
                .Where(v => v.MaSanPham == id && v.TrangThai)
                .OrderBy(v => v.MaBienThe)
                .Select(v => new
                {
                    v.MaBienThe,
                    v.MaSanPham,
                    v.TenBienThe,
                    v.MaSKU,
                    v.GiaNhap,
                    v.GiaBan,
                    v.SoLuongTon,
                    v.HinhAnh
                })
                .ToList();

            return Json(new { success = true, data = variants }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SaveVariantJson(int maSanPham, int? maBienThe, string tenBienThe, string maSku, decimal? giaNhap, decimal giaBan, int soLuongTon)
        {
            if (string.IsNullOrWhiteSpace(tenBienThe))
            {
                return Json(new { success = false, message = "Tên quy cách / biến thể không được để trống." });
            }
            if (giaBan <= 0)
            {
                return Json(new { success = false, message = "Giá bán của quy cách phải lớn hơn 0 đ." });
            }

            var sp = db.SanPhams.Find(maSanPham);
            if (sp == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm gốc." });
            }

            BienTheSanPham variant;
            if (maBienThe.HasValue && maBienThe.Value > 0)
            {
                variant = db.BienTheSanPhams.FirstOrDefault(v => v.MaBienThe == maBienThe.Value && v.MaSanPham == maSanPham);
                if (variant == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy biến thể." });
                }
                variant.TenBienThe = tenBienThe.Trim();
                variant.MaSKU = string.IsNullOrWhiteSpace(maSku) ? variant.MaSKU : maSku.Trim();
                variant.GiaNhap = giaNhap ?? 0;
                variant.GiaBan = giaBan;
                variant.SoLuongTon = Math.Max(0, soLuongTon);
                variant.TrangThai = true;
            }
            else
            {
                variant = new BienTheSanPham
                {
                    MaSanPham = maSanPham,
                    TenBienThe = tenBienThe.Trim(),
                    MaSKU = string.IsNullOrWhiteSpace(maSku) ? $"SKU-{maSanPham}-{DateTime.Now.Ticks % 10000}" : maSku.Trim(),
                    GiaNhap = giaNhap ?? 0,
                    GiaBan = giaBan,
                    SoLuongTon = Math.Max(0, soLuongTon),
                    TrangThai = true,
                    NgayTao = DateTime.Now
                };
                db.BienTheSanPhams.Add(variant);
            }

            db.SaveChanges();

            // Recalculate total product stock
            var allVariants = db.BienTheSanPhams.Where(v => v.MaSanPham == maSanPham && v.TrangThai).ToList();
            if (allVariants.Any())
            {
                sp.SoLuongTon = allVariants.Sum(v => v.SoLuongTon);
                db.SaveChanges();
            }

            return Json(new
            {
                success = true,
                message = "Đã lưu quy cách sản phẩm thành công!",
                variant = new
                {
                    variant.MaBienThe,
                    variant.MaSanPham,
                    variant.TenBienThe,
                    variant.MaSKU,
                    variant.GiaNhap,
                    variant.GiaBan,
                    variant.SoLuongTon
                },
                totalStock = sp.SoLuongTon
            });
        }

        [HttpPost]
        public JsonResult DeleteVariantJson(int id)
        {
            var variant = db.BienTheSanPhams.Find(id);
            if (variant == null)
            {
                return Json(new { success = false, message = "Không tìm thấy biến thể cần xóa." });
            }

            int spId = variant.MaSanPham;
            // Soft delete
            variant.TrangThai = false;
            db.SaveChanges();

            var sp = db.SanPhams.Find(spId);
            if (sp != null)
            {
                var remaining = db.BienTheSanPhams.Where(v => v.MaSanPham == spId && v.TrangThai).ToList();
                if (remaining.Any())
                {
                    sp.SoLuongTon = remaining.Sum(v => v.SoLuongTon);
                    db.SaveChanges();
                }
            }

            return Json(new { success = true, message = "Đã xóa quy cách sản phẩm thành công." });
        }

        // POST: Admin/ProductManager/QuickCreateJson (Part 1: Quick Add Product Modal)
        [HttpPost]
        public JsonResult QuickCreateJson(string tenSanPham, int maDanhMuc, string donViTinh, decimal giaBan,
            int? maQuyCach = null, string tenQuyCach = null, bool choPhepBanLe = true,
            string hinhAnh = null, string moTa = null,
            string[] variantNames = null, string[] variantSkus = null, decimal[] variantPrices = null)
        {
            if (string.IsNullOrWhiteSpace(tenSanPham))
            {
                return Json(new { success = false, message = "Vui lòng nhập tên sản phẩm vật liệu." });
            }
            if (maDanhMuc <= 0)
            {
                return Json(new { success = false, message = "Vui lòng chọn danh mục sản phẩm." });
            }
            if (giaBan <= 0)
            {
                return Json(new { success = false, message = "Giá bán niêm yết phải lớn hơn 0 đ." });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    int? resolvedSpecId = (maQuyCach.HasValue && maQuyCach.Value > 0) ? maQuyCach : null;
                    string resolvedSpecName = ResolveSpecName(resolvedSpecId, tenQuyCach);

                    var sp = new SanPham
                    {
                        TenSanPham = tenSanPham.Trim(),
                        MaDanhMuc = maDanhMuc,
                        DonViTinh = string.IsNullOrWhiteSpace(donViTinh) ? "Cái" : donViTinh.Trim(),
                        MaQuyCach = resolvedSpecId,
                        TenQuyCach = resolvedSpecName,
                        SoLuongTon = 0, // Initial stock starts at 0, formed via Import Management
                        ChoPhepBanLe = choPhepBanLe,
                        HinhAnh = string.IsNullOrWhiteSpace(hinhAnh) ? GetDefaultImageByCategory(maDanhMuc) : hinhAnh.Trim(),
                        MoTa = string.IsNullOrWhiteSpace(moTa)
                            ? (!string.IsNullOrEmpty(resolvedSpecName) ? "Quy cách: " + resolvedSpecName : "")
                            : moTa.Trim(),
                        TrangThai = true,
                        NgayTao = DateTime.Now
                    };

                    db.SanPhams.Add(sp);
                    db.SaveChanges(); // get MaSanPham

                    // Add price
                    db.GiaBans.Add(new GiaBan
                    {
                        MaSanPham = sp.MaSanPham,
                        Gia = giaBan,
                        TuNgay = DateTime.Now,
                        TrangThai = true
                    });

                    // Add variants if any
                    int variantCount = 0;
                    if (variantNames != null && variantNames.Length > 0)
                    {
                        for (int i = 0; i < variantNames.Length; i++)
                        {
                            string vName = variantNames[i]?.Trim();
                            if (!string.IsNullOrWhiteSpace(vName))
                            {
                                string vSku = (variantSkus != null && i < variantSkus.Length) ? variantSkus[i]?.Trim() : "";
                                decimal vGiaBan = (variantPrices != null && i < variantPrices.Length && variantPrices[i] > 0) ? variantPrices[i] : giaBan;

                                db.BienTheSanPhams.Add(new BienTheSanPham
                                {
                                    MaSanPham = sp.MaSanPham,
                                    TenBienThe = vName,
                                    MaSKU = string.IsNullOrWhiteSpace(vSku) ? $"SKU-{sp.MaSanPham}-{i + 1}" : vSku,
                                    GiaNhap = 0m,
                                    GiaBan = vGiaBan,
                                    SoLuongTon = 0,
                                    TrangThai = true,
                                    NgayTao = DateTime.Now
                                });
                                variantCount++;
                            }
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return Json(new
                    {
                        success = true,
                        message = $"Đã thêm thành công sản phẩm '{sp.TenSanPham}'" + (variantCount > 0 ? $" kèm {variantCount} biến thể!" : "!"),
                        productId = sp.MaSanPham,
                        productName = sp.TenSanPham,
                        unit = sp.DonViTinh,
                        price = giaBan,
                        stock = 0
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "Lỗi khi lưu sản phẩm: " + ex.Message });
                }
            }
        }

        // ==========================================
        // DAILY INVENTORY MOVEMENT & ANALYTICS (PART 2)
        // ==========================================

        // GET: Admin/ProductManager/InventoryMovement
        public ActionResult InventoryMovement(string timeFilter, DateTime? date, DateTime? fromDate, DateTime? toDate, int? categoryId, string search)
        {
            DateTime today = DateTime.Today;
            DateTime actualFromDate;
            DateTime actualToDate;
            string resolvedFilter = (timeFilter ?? "").Trim().ToLower();

            if (string.IsNullOrEmpty(resolvedFilter))
            {
                if (date.HasValue)
                {
                    if (date.Value.Date == today) resolvedFilter = "today";
                    else if (date.Value.Date == today.AddDays(-1)) resolvedFilter = "yesterday";
                    else resolvedFilter = "custom";
                }
                else if (fromDate.HasValue || toDate.HasValue)
                {
                    resolvedFilter = "custom";
                }
                else
                {
                    resolvedFilter = "today";
                }
            }

            string filterTitle;
            int chartDays = 7;
            DateTime chartEndDate = today;

            switch (resolvedFilter)
            {
                case "yesterday":
                    actualFromDate = today.AddDays(-1);
                    actualToDate = today.AddDays(-1);
                    filterTitle = "Hôm qua (" + actualFromDate.ToString("dd/MM/yyyy") + ")";
                    chartEndDate = actualToDate;
                    chartDays = 7;
                    break;

                case "7days":
                    actualFromDate = today.AddDays(-6);
                    actualToDate = today;
                    filterTitle = "7 ngày qua (" + actualFromDate.ToString("dd/MM") + " - " + actualToDate.ToString("dd/MM/yyyy") + ")";
                    chartEndDate = today;
                    chartDays = 7;
                    break;

                case "thismonth":
                    actualFromDate = new DateTime(today.Year, today.Month, 1);
                    actualToDate = today;
                    filterTitle = "Tháng này (" + actualFromDate.ToString("dd/MM") + " - " + actualToDate.ToString("dd/MM/yyyy") + ")";
                    chartEndDate = today;
                    chartDays = (today - actualFromDate).Days + 1;
                    break;

                case "custom":
                    actualFromDate = (fromDate ?? date ?? today).Date;
                    actualToDate = (toDate ?? date ?? today).Date;
                    if (actualFromDate > actualToDate)
                    {
                        var tmp = actualFromDate; actualFromDate = actualToDate; actualToDate = tmp;
                    }
                    filterTitle = (actualFromDate == actualToDate)
                        ? "Ngày " + actualFromDate.ToString("dd/MM/yyyy")
                        : "Từ " + actualFromDate.ToString("dd/MM") + " đến " + actualToDate.ToString("dd/MM/yyyy");
                    chartEndDate = actualToDate;
                    chartDays = Math.Min(31, Math.Max(7, (actualToDate - actualFromDate).Days + 1));
                    break;

                case "today":
                default:
                    resolvedFilter = "today";
                    actualFromDate = today;
                    actualToDate = today;
                    filterTitle = "Hôm nay (" + today.ToString("dd/MM/yyyy") + ")";
                    chartEndDate = today;
                    chartDays = 7;
                    break;
            }

            var query = db.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.BienTheSanPhams)
                .Where(s => s.TrangThai)
                .AsQueryable();

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(s => s.MaDanhMuc == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim().ToLower();
                query = query.Where(s => s.TenSanPham.ToLower().Contains(kw) || s.DonViTinh.ToLower().Contains(kw));
            }

            var products = query.OrderBy(s => s.MaSanPham).ToList();

            // 1. All recorded movements in the period [actualFromDate, actualToDate]
            var periodMovements = db.BienDongTonKhos
                .Where(b => DbFunctions.TruncateTime(b.Ngay) >= actualFromDate && DbFunctions.TruncateTime(b.Ngay) <= actualToDate)
                .ToList();

            // 2. All live imports in the period
            var periodImports = db.ChiTietPhieuNhaps
                .Include(c => c.PhieuNhap)
                .Where(c => DbFunctions.TruncateTime(c.PhieuNhap.NgayNhap) >= actualFromDate && DbFunctions.TruncateTime(c.PhieuNhap.NgayNhap) <= actualToDate)
                .ToList();

            // 3. All live exports in the period
            var periodExports = db.ChiTietDonHangs
                .Include(c => c.DonHang)
                .Where(c => DbFunctions.TruncateTime(c.DonHang.NgayDat) >= actualFromDate && DbFunctions.TruncateTime(c.DonHang.NgayDat) <= actualToDate && c.DonHang.DaTruKho)
                .ToList();

            // 4. If actualToDate < today, movements strictly after period to accurately reconstruct historical closing stock
            var importsAfter = (actualToDate < today)
                ? db.ChiTietPhieuNhaps.Where(c => DbFunctions.TruncateTime(c.PhieuNhap.NgayNhap) > actualToDate).ToList()
                : new List<ChiTietPhieuNhap>();

            var exportsAfter = (actualToDate < today)
                ? db.ChiTietDonHangs.Where(c => DbFunctions.TruncateTime(c.DonHang.NgayDat) > actualToDate && c.DonHang.DaTruKho).ToList()
                : new List<ChiTietDonHang>();

            var reportItems = new List<InventoryMovementItemViewModel>();
            int totalTonDau = 0;
            int totalNhap = 0;
            int totalXuat = 0;
            int totalTonCuoi = 0;

            foreach (var p in products)
            {
                int nhapLive = periodImports.Where(c => c.MaSanPham == p.MaSanPham).Sum(c => c.SoLuong);
                int nhapRec = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == null).Sum(b => b.NhapTrongNgay);
                int nhap = Math.Max(nhapLive, nhapRec);

                int xuatLive = periodExports.Where(c => c.MaSanPham == p.MaSanPham).Sum(c => c.SoLuong);
                int xuatRec = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == null).Sum(b => b.XuatTrongNgay);
                int xuat = Math.Max(xuatLive, xuatRec);

                int tonCuoi;
                if (actualToDate >= today)
                {
                    tonCuoi = p.SoLuongTon;
                }
                else
                {
                    var recAtToDate = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == null && b.Ngay.Date == actualToDate.Date).OrderByDescending(b => b.MaBienDong).FirstOrDefault();
                    if (recAtToDate != null)
                    {
                        tonCuoi = recAtToDate.TonCuoiNgay;
                    }
                    else
                    {
                        int nAfter = importsAfter.Where(c => c.MaSanPham == p.MaSanPham).Sum(c => c.SoLuong);
                        int xAfter = exportsAfter.Where(c => c.MaSanPham == p.MaSanPham).Sum(c => c.SoLuong);
                        tonCuoi = Math.Max(0, p.SoLuongTon - nAfter + xAfter);
                    }
                }

                var recAtFromDate = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == null && b.Ngay.Date == actualFromDate.Date).OrderBy(b => b.MaBienDong).FirstOrDefault();
                int tonDau = (recAtFromDate != null) ? recAtFromDate.TonDauNgay : Math.Max(0, tonCuoi - nhap + xuat);
                tonCuoi = tonDau + nhap - xuat;

                totalTonDau += tonDau;
                totalNhap += nhap;
                totalXuat += xuat;
                totalTonCuoi += tonCuoi;

                var item = new InventoryMovementItemViewModel
                {
                    MaSanPham = p.MaSanPham,
                    TenSanPham = p.TenSanPham,
                    TenDanhMuc = p.DanhMuc?.TenDanhMuc ?? "",
                    DonViTinh = p.DonViTinh,
                    TonDauNgay = tonDau,
                    NhapTrongNgay = nhap,
                    XuatTrongNgay = xuat,
                    BienDongRong = nhap - xuat,
                    TonCuoiNgay = tonCuoi,
                    Variants = new List<InventoryMovementVariantViewModel>()
                };

                foreach (var v in p.BienTheSanPhams.Where(bt => bt.TrangThai))
                {
                    int vNhapLive = periodImports.Where(c => c.MaSanPham == p.MaSanPham && c.MaBienThe == v.MaBienThe).Sum(c => c.SoLuong);
                    int vNhapRec = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == v.MaBienThe).Sum(b => b.NhapTrongNgay);
                    int vNhap = Math.Max(vNhapLive, vNhapRec);

                    int vXuatLive = periodExports.Where(c => c.MaSanPham == p.MaSanPham && c.MaBienThe == v.MaBienThe).Sum(c => c.SoLuong);
                    int vXuatRec = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == v.MaBienThe).Sum(b => b.XuatTrongNgay);
                    int vXuat = Math.Max(vXuatLive, vXuatRec);

                    int vTonCuoi;
                    if (actualToDate >= today)
                    {
                        vTonCuoi = v.SoLuongTon;
                    }
                    else
                    {
                        var vRecAtToDate = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == v.MaBienThe && b.Ngay.Date == actualToDate.Date).OrderByDescending(b => b.MaBienDong).FirstOrDefault();
                        vTonCuoi = vRecAtToDate != null ? vRecAtToDate.TonCuoiNgay : v.SoLuongTon;
                    }

                    var vRecAtFromDate = periodMovements.Where(b => b.MaSanPham == p.MaSanPham && b.MaBienThe == v.MaBienThe && b.Ngay.Date == actualFromDate.Date).OrderBy(b => b.MaBienDong).FirstOrDefault();
                    int vTonDau = (vRecAtFromDate != null) ? vRecAtFromDate.TonDauNgay : Math.Max(0, vTonCuoi - vNhap + vXuat);
                    vTonCuoi = vTonDau + vNhap - vXuat;

                    item.Variants.Add(new InventoryMovementVariantViewModel
                    {
                        MaBienThe = v.MaBienThe,
                        TenBienThe = v.TenBienThe,
                        MaSKU = v.MaSKU,
                        TonDauNgay = vTonDau,
                        NhapTrongNgay = vNhap,
                        XuatTrongNgay = vXuat,
                        BienDongRong = vNhap - vXuat,
                        TonCuoiNgay = vTonCuoi
                    });
                }

                reportItems.Add(item);
            }

            // Historical chart data
            var chartLabels = new List<string>();
            var chartImports = new List<int>();
            var chartExports = new List<int>();
            var chartClosing = new List<int>();
            var chartRevenues = new List<decimal>();

            DateTime chartStart = chartEndDate.AddDays(-(chartDays - 1));
            for (var d = chartStart; d <= chartEndDate; d = d.AddDays(1))
            {
                chartLabels.Add(d.ToString("dd/MM"));

                var recs = db.BienDongTonKhos.Where(b => DbFunctions.TruncateTime(b.Ngay) == d && b.MaBienThe == null).ToList();
                int dNhap = recs.Sum(r => r.NhapTrongNgay);
                int dXuat = recs.Sum(r => r.XuatTrongNgay);
                int dTon = recs.Any() ? recs.Sum(r => r.TonCuoiNgay) : totalTonCuoi;

                if (dNhap == 0 && dXuat == 0)
                {
                    dNhap = db.ChiTietPhieuNhaps.Where(c => DbFunctions.TruncateTime(c.PhieuNhap.NgayNhap) == d).Sum(c => (int?)c.SoLuong) ?? 0;
                    dXuat = db.ChiTietDonHangs.Where(c => DbFunctions.TruncateTime(c.DonHang.NgayDat) == d && c.DonHang.DaTruKho).Sum(c => (int?)c.SoLuong) ?? 0;
                }

                decimal dRev = db.DonHangs.Where(o => DbFunctions.TruncateTime(o.NgayDat) == d && o.TrangThai != "Đã hủy").Sum(o => (decimal?)o.TongTien) ?? 0;

                chartImports.Add(dNhap);
                chartExports.Add(dXuat);
                chartClosing.Add(dTon);
                chartRevenues.Add(dRev);
            }

            ViewBag.TimeFilter = resolvedFilter;
            ViewBag.FilterTitle = filterTitle;
            ViewBag.IsPeriod = (actualFromDate != actualToDate);
            ViewBag.FromDate = actualFromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = actualToDate.ToString("yyyy-MM-dd");
            ViewBag.SelectedDate = actualFromDate.ToString("yyyy-MM-dd");

            ViewBag.Categories = db.DanhMucs.Where(d => d.TrangThai).ToList();
            ViewBag.CurrentCategory = categoryId;
            ViewBag.CurrentSearch = search;

            ViewBag.TotalTonDau = totalTonDau;
            ViewBag.TotalNhap = totalNhap;
            ViewBag.TotalXuat = totalXuat;
            ViewBag.TotalBienDong = totalNhap - totalXuat;
            ViewBag.TotalTonCuoi = totalTonCuoi;

            ViewBag.ChartLabels = chartLabels;
            ViewBag.ChartImports = chartImports;
            ViewBag.ChartExports = chartExports;
            ViewBag.ChartClosing = chartClosing;
            ViewBag.ChartRevenues = chartRevenues;

            return View(reportItems);
        }

        // GET: Admin/ProductManager/GetInventoryMovementChartJson
        [HttpGet]
        public JsonResult GetInventoryMovementChartJson(string timeFilter = "today", int days = 7, string fromDate = null, string toDate = null)
        {
            DateTime today = DateTime.Today;
            DateTime chartEnd = today;
            int chartDays = days;

            if (string.Equals(timeFilter, "yesterday", StringComparison.OrdinalIgnoreCase))
            {
                chartEnd = today.AddDays(-1);
                chartDays = 7;
            }
            else if (string.Equals(timeFilter, "7days", StringComparison.OrdinalIgnoreCase))
            {
                chartEnd = today;
                chartDays = 7;
            }
            else if (string.Equals(timeFilter, "thismonth", StringComparison.OrdinalIgnoreCase))
            {
                DateTime startMonth = new DateTime(today.Year, today.Month, 1);
                chartEnd = today;
                chartDays = (today - startMonth).Days + 1;
            }
            else if (string.Equals(timeFilter, "custom", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
            {
                if (DateTime.TryParse(fromDate, out DateTime f) && DateTime.TryParse(toDate, out DateTime t))
                {
                    chartEnd = t;
                    chartDays = Math.Min(31, Math.Max(1, (t - f).Days + 1));
                }
            }

            if (chartDays <= 0 || chartDays > 31) chartDays = 7;

            var chartLabels = new List<string>();
            var chartImports = new List<int>();
            var chartExports = new List<int>();
            var chartClosing = new List<int>();
            var chartRevenues = new List<decimal>();

            DateTime chartStart = chartEnd.AddDays(-(chartDays - 1));
            for (var d = chartStart; d <= chartEnd; d = d.AddDays(1))
            {
                chartLabels.Add(d.ToString("dd/MM"));

                var recs = db.BienDongTonKhos.Where(b => DbFunctions.TruncateTime(b.Ngay) == d && b.MaBienThe == null).ToList();
                int dNhap = recs.Sum(r => r.NhapTrongNgay);
                int dXuat = recs.Sum(r => r.XuatTrongNgay);
                int dTon = recs.Any() ? recs.Sum(r => r.TonCuoiNgay) : 0;

                if (dNhap == 0 && dXuat == 0)
                {
                    dNhap = db.ChiTietPhieuNhaps.Where(c => DbFunctions.TruncateTime(c.PhieuNhap.NgayNhap) == d).Sum(c => (int?)c.SoLuong) ?? 0;
                    dXuat = db.ChiTietDonHangs.Where(c => DbFunctions.TruncateTime(c.DonHang.NgayDat) == d && c.DonHang.DaTruKho).Sum(c => (int?)c.SoLuong) ?? 0;
                }

                decimal dRev = db.DonHangs.Where(o => DbFunctions.TruncateTime(o.NgayDat) == d && o.TrangThai != "Đã hủy").Sum(o => (decimal?)o.TongTien) ?? 0;

                chartImports.Add(dNhap);
                chartExports.Add(dXuat);
                chartClosing.Add(dTon);
                chartRevenues.Add(dRev);
            }

            return Json(new
            {
                success = true,
                labels = chartLabels,
                imports = chartImports,
                exports = chartExports,
                closing = chartClosing,
                revenues = chartRevenues
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/ProductManager/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(int id)
        {
            var sp = db.SanPhams.Find(id);
            if (sp == null)
            {
                return HttpNotFound();
            }

            sp.TrangThai = !sp.TrangThai;
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã " + (sp.TrangThai ? "hiện" : "ẩn") + " sản phẩm '" + sp.TenSanPham + "'";
            return RedirectToAction("Index");
        }

        // POST: Admin/ProductManager/Delete/5 (STRICTLY ADMIN ONLY)
        [HttpPost]
        [VLXDAuthorize(Roles = "ADMIN")]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var sp = db.SanPhams.Find(id);
            if (sp == null)
            {
                return HttpNotFound();
            }

            // Check if product has orders
            if (db.ChiTietDonHangs.Any(c => c.MaSanPham == id))
            {
                sp.TrangThai = false; // Soft delete if orders exist
                db.SaveChanges();
                TempData["SuccessMessage"] = "Sản phẩm đã phát sinh đơn hàng nên đã chuyển sang trạng thái Ẩn/Ngừng bán.";
                return RedirectToAction("Index");
            }

            db.SanPhams.Remove(sp);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã xóa vĩnh viễn sản phẩm khỏi hệ thống.";
            return RedirectToAction("Index");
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
