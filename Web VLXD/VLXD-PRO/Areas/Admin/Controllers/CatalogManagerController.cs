using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,SALES,EMPLOYEE")]
    public class CatalogManagerController : Controller
    {
        private readonly VLXDContext db = new VLXDContext();

        // GET: Admin/CatalogManager
        public ActionResult Index(string tab = "categories", string search = "", int? categoryId = null)
        {
            string normalizedTab = (tab ?? "categories").Trim().ToLowerInvariant();
            if (normalizedTab != "categories" && normalizedTab != "specs" && normalizedTab != "units")
            {
                normalizedTab = "categories";
            }

            string kw = (search ?? "").Trim().ToLowerInvariant();

            var categoriesQuery = db.DanhMucs.AsQueryable();
            var specsQuery = db.QuyCachKyThuats.Include(q => q.DanhMuc).AsQueryable();
            var unitsQuery = db.DonViTinhs.AsQueryable();

            if (!string.IsNullOrEmpty(kw))
            {
                categoriesQuery = categoriesQuery.Where(c => c.TenDanhMuc.ToLower().Contains(kw) || (c.MoTa != null && c.MoTa.ToLower().Contains(kw)));
                specsQuery = specsQuery.Where(s => s.TenQuyCach.ToLower().Contains(kw) || (s.MoTa != null && s.MoTa.ToLower().Contains(kw)));
                unitsQuery = unitsQuery.Where(u => u.TenDonVi.ToLower().Contains(kw) || (u.MoTa != null && u.MoTa.ToLower().Contains(kw)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                specsQuery = specsQuery.Where(s => s.MaDanhMuc == categoryId.Value);
            }

            var vm = new CatalogManagementViewModel
            {
                ActiveTab = normalizedTab,
                Search = search,
                FilterCategoryId = categoryId,
                Categories = categoriesQuery.OrderBy(c => c.MaDanhMuc).ToList(),
                Specs = specsQuery.OrderBy(s => s.MaDanhMuc ?? 9999).ThenBy(s => s.TenQuyCach).ToList(),
                Units = unitsQuery.OrderBy(u => u.TenDonVi).ToList(),
                CategoryProductCounts = db.SanPhams
                    .GroupBy(s => s.MaDanhMuc)
                    .ToDictionary(g => g.Key, g => g.Count()),
                SpecProductCounts = db.SanPhams
                    .Where(s => s.MaQuyCach.HasValue)
                    .GroupBy(s => s.MaQuyCach.Value)
                    .ToDictionary(g => g.Key, g => g.Count()),
                UnitProductCounts = db.SanPhams
                    .Where(s => s.DonViTinh != null)
                    .ToList()
                    .GroupBy(s => s.DonViTinh.Trim().ToLowerInvariant())
                    .ToDictionary(g => g.Key, g => g.Count())
            };

            ViewBag.AllCategories = db.DanhMucs.OrderBy(c => c.TenDanhMuc).ToList();
            return View(vm);
        }

        #region Category CRUD (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveCategory(int maDanhMuc, string tenDanhMuc, string moTa, bool trangThai = true)
        {
            var result = SaveCategoryInternal(maDanhMuc, tenDanhMuc, moTa, trangThai);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index", new { tab = "categories" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleCategory(int id)
        {
            var item = db.DanhMucs.Find(id);
            if (item == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy loại sản phẩm.";
                return RedirectToAction("Index", new { tab = "categories" });
            }

            item.TrangThai = !item.TrangThai;
            db.SaveChanges();
            TempData["SuccessMessage"] = (item.TrangThai ? "Đã kích hoạt" : "Đã tạm ngừng") + $" loại sản phẩm '{item.TenDanhMuc}'.";
            return RedirectToAction("Index", new { tab = "categories" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteCategory(int id)
        {
            var result = DeleteCategoryInternal(id);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index", new { tab = "categories" });
        }
        #endregion

        #region Specification CRUD (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveSpec(int maQuyCach, int? maDanhMuc, string tenQuyCach, string moTa, bool trangThai = true)
        {
            var result = SaveSpecInternal(maQuyCach, maDanhMuc, tenQuyCach, moTa, trangThai);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index", new { tab = "specs" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleSpec(int id)
        {
            var item = db.QuyCachKyThuats.Find(id);
            if (item == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy quy cách kỹ thuật.";
                return RedirectToAction("Index", new { tab = "specs" });
            }

            item.TrangThai = !item.TrangThai;
            db.SaveChanges();
            TempData["SuccessMessage"] = (item.TrangThai ? "Đã bật" : "Đã ẩn") + $" quy cách '{item.TenQuyCach}'.";
            return RedirectToAction("Index", new { tab = "specs" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteSpec(int id)
        {
            var result = DeleteSpecInternal(id);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index", new { tab = "specs" });
        }
        #endregion

        #region Unit CRUD (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveUnit(int maDonVi, string tenDonVi, string moTa, bool trangThai = true)
        {
            var result = SaveUnitInternal(maDonVi, tenDonVi, moTa, trangThai);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index", new { tab = "units" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleUnit(int id)
        {
            var item = db.DonViTinhs.Find(id);
            if (item == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn vị tính.";
                return RedirectToAction("Index", new { tab = "units" });
            }

            item.TrangThai = !item.TrangThai;
            db.SaveChanges();
            TempData["SuccessMessage"] = (item.TrangThai ? "Đã kích hoạt" : "Đã ẩn") + $" đơn vị tính '{item.TenDonVi}'.";
            return RedirectToAction("Index", new { tab = "units" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteUnit(int id)
        {
            var result = DeleteUnitInternal(id);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index", new { tab = "units" });
        }
        #endregion

        #region AJAX JSON Endpoints (For Inline Quick-CRUD in Product Forms)
        [HttpGet]
        public JsonResult GetCatalogBootstrapJson()
        {
            return Json(new
            {
                success = true,
                categories = GetActiveCategoriesDto(),
                specs = GetActiveSpecsDto(),
                units = GetActiveUnitsDto()
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SaveCategoryJson(int? maDanhMuc, string tenDanhMuc, string moTa = null)
        {
            var res = SaveCategoryInternal(maDanhMuc ?? 0, tenDanhMuc, moTa, true);
            if (!res.Success)
            {
                return Json(new { success = false, message = res.Message });
            }

            return Json(new
            {
                success = true,
                message = res.Message,
                item = res.ItemDto,
                categories = GetActiveCategoriesDto()
            });
        }

        [HttpPost]
        public JsonResult DeleteCategoryJson(int id)
        {
            var res = DeleteCategoryInternal(id);
            if (!res.Success)
            {
                return Json(new { success = false, message = res.Message });
            }

            return Json(new
            {
                success = true,
                message = res.Message,
                categories = GetActiveCategoriesDto()
            });
        }

        [HttpPost]
        public JsonResult SaveSpecJson(int? maQuyCach, int? maDanhMuc, string tenQuyCach, string moTa = null)
        {
            var res = SaveSpecInternal(maQuyCach ?? 0, maDanhMuc, tenQuyCach, moTa, true);
            if (!res.Success)
            {
                return Json(new { success = false, message = res.Message });
            }

            return Json(new
            {
                success = true,
                message = res.Message,
                item = res.ItemDto,
                specs = GetActiveSpecsDto()
            });
        }

        [HttpPost]
        public JsonResult DeleteSpecJson(int id)
        {
            var res = DeleteSpecInternal(id);
            if (!res.Success)
            {
                return Json(new { success = false, message = res.Message });
            }

            return Json(new
            {
                success = true,
                message = res.Message,
                specs = GetActiveSpecsDto()
            });
        }

        [HttpPost]
        public JsonResult SaveUnitJson(int? maDonVi, string tenDonVi, string moTa = null)
        {
            var res = SaveUnitInternal(maDonVi ?? 0, tenDonVi, moTa, true);
            if (!res.Success)
            {
                return Json(new { success = false, message = res.Message });
            }

            return Json(new
            {
                success = true,
                message = res.Message,
                item = res.ItemDto,
                units = GetActiveUnitsDto()
            });
        }

        [HttpPost]
        public JsonResult DeleteUnitJson(int id)
        {
            var res = DeleteUnitInternal(id);
            if (!res.Success)
            {
                return Json(new { success = false, message = res.Message });
            }

            return Json(new
            {
                success = true,
                message = res.Message,
                units = GetActiveUnitsDto()
            });
        }
        #endregion

        #region Shared Internal Logic (DRY)
        private sealed class OpResult
        {
            public bool Success { get; set; }
            public string Message { get; set; }
            public CatalogOptionDto ItemDto { get; set; }
        }

        private OpResult SaveCategoryInternal(int maDanhMuc, string tenDanhMuc, string moTa, bool trangThai)
        {
            string name = (tenDanhMuc ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                return new OpResult { Success = false, Message = "Tên loại sản phẩm không được để trống." };
            }

            string normalized = name.ToLowerInvariant();
            bool duplicate = db.DanhMucs.Any(c => c.MaDanhMuc != maDanhMuc && c.TenDanhMuc.ToLower() == normalized);
            if (duplicate)
            {
                return new OpResult { Success = false, Message = $"Loại sản phẩm '{name}' đã tồn tại." };
            }

            DanhMuc entity;
            if (maDanhMuc > 0)
            {
                entity = db.DanhMucs.Find(maDanhMuc);
                if (entity == null)
                {
                    return new OpResult { Success = false, Message = "Không tìm thấy loại sản phẩm cần sửa." };
                }
                entity.TenDanhMuc = name;
                entity.MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
                entity.TrangThai = trangThai;
            }
            else
            {
                entity = new DanhMuc
                {
                    TenDanhMuc = name,
                    MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
                    HinhAnh = "/Content/images/category/default.jpg",
                    TrangThai = trangThai
                };
                db.DanhMucs.Add(entity);
            }

            db.SaveChanges();
            return new OpResult
            {
                Success = true,
                Message = maDanhMuc > 0 ? $"Đã cập nhật loại sản phẩm '{entity.TenDanhMuc}'." : $"Đã thêm loại sản phẩm '{entity.TenDanhMuc}'.",
                ItemDto = new CatalogOptionDto
                {
                    Id = entity.MaDanhMuc,
                    Name = entity.TenDanhMuc,
                    Description = entity.MoTa,
                    IsActive = entity.TrangThai
                }
            };
        }

        private OpResult DeleteCategoryInternal(int id)
        {
            var entity = db.DanhMucs.Find(id);
            if (entity == null)
            {
                return new OpResult { Success = false, Message = "Không tìm thấy loại sản phẩm." };
            }

            int productCount = db.SanPhams.Count(s => s.MaDanhMuc == id);
            int specCount = db.QuyCachKyThuats.Count(q => q.MaDanhMuc == id);
            int promoCount = db.KhuyenMais.Count(k => k.MaDanhMucApDung == id);
            if (productCount > 0 || specCount > 0 || promoCount > 0)
            {
                return new OpResult
                {
                    Success = false,
                    Message = $"Không thể xóa '{entity.TenDanhMuc}' vì đang liên kết với {productCount} sản phẩm, {specCount} quy cách và {promoCount} khuyến mãi. Bạn có thể chuyển sang 'Ngừng hoạt động'."
                };
            }

            string removedName = entity.TenDanhMuc;
            db.DanhMucs.Remove(entity);
            db.SaveChanges();
            return new OpResult { Success = true, Message = $"Đã xóa loại sản phẩm '{removedName}'." };
        }

        private OpResult SaveSpecInternal(int maQuyCach, int? maDanhMuc, string tenQuyCach, string moTa, bool trangThai)
        {
            string name = (tenQuyCach ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                return new OpResult { Success = false, Message = "Tên quy cách kỹ thuật không được để trống." };
            }

            int? catId = (maDanhMuc.HasValue && maDanhMuc.Value > 0) ? maDanhMuc : null;
            string normalized = name.ToLowerInvariant();
            bool duplicate = db.QuyCachKyThuats.Any(q =>
                q.MaQuyCach != maQuyCach &&
                q.MaDanhMuc == catId &&
                q.TenQuyCach.ToLower() == normalized);

            if (duplicate)
            {
                return new OpResult { Success = false, Message = $"Quy cách '{name}' đã tồn tại trong nhóm danh mục này." };
            }

            QuyCachKyThuat entity;
            if (maQuyCach > 0)
            {
                entity = db.QuyCachKyThuats.Find(maQuyCach);
                if (entity == null)
                {
                    return new OpResult { Success = false, Message = "Không tìm thấy quy cách cần sửa." };
                }
                entity.MaDanhMuc = catId;
                entity.TenQuyCach = name;
                entity.MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
                entity.TrangThai = trangThai;

                // Keep cached TenQuyCach synced on linked products
                var linkedProducts = db.SanPhams.Where(s => s.MaQuyCach == entity.MaQuyCach).ToList();
                foreach (var sp in linkedProducts)
                {
                    sp.TenQuyCach = name;
                }
            }
            else
            {
                entity = new QuyCachKyThuat
                {
                    MaDanhMuc = catId,
                    TenQuyCach = name,
                    MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
                    TrangThai = trangThai,
                    NgayTao = DateTime.Now
                };
                db.QuyCachKyThuats.Add(entity);
            }

            db.SaveChanges();
            string catName = catId.HasValue ? db.DanhMucs.Where(d => d.MaDanhMuc == catId.Value).Select(d => d.TenDanhMuc).FirstOrDefault() : "Dùng chung";
            return new OpResult
            {
                Success = true,
                Message = maQuyCach > 0 ? $"Đã cập nhật quy cách '{entity.TenQuyCach}'." : $"Đã thêm quy cách '{entity.TenQuyCach}'.",
                ItemDto = new CatalogOptionDto
                {
                    Id = entity.MaQuyCach,
                    Name = entity.TenQuyCach,
                    CategoryId = entity.MaDanhMuc,
                    CategoryName = catName,
                    Description = entity.MoTa,
                    IsActive = entity.TrangThai
                }
            };
        }

        private OpResult DeleteSpecInternal(int id)
        {
            var entity = db.QuyCachKyThuats.Find(id);
            if (entity == null)
            {
                return new OpResult { Success = false, Message = "Không tìm thấy quy cách cần xóa." };
            }

            int productCount = db.SanPhams.Count(s => s.MaQuyCach == id);
            if (productCount > 0)
            {
                return new OpResult
                {
                    Success = false,
                    Message = $"Quy cách '{entity.TenQuyCach}' đang được dùng bởi {productCount} sản phẩm. Bạn có thể chuyển sang trạng thái ẩn."
                };
            }

            string removedName = entity.TenQuyCach;
            db.QuyCachKyThuats.Remove(entity);
            db.SaveChanges();
            return new OpResult { Success = true, Message = $"Đã xóa quy cách '{removedName}'." };
        }

        private OpResult SaveUnitInternal(int maDonVi, string tenDonVi, string moTa, bool trangThai)
        {
            string name = (tenDonVi ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                return new OpResult { Success = false, Message = "Tên đơn vị tính không được để trống." };
            }

            string normalized = name.ToLowerInvariant();
            bool duplicate = db.DonViTinhs.Any(u => u.MaDonVi != maDonVi && u.TenDonVi.ToLower() == normalized);
            if (duplicate)
            {
                return new OpResult { Success = false, Message = $"Đơn vị tính '{name}' đã tồn tại." };
            }

            DonViTinh entity;
            if (maDonVi > 0)
            {
                entity = db.DonViTinhs.Find(maDonVi);
                if (entity == null)
                {
                    return new OpResult { Success = false, Message = "Không tìm thấy đơn vị tính cần sửa." };
                }

                string oldName = entity.TenDonVi;
                entity.TenDonVi = name;
                entity.MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
                entity.TrangThai = trangThai;

                if (!string.Equals(oldName, name, StringComparison.Ordinal))
                {
                    foreach (var sp in db.SanPhams.Where(s => s.DonViTinh == oldName).ToList())
                    {
                        sp.DonViTinh = name;
                    }
                    foreach (var qd in db.QuyDoiDonVis.Where(q => q.TenDonViGoc == oldName || q.TenDonViQuyDoi == oldName).ToList())
                    {
                        if (qd.TenDonViGoc == oldName) qd.TenDonViGoc = name;
                        if (qd.TenDonViQuyDoi == oldName) qd.TenDonViQuyDoi = name;
                    }
                }
            }
            else
            {
                entity = new DonViTinh
                {
                    TenDonVi = name,
                    MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
                    LaMacDinh = false,
                    TrangThai = trangThai,
                    NgayTao = DateTime.Now
                };
                db.DonViTinhs.Add(entity);
            }

            db.SaveChanges();
            return new OpResult
            {
                Success = true,
                Message = maDonVi > 0 ? $"Đã cập nhật đơn vị '{entity.TenDonVi}'." : $"Đã thêm đơn vị '{entity.TenDonVi}'.",
                ItemDto = new CatalogOptionDto
                {
                    Id = entity.MaDonVi,
                    Name = entity.TenDonVi,
                    Description = entity.MoTa,
                    IsActive = entity.TrangThai
                }
            };
        }

        private OpResult DeleteUnitInternal(int id)
        {
            var entity = db.DonViTinhs.Find(id);
            if (entity == null)
            {
                return new OpResult { Success = false, Message = "Không tìm thấy đơn vị tính cần xóa." };
            }

            string normalized = entity.TenDonVi.Trim().ToLowerInvariant();
            int productCount = db.SanPhams.Count(s => s.DonViTinh != null && s.DonViTinh.Trim().ToLower() == normalized);
            int convCount = db.QuyDoiDonVis.Count(q =>
                (q.TenDonViGoc != null && q.TenDonViGoc.Trim().ToLower() == normalized) ||
                (q.TenDonViQuyDoi != null && q.TenDonViQuyDoi.Trim().ToLower() == normalized));

            if (productCount > 0 || convCount > 0)
            {
                return new OpResult
                {
                    Success = false,
                    Message = $"Đơn vị '{entity.TenDonVi}' đang được sử dụng ở {productCount} sản phẩm và {convCount} quy đổi bán lẻ. Bạn có thể chuyển sang trạng thái ẩn."
                };
            }

            string removedName = entity.TenDonVi;
            db.DonViTinhs.Remove(entity);
            db.SaveChanges();
            return new OpResult { Success = true, Message = $"Đã xóa đơn vị '{removedName}'." };
        }

        private List<CatalogOptionDto> GetActiveCategoriesDto()
        {
            return db.DanhMucs
                .Where(d => d.TrangThai)
                .OrderBy(d => d.MaDanhMuc)
                .Select(d => new CatalogOptionDto
                {
                    Id = d.MaDanhMuc,
                    Name = d.TenDanhMuc,
                    Description = d.MoTa,
                    IsActive = d.TrangThai
                })
                .ToList();
        }

        private List<CatalogOptionDto> GetActiveSpecsDto()
        {
            return db.QuyCachKyThuats
                .Include(q => q.DanhMuc)
                .Where(q => q.TrangThai)
                .OrderBy(q => q.MaDanhMuc ?? 9999)
                .ThenBy(q => q.TenQuyCach)
                .ToList()
                .Select(q => new CatalogOptionDto
                {
                    Id = q.MaQuyCach,
                    Name = q.TenQuyCach,
                    CategoryId = q.MaDanhMuc,
                    CategoryName = q.DanhMuc != null ? q.DanhMuc.TenDanhMuc : "Dùng chung",
                    Description = q.MoTa,
                    IsActive = q.TrangThai
                })
                .ToList();
        }

        private List<CatalogOptionDto> GetActiveUnitsDto()
        {
            return db.DonViTinhs
                .Where(u => u.TrangThai)
                .OrderBy(u => u.TenDonVi)
                .Select(u => new CatalogOptionDto
                {
                    Id = u.MaDonVi,
                    Name = u.TenDonVi,
                    Description = u.MoTa,
                    IsActive = u.TrangThai
                })
                .ToList();
        }
        #endregion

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
