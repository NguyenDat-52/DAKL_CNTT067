using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN")]
    public class ImportManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/ImportManager
        public ActionResult Index(string search, int? supplierId, string status, DateTime? fromDate, DateTime? toDate, string timeFilter = "all")
        {
            var tr = TimeFilterHelper.Resolve(timeFilter, fromDate, toDate, "all");

            var query = db.PhieuNhaps
                .Include(p => p.NhaCungCap)
                .Include(p => p.NhanVien)
                .Include(p => p.ChiTietPhieuNhaps)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                int searchId = 0;
                int.TryParse(kw.Replace("#", "").Replace("PN", ""), out searchId);

                query = query.Where(p => (searchId > 0 && p.MaPhieuNhap == searchId) ||
                                         p.NhaCungCap.TenNhaCungCap.Contains(kw) ||
                                         p.NhanVien.HoTen.Contains(kw) ||
                                         (p.GhiChu != null && p.GhiChu.Contains(kw)));
            }

            if (supplierId.HasValue && supplierId.Value > 0)
            {
                query = query.Where(p => p.MaNhaCungCap == supplierId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(p => p.TrangThai == status);
            }

            if (tr.FromDate.HasValue)
            {
                var fDate = tr.FromDate.Value;
                query = query.Where(p => p.NgayNhap >= fDate);
            }

            if (tr.ToDate.HasValue)
            {
                var tDate = tr.ToDate.Value;
                query = query.Where(p => p.NgayNhap <= tDate);
            }

            var list = query.OrderByDescending(p => p.MaPhieuNhap).ToList();

            ViewBag.Suppliers = db.NhaCungCaps.Where(n => n.TrangThai).ToList();
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentSupplier = supplierId;
            ViewBag.CurrentStatus = status;
            ViewBag.TimeFilter = tr.TimeFilter;
            ViewBag.FilterTitle = tr.FilterLabel;
            ViewBag.FromDate = tr.FromDateInput;
            ViewBag.ToDate = tr.ToDateInput;

            return View(list);
        }

        // GET: Admin/ImportManager/Create?productId=...&requiredQty=...
        public ActionResult Create(int? productId = null, int? requiredQty = null)
        {
            ViewBag.Suppliers = db.NhaCungCaps.Where(n => n.TrangThai).ToList();
            ViewBag.Products = db.SanPhams
                .Where(s => s.TrangThai)
                .Include(s => s.DanhMuc)
                .OrderBy(s => s.TenSanPham)
                .ToList();

            // Resolve logged-in employee name
            var tk = Session["TaiKhoan"] as TaiKhoan;
            string employeeName = "Nhân viên quản lý kho";
            if (tk != null)
            {
                var nv = db.NhanViens.FirstOrDefault(n => n.Email == tk.Email || n.HoTen == tk.TenDangNhap);
                if (nv != null) employeeName = nv.HoTen;
                else employeeName = tk.TenDangNhap;
            }
            ViewBag.CurrentEmployeeName = employeeName;

            var model = new ImportCreateViewModel
            {
                NgayNhap = DateTime.Now
            };

            if (productId.HasValue && productId.Value > 0)
            {
                var sp = db.SanPhams.Find(productId.Value);
                if (sp != null)
                {
                    var link = db.NhaCungCap_SanPhams.FirstOrDefault(n => n.MaSanPham == productId.Value);
                    if (link != null)
                    {
                        model.MaNhaCungCap = link.MaNhaCungCap;
                    }
                    ViewBag.PreloadProductId = productId.Value;
                    ViewBag.PreloadQty = requiredQty.HasValue && requiredQty.Value > 0 ? requiredQty.Value : 100;
                    var lastPrice = sp.GiaBans.Where(g => g.TrangThai).OrderByDescending(g => g.TuNgay).FirstOrDefault();
                    ViewBag.PreloadPrice = lastPrice != null ? Math.Round(lastPrice.Gia * 0.8m) : 100000;
                    model.GhiChu = $"Nhập bổ sung cho đơn hàng số lượng lớn (Vật liệu: {sp.TenSanPham})";
                }
            }

            ViewBag.Categories = db.DanhMucs.Where(d => d.TrangThai).OrderBy(d => d.TenDanhMuc).ToList();
            return View(model);
        }

        // GET: Admin/ImportManager/GetProductsBySupplier
        [HttpGet]
        public ActionResult GetProductsBySupplier(int supplierId)
        {
            var list = db.NhaCungCap_SanPhams
                .Where(ns => ns.MaNhaCungCap == supplierId && ns.SanPham.TrangThai)
                .Select(ns => new
                {
                    maSanPham = ns.SanPham.MaSanPham,
                    tenSanPham = ns.SanPham.TenSanPham,
                    maDanhMuc = ns.SanPham.MaDanhMuc,
                    tenDanhMuc = ns.SanPham.DanhMuc.TenDanhMuc,
                    donViTinh = ns.SanPham.DonViTinh,
                    moTa = ns.SanPham.MoTa,
                    soLuongTon = ns.SanPham.SoLuongTon
                })
                .OrderBy(p => p.tenDanhMuc)
                .ThenBy(p => p.tenSanPham)
                .ToList();

            return Json(new { success = true, products = list }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/ImportManager/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ImportCreateViewModel model)
        {
            if (model.MaNhaCungCap <= 0)
            {
                ModelState.AddModelError("MaNhaCungCap", "Vui lòng chọn nhà cung cấp.");
            }

            var validItems = model.Items != null
                ? model.Items.Where(i => i.MaSanPham > 0 && i.SoLuong > 0).ToList()
                : new List<ImportItemViewModel>();

            if (!validItems.Any())
            {
                ModelState.AddModelError("", "Vui lòng nhập ít nhất 1 mặt hàng với số lượng lớn hơn 0.");
            }

            // Verify each product belongs to the selected supplier
            if (model.MaNhaCungCap > 0 && validItems.Any())
            {
                var allowedProductIds = db.NhaCungCap_SanPhams
                    .Where(ns => ns.MaNhaCungCap == model.MaNhaCungCap)
                    .Select(ns => ns.MaSanPham)
                    .ToList();

                foreach (var item in validItems)
                {
                    if (!allowedProductIds.Contains(item.MaSanPham))
                    {
                        var sp = db.SanPhams.Find(item.MaSanPham);
                        string spName = sp != null ? sp.TenSanPham : $"#{item.MaSanPham}";
                        ModelState.AddModelError("", $"Sản phẩm '{spName}' không thuộc danh sách vật liệu được cung cấp bởi nhà cung cấp đã chọn.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Suppliers = db.NhaCungCaps.Where(n => n.TrangThai).ToList();
                ViewBag.Categories = db.DanhMucs.Where(d => d.TrangThai).OrderBy(d => d.TenDanhMuc).ToList();
                ViewBag.Products = db.SanPhams.Where(s => s.TrangThai).Include(s => s.DanhMuc).OrderBy(s => s.TenSanPham).ToList();
                return View(model);
            }

            // Determine employee ID
            var tk = Session["TaiKhoan"] as TaiKhoan;
            int employeeId = 1; // Default fallback ID
            if (tk != null)
            {
                var nv = db.NhanViens.FirstOrDefault(n => n.Email == tk.Email || n.HoTen == tk.TenDangNhap);
                if (nv != null) employeeId = nv.MaNhanVien;
                else
                {
                    var firstNv = db.NhanViens.FirstOrDefault();
                    if (firstNv != null) employeeId = firstNv.MaNhanVien;
                }
            }

            bool isSendToInspect = model.ActionType == "Confirm";
            string targetStatus = isSendToInspect ? "Chờ nghiệm thu" : "Nháp";

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var pn = new PhieuNhap
                    {
                        MaNhaCungCap = model.MaNhaCungCap,
                        MaNhanVien = employeeId,
                        NgayNhap = model.NgayNhap != default(DateTime) ? model.NgayNhap : DateTime.Now,
                        GhiChu = model.GhiChu,
                        TrangThai = targetStatus,
                        TrangThaiNghiemThu = targetStatus,
                        TongTien = 0,
                        TongTienThucTe = 0
                    };

                    db.PhieuNhaps.Add(pn);
                    db.SaveChanges(); // generate MaPhieuNhap

                    decimal grandTotal = 0;
                    foreach (var item in validItems)
                    {
                        decimal lineTotal = item.SoLuong * item.DonGiaNhap;
                        grandTotal += lineTotal;

                        // STRICT WAREHOUSE RULE: NEVER add stock on receipt creation!
                        // Inventory & Supplier Debt (CongNoNCC) are only recorded during formal Nghiem thu (Inspection).
                        var ct = new ChiTietPhieuNhap
                        {
                            MaPhieuNhap = pn.MaPhieuNhap,
                            MaSanPham = item.MaSanPham,
                            SoLuong = item.SoLuong,
                            DonGiaNhap = item.DonGiaNhap,
                            SoLuongThucNhan = null,
                            SoLuongLoi = 0
                        };
                        db.ChiTietPhieuNhaps.Add(ct);
                    }

                    pn.TongTien = grandTotal;
                    db.SaveChanges();
                    transaction.Commit();

                    if (isSendToInspect)
                    {
                        TempData["SuccessMessage"] = $"Đã tạo phiếu nhập #{pn.MaPhieuNhap} ở trạng thái 'Chờ nghiệm thu'. Tồn kho chưa cộng và chỉ tăng sau khi Thủ kho nghiệm thu thực tế hàng đạt chuẩn.";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = $"Đã lưu NHÁP phiếu nhập #{pn.MaPhieuNhap} thành công!";
                    }

                    return RedirectToAction("Detail", new { id = pn.MaPhieuNhap });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Lỗi khi tạo phiếu nhập: " + ex.Message);
                    ViewBag.Suppliers = db.NhaCungCaps.Where(n => n.TrangThai).ToList();
                    ViewBag.Products = db.SanPhams.Where(s => s.TrangThai).Include(s => s.DanhMuc).OrderBy(s => s.TenSanPham).ToList();
                    return View(model);
                }
            }
        }

        // GET: Admin/ImportManager/Detail/5
        public ActionResult Detail(int id)
        {
            var pn = db.PhieuNhaps
                .Include(p => p.NhaCungCap)
                .Include(p => p.NhanVien)
                .Include(p => p.ChiTietPhieuNhaps.Select(c => c.SanPham.DanhMuc))
                .Include(p => p.BienBanSuCoNhaps.Select(s => s.SanPham))
                .Include(p => p.BienBanSuCoNhaps.Select(s => s.NhanVien))
                .Include(p => p.CongNoNCCs)
                .FirstOrDefault(p => p.MaPhieuNhap == id);

            if (pn == null)
            {
                return HttpNotFound();
            }

            return View(pn);
        }

        private ActionResult ExecuteInspectionAcceptance(
            int id,
            Dictionary<int, ImportAcceptItemInput> inputByDetailId,
            string ghiChuNghiemThu,
            DateTime? hanThanhToan)
        {
            var tk = TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? Session["TaiKhoan"] as TaiKhoan;
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            int? inspectorId = currentNv?.MaNhanVien ?? tk?.MaNhanVien;
            string inspectorName = currentNv?.HoTen ?? tk?.TenDangNhap ?? "Quản trị viên kho";

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var pn = db.PhieuNhaps
                        .Include(p => p.ChiTietPhieuNhaps.Select(c => c.SanPham))
                        .FirstOrDefault(p => p.MaPhieuNhap == id);

                    if (pn == null) return HttpNotFound();

                    if (pn.TrangThai == "Đã xác nhận" || pn.TrangThai == "Đã nhập (Có sự cố)" ||
                        pn.TrangThaiNghiemThu == "Đã nghiệm thu" || pn.TrangThaiNghiemThu == "Đã nhập (Có sự cố)")
                    {
                        TempData["WarningMessage"] = "Phiếu nhập này đã được nghiệm thu trước đó. Tồn kho và công nợ không bị ghi nhận lặp.";
                        return RedirectToAction("Detail", new { id });
                    }

                    if (pn.TrangThai == "Đã hủy")
                    {
                        TempData["ErrorMessage"] = "Phiếu nhập đã hủy không thể nghiệm thu.";
                        return RedirectToAction("Detail", new { id });
                    }

                    decimal actualAcceptedTotal = 0m;
                    bool hasAnyIncident = false;
                    int incidentCount = 0;
                    DateTime today = DateTime.Today;

                    foreach (var ct in pn.ChiTietPhieuNhaps)
                    {
                        ImportAcceptItemInput inp = null;
                        if (inputByDetailId != null)
                        {
                            inputByDetailId.TryGetValue(ct.MaChiTietPhieuNhap, out inp);
                        }

                        int orderedQty = ct.SoLuong;
                        int validAccepted = inp != null
                            ? Math.Max(0, Math.Min(orderedQty, inp.SoLuongThucNhan))
                            : orderedQty;
                        int defectiveQty = inp != null
                            ? Math.Max(0, Math.Min(orderedQty - validAccepted, inp.SoLuongLoi))
                            : 0;
                        int shortageQty = Math.Max(0, orderedQty - validAccepted - defectiveQty);
                        string issueType = inp != null && !string.IsNullOrWhiteSpace(inp.LoaiSuCo)
                            ? inp.LoaiSuCo.Trim()
                            : (defectiveQty > 0 ? "Hàng lỗi / Hư hỏng" : (shortageQty > 0 ? "Thiếu hàng so với phiếu" : "Không có"));

                        ct.SoLuongThucNhan = validAccepted;
                        ct.SoLuongLoi = defectiveQty;
                        ct.GhiChuKiemTra = inp != null ? inp.GhiChuKiemTra?.Trim() : null;

                        decimal acceptedValue = validAccepted * ct.DonGiaNhap;
                        actualAcceptedTotal += acceptedValue;

                        // Increment inventory strictly by valid accepted quantity (SoLuongThucNhan)
                        if (validAccepted > 0)
                        {
                            var sp = db.SanPhams.Find(ct.MaSanPham);
                            if (sp != null)
                            {
                                int tonTruoc = sp.SoLuongTon;
                                sp.SoLuongTon += validAccepted;

                                if (ct.MaBienThe.HasValue && ct.MaBienThe.Value > 0)
                                {
                                    var bt = db.BienTheSanPhams.Find(ct.MaBienThe.Value);
                                    if (bt != null) bt.SoLuongTon += validAccepted;
                                }

                                try
                                {
                                    var bd = db.BienDongTonKhos.FirstOrDefault(b => b.Ngay == today && b.MaSanPham == sp.MaSanPham && b.MaBienThe == ct.MaBienThe);
                                    if (bd == null)
                                    {
                                        db.BienDongTonKhos.Add(new BienDongTonKho
                                        {
                                            Ngay = today,
                                            MaSanPham = sp.MaSanPham,
                                            MaBienThe = ct.MaBienThe,
                                            TonDauNgay = tonTruoc,
                                            NhapTrongNgay = validAccepted,
                                            XuatTrongNgay = 0,
                                            BienDong = validAccepted,
                                            TonCuoiNgay = sp.SoLuongTon,
                                            GhiChu = $"Nghiệm thu nhập kho #PN{pn.MaPhieuNhap:D4}"
                                        });
                                    }
                                    else
                                    {
                                        bd.NhapTrongNgay += validAccepted;
                                        bd.BienDong = bd.NhapTrongNgay - bd.XuatTrongNgay;
                                        bd.TonCuoiNgay = sp.SoLuongTon;
                                    }
                                }
                                catch { }
                            }
                        }

                        // Record BienBanSuCoNhap whenever there is shortage, defective items, or flagged issue
                        int rejectedTotal = orderedQty - validAccepted;
                        if (rejectedTotal > 0 || defectiveQty > 0 || (!string.IsNullOrWhiteSpace(issueType) && issueType != "Không có"))
                        {
                            hasAnyIncident = true;
                            incidentCount++;
                            decimal deduction = rejectedTotal * ct.DonGiaNhap;

                            string autoDesc = !string.IsNullOrWhiteSpace(ct.GhiChuKiemTra)
                                ? ct.GhiChuKiemTra
                                : $"Đặt {orderedQty}, thực nhận đạt chuẩn {validAccepted}, lỗi/trả lại {defectiveQty}, thiếu {shortageQty}.";

                            db.BienBanSuCoNhaps.Add(new BienBanSuCoNhap
                            {
                                MaPhieuNhap = pn.MaPhieuNhap,
                                MaSanPham = ct.MaSanPham,
                                MaNhanVienLap = inspectorId,
                                NgayLap = DateTime.Now,
                                LoaiSuCo = issueType == "Không có" ? (defectiveQty > 0 ? "Hàng lỗi / Hư hỏng" : "Thiếu hàng") : issueType,
                                SoLuongThieu = shortageQty,
                                SoLuongLoi = defectiveQty,
                                GiaTriGiamTru = deduction,
                                MoTaChiTiet = autoDesc,
                                HuongXuLy = "Trả lại NCC & Giảm trừ công nợ",
                                TrangThai = "Chờ xử lý"
                            });
                        }
                    }

                    pn.NgayNghiemThu = DateTime.Now;
                    pn.NguoiNghiemThu = inspectorName;
                    pn.TongTienThucTe = actualAcceptedTotal;
                    pn.TrangThaiNghiemThu = hasAnyIncident ? "Đã nhập (Có sự cố)" : "Đã nghiệm thu";
                    pn.TrangThai = hasAnyIncident ? "Đã nhập (Có sự cố)" : "Đã xác nhận";
                    if (!string.IsNullOrWhiteSpace(ghiChuNghiemThu))
                    {
                        pn.GhiChu = (string.IsNullOrEmpty(pn.GhiChu) ? "" : pn.GhiChu + " | ") +
                                    $"[Nghiệm thu {DateTime.Now:dd/MM HH:mm}]: {ghiChuNghiemThu.Trim()}";
                    }

                    // STRICT DEBT RULE: Only record CongNoNCC for actual accepted goods value (TongTienThucTe)
                    decimal giamTru = Math.Max(0m, pn.TongTien - actualAcceptedTotal);
                    var existingDebt = db.CongNoNCCs.FirstOrDefault(c => c.MaPhieuNhap == pn.MaPhieuNhap);
                    if (existingDebt == null)
                    {
                        db.CongNoNCCs.Add(new CongNoNCC
                        {
                            MaNhaCungCap = pn.MaNhaCungCap,
                            MaPhieuNhap = pn.MaPhieuNhap,
                            NgayGhiNhan = DateTime.Now,
                            HanThanhToan = hanThanhToan ?? DateTime.Now.AddDays(30),
                            TongTienPhieu = pn.TongTien,
                            GiaTriGiamTru = giamTru,
                            SoTienPhaiTra = actualAcceptedTotal,
                            SoTienDaTra = 0m,
                            TrangThai = actualAcceptedTotal <= 0 ? "Đã thanh toán" : "Chưa thanh toán",
                            GhiChu = hasAnyIncident
                                ? $"Nghiệm thu có sự cố: giảm trừ {giamTru:N0} đ hàng lỗi/thiếu."
                                : "Nghiệm thu đủ hàng đạt chuẩn 100%."
                        });
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    CacheService.InvalidateCatalogCaches();

                    if (hasAnyIncident)
                    {
                        TempData["WarningMessage"] = $"Nghiệm thu phiếu #{pn.MaPhieuNhap} hoàn tất CÓ SỰ CỐ ({incidentCount} biên bản). Chỉ cộng tồn kho phần đạt chuẩn; Công nợ NCC ghi nhận theo giá trị thực tế: {actualAcceptedTotal:N0} đ (đã giảm trừ {giamTru:N0} đ).";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = $"Nghiệm thu phiếu #{pn.MaPhieuNhap} đạt chuẩn 100%! Đã cộng tồn kho và ghi nhận Công nợ NCC {actualAcceptedTotal:N0} đ.";
                    }

                    return RedirectToAction("Detail", new { id });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi trong quá trình nghiệm thu phiếu nhập: " + ex.Message;
                    return RedirectToAction("Detail", new { id });
                }
            }
        }

        // POST: Admin/ImportManager/AcceptReceipt/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AcceptReceipt(
            int id,
            int[] maChiTiets,
            int[] soLuongThucNhans,
            int[] soLuongLois,
            string[] loaiSuCos = null,
            string[] ghiChuKiemTras = null,
            string ghiChuNghiemThu = null,
            DateTime? hanThanhToan = null)
        {
            var map = new Dictionary<int, ImportAcceptItemInput>();
            if (maChiTiets != null)
            {
                for (int i = 0; i < maChiTiets.Length; i++)
                {
                    map[maChiTiets[i]] = new ImportAcceptItemInput
                    {
                        MaChiTietPhieuNhap = maChiTiets[i],
                        SoLuongThucNhan = (soLuongThucNhans != null && i < soLuongThucNhans.Length) ? soLuongThucNhans[i] : 0,
                        SoLuongLoi = (soLuongLois != null && i < soLuongLois.Length) ? soLuongLois[i] : 0,
                        LoaiSuCo = (loaiSuCos != null && i < loaiSuCos.Length) ? loaiSuCos[i] : "Không có",
                        GhiChuKiemTra = (ghiChuKiemTras != null && i < ghiChuKiemTras.Length) ? ghiChuKiemTras[i] : null
                    };
                }
            }

            return ExecuteInspectionAcceptance(id, map, ghiChuNghiemThu, hanThanhToan);
        }

        // POST: Admin/ImportManager/Confirm/5 (Quick full 100% acceptance)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Confirm(int id)
        {
            return ExecuteInspectionAcceptance(id, null, "Nghiệm thu đạt chuẩn 100% nhanh", null);
        }

        // POST: Admin/ImportManager/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var pn = db.PhieuNhaps
                        .Include(p => p.ChiTietPhieuNhaps)
                        .FirstOrDefault(p => p.MaPhieuNhap == id);

                    if (pn == null)
                    {
                        return HttpNotFound();
                    }

                    if (pn.TrangThai == "Đã hủy")
                    {
                        TempData["WarningMessage"] = "Phiếu nhập này đã được hủy trước đó.";
                        return RedirectToAction("Detail", new { id });
                    }

                    // Check supplier debt payments before cancelling
                    var debts = db.CongNoNCCs.Where(c => c.MaPhieuNhap == id).ToList();
                    if (debts.Any(d => d.SoTienDaTra > 0))
                    {
                        TempData["ErrorMessage"] = "Không thể hủy phiếu nhập đã phát sinh thanh toán công nợ cho nhà cung cấp.";
                        return RedirectToAction("Detail", new { id });
                    }

                    bool stockWasAdded = pn.TrangThai == "Đã xác nhận" || pn.TrangThai == "Đã nhập (Có sự cố)" ||
                                         pn.TrangThaiNghiemThu == "Đã nghiệm thu" || pn.TrangThaiNghiemThu == "Đã nhập (Có sự cố)";

                    if (stockWasAdded)
                    {
                        foreach (var ct in pn.ChiTietPhieuNhaps)
                        {
                            int qtyToDeduct = ct.SoLuongThucNhan ?? ct.SoLuong;
                            if (qtyToDeduct <= 0) continue;

                            var sp = db.SanPhams.Find(ct.MaSanPham);
                            if (sp != null)
                            {
                                if (sp.SoLuongTon < qtyToDeduct)
                                {
                                    TempData["ErrorMessage"] = $"Không thể hủy phiếu vì tồn kho hiện tại của '{sp.TenSanPham}' ({sp.SoLuongTon}) nhỏ hơn số lượng thực nhận cần hoàn trừ ({qtyToDeduct}).";
                                    return RedirectToAction("Detail", new { id });
                                }
                                sp.SoLuongTon -= qtyToDeduct;

                                if (ct.MaBienThe.HasValue && ct.MaBienThe.Value > 0)
                                {
                                    var bt = db.BienTheSanPhams.Find(ct.MaBienThe.Value);
                                    if (bt != null) bt.SoLuongTon = Math.Max(0, bt.SoLuongTon - qtyToDeduct);
                                }
                            }
                        }
                    }

                    foreach (var d in debts)
                    {
                        d.TrangThai = "Đã hủy";
                        d.SoTienPhaiTra = 0m;
                    }

                    pn.TrangThai = "Đã hủy";
                    pn.TrangThaiNghiemThu = "Đã hủy";
                    db.SaveChanges();
                    transaction.Commit();

                    if (stockWasAdded) CacheService.InvalidateCatalogCaches();

                    TempData["SuccessMessage"] = $"Đã hủy phiếu nhập #{pn.MaPhieuNhap} thành công!";
                    return RedirectToAction("Detail", new { id });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi hủy phiếu nhập: " + ex.Message;
                    return RedirectToAction("Detail", new { id });
                }
            }
        }

        // GET: Admin/ImportManager/SupplierDebts
        public ActionResult SupplierDebts(int? supplierId = null, string status = null, string search = null, DateTime? fromDate = null, DateTime? toDate = null, string timeFilter = "all")
        {
            var tr = TimeFilterHelper.Resolve(timeFilter, fromDate, toDate, "all");

            var query = db.CongNoNCCs
                .Include(c => c.NhaCungCap)
                .Include(c => c.PhieuNhap)
                .Where(c => c.TrangThai != "Đã hủy")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                int numId = 0;
                int.TryParse(kw.Replace("#", "").Replace("CN", "").Replace("PN", ""), out numId);
                query = query.Where(c => (numId > 0 && (c.MaCongNo == numId || c.MaPhieuNhap == numId)) ||
                                         c.NhaCungCap.TenNhaCungCap.Contains(kw) ||
                                         (c.GhiChu != null && c.GhiChu.Contains(kw)));
            }

            if (supplierId.HasValue && supplierId.Value > 0)
            {
                query = query.Where(c => c.MaNhaCungCap == supplierId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(c => c.TrangThai == status);
            }

            if (tr.FromDate.HasValue)
            {
                var fDate = tr.FromDate.Value;
                query = query.Where(c => c.NgayGhiNhan >= fDate);
            }

            if (tr.ToDate.HasValue)
            {
                var tDate = tr.ToDate.Value;
                query = query.Where(c => c.NgayGhiNhan <= tDate);
            }

            var list = query.OrderByDescending(c => c.NgayGhiNhan).ToList();
            var vm = new SupplierDebtDashboardViewModel
            {
                CongNoList = list,
                TongTienPhieu = list.Sum(c => c.TongTienPhieu),
                TongGiamTru = list.Sum(c => c.GiaTriGiamTru),
                TongPhaiTra = list.Sum(c => c.SoTienPhaiTra),
                TongDaTra = list.Sum(c => c.SoTienDaTra)
            };

            ViewBag.Suppliers = db.NhaCungCaps.Where(n => n.TrangThai).OrderBy(n => n.TenNhaCungCap).ToList();
            ViewBag.CurrentSupplier = supplierId;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentSearch = search;
            ViewBag.TimeFilter = tr.TimeFilter;
            ViewBag.FilterTitle = tr.FilterLabel;
            ViewBag.FromDate = tr.FromDateInput;
            ViewBag.ToDate = tr.ToDateInput;

            return View(vm);
        }

        // POST: Admin/ImportManager/PaySupplierDebt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PaySupplierDebt(int maCongNo, decimal soTienTra, string ghiChu = null, string returnUrl = null)
        {
            var debt = db.CongNoNCCs.Find(maCongNo);
            if (debt == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ công nợ nhà cung cấp #" + maCongNo;
                return RedirectToAction("SupplierDebts");
            }

            decimal conLai = debt.ConLaiPhaiTra;
            if (soTienTra <= 0 || soTienTra > conLai)
            {
                TempData["ErrorMessage"] = $"Số tiền thanh toán phải lớn hơn 0 và không vượt quá số nợ còn lại ({conLai:N0} đ).";
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Detail", new { id = debt.MaPhieuNhap });
            }

            debt.SoTienDaTra += soTienTra;
            debt.TrangThai = debt.ConLaiPhaiTra <= 0 ? "Đã thanh toán" : "Thanh toán một phần";
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                debt.GhiChu = (string.IsNullOrEmpty(debt.GhiChu) ? "" : debt.GhiChu + " | ") +
                              $"[Trả {soTienTra:N0}đ ngày {DateTime.Now:dd/MM/yyyy}]: {ghiChu.Trim()}";
            }

            db.SaveChanges();
            TempData["SuccessMessage"] = $"Đã ghi nhận thanh toán {soTienTra:N0} đ cho công nợ #CN{maCongNo}. Còn lại phải trả: {debt.ConLaiPhaiTra:N0} đ.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Detail", new { id = debt.MaPhieuNhap });
        }

        // POST: Admin/ImportManager/ResolveIncident
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResolveIncident(int maSuCo, string trangThai = "Đã xử lý", string ghiChu = null)
        {
            var suCo = db.BienBanSuCoNhaps.Find(maSuCo);
            if (suCo == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy biên bản sự cố #" + maSuCo;
                return RedirectToAction("Index");
            }

            suCo.TrangThai = string.IsNullOrWhiteSpace(trangThai) ? "Đã xử lý" : trangThai.Trim();
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                suCo.MoTaChiTiet = suCo.MoTaChiTiet + $" | [Cập nhật {DateTime.Now:dd/MM HH:mm}]: {ghiChu.Trim()}";
            }

            db.SaveChanges();
            TempData["SuccessMessage"] = $"Đã cập nhật trạng thái biên bản sự cố #SC{maSuCo} thành '{suCo.TrangThai}'.";
            return RedirectToAction("Detail", new { id = suCo.MaPhieuNhap });
        }

        // GET: Admin/ImportManager/ExportExcel/5
        public ActionResult ExportExcel(int id)
        {
            var pn = db.PhieuNhaps
                .Include(p => p.NhaCungCap)
                .Include(p => p.NhanVien)
                .Include(p => p.ChiTietPhieuNhaps.Select(c => c.SanPham.DanhMuc))
                .FirstOrDefault(p => p.MaPhieuNhap == id);

            if (pn == null)
            {
                return HttpNotFound();
            }

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'/>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: 'Times New Roman', serif; font-size: 13pt; }");
            sb.AppendLine("h2 { text-align: center; margin-bottom: 5px; color: #1E293B; }");
            sb.AppendLine(".sub-title { text-align: center; font-style: italic; margin-bottom: 20px; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 15px; }");
            sb.AppendLine("th, td { border: 1px solid #000; padding: 8px; text-align: left; }");
            sb.AppendLine("th { background-color: #F1F5F9; font-weight: bold; text-align: center; }");
            sb.AppendLine(".num { text-align: right; }");
            sb.AppendLine(".center { text-align: center; }");
            sb.AppendLine(".total-row { font-weight: bold; background-color: #FEF08A; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");

            sb.AppendLine("<table style='border:none; margin-bottom: 20px;'>");
            sb.AppendLine("<tr style='border:none;'><td style='border:none;' colspan='4'><strong>VLXD-PRO – CỬA HÀNG VẬT LIỆU XÂY DỰNG</strong><br/>Địa chỉ: 123 Lê Văn Việt, TP. Thủ Đức, TP.HCM<br/>Hotline: 1900 6868 - 0908.123.456</td>");
            sb.AppendLine($"<td style='border:none; text-align:right;' colspan='3'><strong>Mã phiếu: #{pn.MaPhieuNhap}</strong><br/>Ngày lập: {pn.NgayNhap.ToString("dd/MM/yyyy HH:mm")}<br/>Trạng thái: <strong>{pn.TrangThai}</strong></td></tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>PHIẾU NHẬP HÀNG VẬT LIỆU XÂY DỰNG</h2>");
            sb.AppendLine($"<div class='sub-title'>Nhà cung cấp: {pn.NhaCungCap?.TenNhaCungCap} | Nhân viên lập phiếu: {pn.NhanVien?.HoTen}</div>");

            if (!string.IsNullOrWhiteSpace(pn.GhiChu))
            {
                sb.AppendLine($"<p><strong>Ghi chú:</strong> {pn.GhiChu}</p>");
            }

            sb.AppendLine("<table>");
            sb.AppendLine("<thead>");
            sb.AppendLine("<tr>");
            sb.AppendLine("<th style='width: 40px;'>STT</th>");
            sb.AppendLine("<th style='width: 80px;'>Mã SP</th>");
            sb.AppendLine("<th>Tên Vật Liệu</th>");
            sb.AppendLine("<th>Danh Mục</th>");
            sb.AppendLine("<th style='width: 60px;'>ĐVT</th>");
            sb.AppendLine("<th style='width: 80px;'>Số Lượng</th>");
            sb.AppendLine("<th style='width: 120px;'>Đơn Giá Nhập</th>");
            sb.AppendLine("<th style='width: 130px;'>Thành Tiền</th>");
            sb.AppendLine("</tr>");
            sb.AppendLine("</thead>");
            sb.AppendLine("<tbody>");

            int stt = 1;
            foreach (var item in pn.ChiTietPhieuNhaps)
            {
                sb.AppendLine("<tr>");
                sb.AppendLine($"<td class='center'>{stt++}</td>");
                sb.AppendLine($"<td class='center'>#{item.MaSanPham}</td>");
                sb.AppendLine($"<td>{item.SanPham?.TenSanPham}</td>");
                sb.AppendLine($"<td>{item.SanPham?.DanhMuc?.TenDanhMuc}</td>");
                sb.AppendLine($"<td class='center'>{item.SanPham?.DonViTinh}</td>");
                sb.AppendLine($"<td class='center'>{item.SoLuong:N0}</td>");
                sb.AppendLine($"<td class='num'>{item.DonGiaNhap:N0} đ</td>");
                sb.AppendLine($"<td class='num'>{item.ThanhTien:N0} đ</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("<tr class='total-row'>");
            sb.AppendLine("<td colspan='7' style='text-align: right;'>TỔNG CỘNG TIỀN PHIẾU NHẬP:</td>");
            sb.AppendLine($"<td class='num'>{pn.TongTien:N0} đ</td>");
            sb.AppendLine("</tr>");

            sb.AppendLine("</tbody>");
            sb.AppendLine("</table>");

            sb.AppendLine("<table style='border:none; margin-top: 40px;'>");
            sb.AppendLine("<tr style='border:none; text-align:center;'>");
            sb.AppendLine("<td style='border:none;' width='33%'><strong>Người Lập Phếu</strong><br/><i>(Ký, ghi rõ họ tên)</i><br/><br/><br/><br/>" + pn.NhanVien?.HoTen + "</td>");
            sb.AppendLine("<td style='border:none;' width='33%'><strong>Đại Diện Nhà Cung Cấp</strong><br/><i>(Ký, ghi rõ họ tên)</i><br/><br/><br/><br/>" + pn.NhaCungCap?.TenNhaCungCap + "</td>");
            sb.AppendLine("<td style='border:none;' width='33%'><strong>Thủ Kho / Quản Lý</strong><br/><i>(Ký, ghi rõ họ tên)</i><br/><br/><br/><br/>Xác nhận nhập kho</td>");
            sb.AppendLine("</tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            byte[] fileBytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            string fileName = $"PhieuNhap_PN{pn.MaPhieuNhap:D4}_{DateTime.Now:yyyyMMdd}.xls";

            return File(fileBytes, "application/vnd.ms-excel", fileName);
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
