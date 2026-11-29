using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,EMPLOYEE")]
    public class ReturnManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/ReturnManager
        public ActionResult Index(string search, string status, string loaiYeuCau, DateTime? fromDate, DateTime? toDate, string timeFilter = "all")
        {
            var tr = TimeFilterHelper.Resolve(timeFilter, fromDate, toDate, "all");

            var query = db.DoiTras
                .Include(d => d.DonHang)
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDoiTras.Select(c => c.SanPham))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                int kwId = 0;
                int.TryParse(kw.Replace("#", "").Replace("DT", "").Replace("DH", ""), out kwId);

                query = query.Where(d => (kwId > 0 && (d.MaDoiTra == kwId || d.MaDonHang == kwId)) ||
                                         d.KhachHang.HoTen.Contains(kw) ||
                                         d.KhachHang.SoDienThoai.Contains(kw) ||
                                         d.DonHang.NguoiNhan.Contains(kw) ||
                                         (d.LyDo != null && d.LyDo.Contains(kw)) ||
                                         (d.GhiChu != null && d.GhiChu.Contains(kw)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(d => d.TrangThai == status);
            }

            if (!string.IsNullOrWhiteSpace(loaiYeuCau))
            {
                query = query.Where(d => d.LoaiYeuCau == loaiYeuCau);
            }

            if (tr.FromDate.HasValue)
            {
                var fDate = tr.FromDate.Value;
                query = query.Where(d => d.NgayYeuCau >= fDate);
            }

            if (tr.ToDate.HasValue)
            {
                var tDate = tr.ToDate.Value;
                query = query.Where(d => d.NgayYeuCau <= tDate);
            }

            var list = query.OrderByDescending(d => d.MaDoiTra).ToList();

            ViewBag.CurrentSearch = search;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentLoaiYeuCau = loaiYeuCau;
            ViewBag.TimeFilter = tr.TimeFilter;
            ViewBag.FilterTitle = tr.FilterLabel;
            ViewBag.FromDate = tr.FromDateInput;
            ViewBag.ToDate = tr.ToDateInput;

            // KPI Counts
            ViewBag.PendingCount = db.DoiTras.Count(d => d.TrangThai == "Chờ xử lý" || d.TrangThai == "Chờ duyệt");
            ViewBag.ApprovedCount = db.DoiTras.Count(d => d.TrangThai == "Đã duyệt" || d.TrangThai == "Đang xử lý");
            ViewBag.CompletedCount = db.DoiTras.Count(d => d.TrangThai == "Hoàn tất");
            ViewBag.RejectedCount = db.DoiTras.Count(d => d.TrangThai == "Từ chối");

            return View(list);
        }

        // GET: Admin/ReturnManager/Detail/5
        public ActionResult Detail(int id)
        {
            var doiTra = db.DoiTras
                .Include(d => d.DonHang)
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDoiTras.Select(c => c.SanPham))
                .FirstOrDefault(d => d.MaDoiTra == id);

            if (doiTra == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy yêu cầu đổi trả #" + id;
                return RedirectToAction("Index");
            }

            ViewBag.OriginalOrderDetails = db.ChiTietDonHangs
                .Where(c => c.MaDonHang == doiTra.MaDonHang)
                .Include(c => c.SanPham)
                .ToList();

            ViewBag.ThanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == doiTra.MaDonHang);
            ViewBag.Shippers = db.NhanViens
                .Where(n => n.TrangThai)
                .OrderBy(n => (n.ChucVu.Contains("Giao") || n.ChucVu.Contains("Tài xế") || n.ChucVu.Contains("Lái xe")) ? 0 : 1)
                .ThenBy(n => n.HoTen)
                .ToList();

            return View(doiTra);
        }

        // POST: Admin/ReturnManager/AssignShipper (Part 5: Dispatch Shipper for pickup)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignShipper(int id, int maNhanVienGiao, string ghiChu = null)
        {
            var doiTra = db.DoiTras.Find(id);
            if (doiTra == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy yêu cầu đổi trả #" + id;
                return RedirectToAction("Index");
            }

            var nv = db.NhanViens.Find(maNhanVienGiao);
            doiTra.TrangThai = "Đang xử lý";
            string timeStamp = DateTime.Now.ToString("dd/MM HH:mm");
            doiTra.GhiChu = (string.IsNullOrEmpty(doiTra.GhiChu) ? "" : doiTra.GhiChu + " | ") +
                            $"[{timeStamp} - Điều phối]: Điều Shipper {nv?.HoTen ?? "Tài xế"} đến thu hồi vật liệu tại công trình." +
                            (!string.IsNullOrWhiteSpace(ghiChu) ? $" ({ghiChu.Trim()})" : "");
            db.SaveChanges();

            TempData["SuccessMessage"] = $"Đã điều phối Shipper {nv?.HoTen} thực hiện thu hồi hàng cho phiếu đổi trả #{id}!";
            return RedirectToAction("Detail", new { id = id });
        }

        // POST: Admin/ReturnManager/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(int id, string trangThai, string ghiChuAdmin, bool? restockInventory)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var doiTra = db.DoiTras
                        .Include(d => d.ChiTietDoiTras)
                        .FirstOrDefault(d => d.MaDoiTra == id);

                    if (doiTra == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy yêu cầu đổi trả #" + id;
                        return RedirectToAction("Index");
                    }

                    string oldStatus = doiTra.TrangThai;
                    doiTra.TrangThai = trangThai;

                    if (!string.IsNullOrWhiteSpace(ghiChuAdmin))
                    {
                        string timeStamp = DateTime.Now.ToString("dd/MM HH:mm");
                        doiTra.GhiChu = (string.IsNullOrEmpty(doiTra.GhiChu) ? "" : doiTra.GhiChu + " | ") +
                                        $"[{timeStamp} - Admin]: {ghiChuAdmin.Trim()}";
                    }

                    // STRICT RESTOCK INVENTORY LOGIC (PART 5):
                    // When transitioning to "Hoàn tất" and restockInventory == true, restore both SanPham and BienTheSanPham stock
                    if (trangThai == "Hoàn tất" && oldStatus != "Hoàn tất" && restockInventory.HasValue && restockInventory.Value)
                    {
                        DateTime today = DateTime.Today;
                        foreach (var item in doiTra.ChiTietDoiTras)
                        {
                            var sp = db.SanPhams.Find(item.MaSanPham);
                            if (sp != null)
                            {
                                int tonTruoc = sp.SoLuongTon;
                                sp.SoLuongTon += item.SoLuong; // Restore product inventory

                                if (item.MaBienThe.HasValue && item.MaBienThe.Value > 0)
                                {
                                    var bt = db.BienTheSanPhams.Find(item.MaBienThe.Value);
                                    if (bt != null)
                                    {
                                        bt.SoLuongTon += item.SoLuong; // Restore variant inventory
                                    }
                                }

                                // Record daily inventory movement (Nhập hoàn trả)
                                try
                                {
                                    var bd = db.BienDongTonKhos.FirstOrDefault(b => b.Ngay == today && b.MaSanPham == sp.MaSanPham && b.MaBienThe == item.MaBienThe);
                                    if (bd == null)
                                    {
                                        db.BienDongTonKhos.Add(new BienDongTonKho
                                        {
                                            Ngay = today,
                                            MaSanPham = sp.MaSanPham,
                                            MaBienThe = item.MaBienThe,
                                            TonDauNgay = tonTruoc,
                                            NhapTrongNgay = item.SoLuong,
                                            XuatTrongNgay = 0,
                                            BienDong = item.SoLuong,
                                            TonCuoiNgay = sp.SoLuongTon,
                                            GhiChu = $"Nhập hoàn trả đơn #{doiTra.MaDonHang} (Phiếu #{id})"
                                        });
                                    }
                                    else
                                    {
                                        bd.NhapTrongNgay += item.SoLuong;
                                        bd.BienDong = bd.NhapTrongNgay - bd.XuatTrongNgay;
                                        bd.TonCuoiNgay = sp.SoLuongTon;
                                    }
                                }
                                catch { }
                            }
                        }
                        doiTra.GhiChu = (string.IsNullOrEmpty(doiTra.GhiChu) ? "" : doiTra.GhiChu + " | ") +
                                        $"[Kho]: Đã nhập hoàn lại số lượng tồn kho cho các sản phẩm & quy cách hợp lệ.";
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Đã cập nhật yêu cầu đổi trả #{id} thành '{trangThai}'.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi cập nhật yêu cầu đổi trả: " + ex.Message;
                }
            }

            return RedirectToAction("Detail", new { id = id });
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
