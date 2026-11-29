using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    public class SupplierViewModel
    {
        public int MaNhaCungCap { get; set; }
        public string TenNhaCungCap { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public string DiaChi { get; set; }
        public bool TrangThai { get; set; }
        public int SoVatLieuCungCap { get; set; }
        public List<string> DanhSachTenVatLieu { get; set; } = new List<string>();
    }

    public class SupplierEditViewModel
    {
        public NhaCungCap NhaCungCap { get; set; }
        public List<int> SelectedProductIds { get; set; } = new List<int>();
        public List<DanhMuc> Categories { get; set; } = new List<DanhMuc>();
    }

    [VLXDAuthorize(Roles = "ADMIN")]
    public class SupplierManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/SupplierManager
        public ActionResult Index(string search)
        {
            var query = db.NhaCungCaps
                .Include(n => n.NhaCungCap_SanPhams.Select(ns => ns.SanPham))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                query = query.Where(n => n.TenNhaCungCap.Contains(kw) ||
                                         n.SoDienThoai.Contains(kw) ||
                                         n.Email.Contains(kw) ||
                                         n.DiaChi.Contains(kw));
            }

            var suppliers = query.OrderByDescending(n => n.MaNhaCungCap).ToList();

            var viewModels = suppliers.Select(s => new SupplierViewModel
            {
                MaNhaCungCap = s.MaNhaCungCap,
                TenNhaCungCap = s.TenNhaCungCap,
                SoDienThoai = s.SoDienThoai,
                Email = s.Email,
                DiaChi = s.DiaChi,
                TrangThai = s.TrangThai,
                SoVatLieuCungCap = s.NhaCungCap_SanPhams != null ? s.NhaCungCap_SanPhams.Count : 0,
                DanhSachTenVatLieu = s.NhaCungCap_SanPhams != null 
                    ? s.NhaCungCap_SanPhams.Where(ns => ns.SanPham != null).Select(ns => ns.SanPham.TenSanPham).Take(4).ToList() 
                    : new List<string>()
            }).ToList();

            ViewBag.CurrentSearch = search;
            return View(viewModels);
        }

        // GET: Admin/SupplierManager/Create
        public ActionResult Create()
        {
            var categories = db.DanhMucs
                .Where(d => d.TrangThai)
                .Include(d => d.SanPhams)
                .OrderBy(d => d.TenDanhMuc)
                .ToList();

            var model = new SupplierEditViewModel
            {
                NhaCungCap = new NhaCungCap { TrangThai = true },
                Categories = categories,
                SelectedProductIds = new List<int>()
            };

            return View(model);
        }

        // POST: Admin/SupplierManager/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(NhaCungCap nhaCungCap, int[] selectedProductIds)
        {
            if (string.IsNullOrWhiteSpace(nhaCungCap.TenNhaCungCap))
            {
                ModelState.AddModelError("TenNhaCungCap", "Tên nhà cung cấp vật liệu không được để trống.");
            }

            if (!ModelState.IsValid)
            {
                var categories = db.DanhMucs.Where(d => d.TrangThai).Include(d => d.SanPhams).OrderBy(d => d.TenDanhMuc).ToList();
                return View(new SupplierEditViewModel
                {
                    NhaCungCap = nhaCungCap,
                    Categories = categories,
                    SelectedProductIds = selectedProductIds?.ToList() ?? new List<int>()
                });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    nhaCungCap.TrangThai = true;
                    db.NhaCungCaps.Add(nhaCungCap);
                    db.SaveChanges(); // Generate MaNhaCungCap

                    if (selectedProductIds != null && selectedProductIds.Length > 0)
                    {
                        foreach (var prodId in selectedProductIds.Distinct())
                        {
                            var link = new NhaCungCap_SanPham
                            {
                                MaNhaCungCap = nhaCungCap.MaNhaCungCap,
                                MaSanPham = prodId,
                                NgayLienKet = DateTime.Now
                            };
                            db.NhaCungCap_SanPhams.Add(link);
                        }
                        db.SaveChanges();
                    }

                    transaction.Commit();
                    TempData["SuccessMessage"] = $"Đã thêm thành công nhà cung cấp '{nhaCungCap.TenNhaCungCap}' với {selectedProductIds?.Length ?? 0} vật liệu liên kết!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Lỗi khi lưu nhà cung cấp: " + ex.Message);

                    var categories = db.DanhMucs.Where(d => d.TrangThai).Include(d => d.SanPhams).OrderBy(d => d.TenDanhMuc).ToList();
                    return View(new SupplierEditViewModel
                    {
                        NhaCungCap = nhaCungCap,
                        Categories = categories,
                        SelectedProductIds = selectedProductIds?.ToList() ?? new List<int>()
                    });
                }
            }
        }

        // GET: Admin/SupplierManager/Edit/5
        public ActionResult Edit(int id)
        {
            var supplier = db.NhaCungCaps.Find(id);
            if (supplier == null)
            {
                return HttpNotFound();
            }

            var categories = db.DanhMucs
                .Where(d => d.TrangThai)
                .Include(d => d.SanPhams)
                .OrderBy(d => d.TenDanhMuc)
                .ToList();

            var currentProductIds = db.NhaCungCap_SanPhams
                .Where(ns => ns.MaNhaCungCap == id)
                .Select(ns => ns.MaSanPham)
                .ToList();

            var model = new SupplierEditViewModel
            {
                NhaCungCap = supplier,
                Categories = categories,
                SelectedProductIds = currentProductIds
            };

            return View(model);
        }

        // POST: Admin/SupplierManager/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(NhaCungCap nhaCungCap, int[] selectedProductIds)
        {
            if (string.IsNullOrWhiteSpace(nhaCungCap.TenNhaCungCap))
            {
                ModelState.AddModelError("TenNhaCungCap", "Tên nhà cung cấp không được để trống.");
            }

            if (!ModelState.IsValid)
            {
                var categories = db.DanhMucs.Where(d => d.TrangThai).Include(d => d.SanPhams).OrderBy(d => d.TenDanhMuc).ToList();
                return View(new SupplierEditViewModel
                {
                    NhaCungCap = nhaCungCap,
                    Categories = categories,
                    SelectedProductIds = selectedProductIds?.ToList() ?? new List<int>()
                });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var existing = db.NhaCungCaps.Find(nhaCungCap.MaNhaCungCap);
                    if (existing == null)
                    {
                        return HttpNotFound();
                    }

                    existing.TenNhaCungCap = nhaCungCap.TenNhaCungCap;
                    existing.SoDienThoai = nhaCungCap.SoDienThoai;
                    existing.Email = nhaCungCap.Email;
                    existing.DiaChi = nhaCungCap.DiaChi;
                    existing.TrangThai = nhaCungCap.TrangThai;

                    // Update linked products
                    var oldLinks = db.NhaCungCap_SanPhams.Where(ns => ns.MaNhaCungCap == existing.MaNhaCungCap).ToList();
                    db.NhaCungCap_SanPhams.RemoveRange(oldLinks);
                    db.SaveChanges();

                    if (selectedProductIds != null && selectedProductIds.Length > 0)
                    {
                        foreach (var prodId in selectedProductIds.Distinct())
                        {
                            var link = new NhaCungCap_SanPham
                            {
                                MaNhaCungCap = existing.MaNhaCungCap,
                                MaSanPham = prodId,
                                NgayLienKet = DateTime.Now
                            };
                            db.NhaCungCap_SanPhams.Add(link);
                        }
                        db.SaveChanges();
                    }

                    transaction.Commit();
                    TempData["SuccessMessage"] = $"Đã cập nhật nhà cung cấp '{existing.TenNhaCungCap}' thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Lỗi khi cập nhật nhà cung cấp: " + ex.Message);

                    var categories = db.DanhMucs.Where(d => d.TrangThai).Include(d => d.SanPhams).OrderBy(d => d.TenDanhMuc).ToList();
                    return View(new SupplierEditViewModel
                    {
                        NhaCungCap = nhaCungCap,
                        Categories = categories,
                        SelectedProductIds = selectedProductIds?.ToList() ?? new List<int>()
                    });
                }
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
