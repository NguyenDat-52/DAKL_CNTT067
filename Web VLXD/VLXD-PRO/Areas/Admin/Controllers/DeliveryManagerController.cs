using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,SHIPPER,SALES,EMPLOYEE")]
    public class DeliveryManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/DeliveryManager
        public ActionResult Index(string search, string status, int? driverId, DateTime? fromDate, DateTime? toDate, int? selectedId)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;
            ViewBag.IsShipper = isShipper;
            ViewBag.CurrentShipperId = myShipperId;
            ViewBag.CurrentShipperName = currentNv?.HoTen ?? currentTk?.TenDangNhap ?? "Tài xế";

            if (isShipper && myShipperId.HasValue)
            {
                driverId = myShipperId.Value;
            }

            // Auto-initialize GiaoHang records for any orders that don't have one yet
            var ordersWithoutDelivery = db.DonHangs
                .Where(o => !db.GiaoHangs.Any(g => g.MaDonHang == o.MaDonHang))
                .ToList();

            if (ordersWithoutDelivery.Any())
            {
                foreach (var o in ordersWithoutDelivery)
                {
                    string initialStatus = (o.TrangThai == "Đã xác nhận" || o.TrangThai == "Chờ nhận đơn") ? "Chờ nhận đơn" : "Chờ giao hàng";
                    if (o.TrangThai == "Đã giao") initialStatus = "Đã giao";
                    else if (o.TrangThai == "Đang giao") initialStatus = "Đang giao";
                    else if (o.TrangThai == "Đã hủy") initialStatus = "Đã hủy";

                    db.GiaoHangs.Add(new GiaoHang
                    {
                        MaDonHang = o.MaDonHang,
                        TrangThai = initialStatus,
                        GhiChu = "Tự động khởi tạo phiếu giao hàng cho đơn #" + o.MaDonHang
                    });
                }
                db.SaveChanges();
            }

            ViewBag.UnassignedPoolCount = isShipper
                ? db.GiaoHangs.Count(g => g.MaNhanVienGiao == null &&
                    (g.TrangThai == "Chờ nhận đơn" || g.TrangThai == "Chờ giao hàng" || g.TrangThai == "Chờ phân công") &&
                    g.DonHang.TrangThai != "Đã hủy" && g.DonHang.TrangThai != "Đã giao")
                : 0;

            var query = db.GiaoHangs
                .Include(g => g.DonHang)
                .Include(g => g.DonHang.KhachHang)
                .Include(g => g.NhanVienGiao)
                .Include(g => g.PhuongTien)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                int kwId = 0;
                int.TryParse(kw.Replace("#", "").Replace("DH", "").Replace("GH", ""), out kwId);

                query = query.Where(g => (kwId > 0 && (g.MaGiaoHang == kwId || g.MaDonHang == kwId)) ||
                                         g.DonHang.NguoiNhan.Contains(kw) ||
                                         g.DonHang.SoDienThoaiNhan.Contains(kw) ||
                                         g.DonHang.DiaChiGiao.Contains(kw) ||
                                         (g.NhanVienGiao != null && g.NhanVienGiao.HoTen.Contains(kw)) ||
                                         (g.PhuongTien != null && (g.PhuongTien.TenPhuongTien.Contains(kw) || g.PhuongTien.BienSo.Contains(kw))));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(g => g.TrangThai == status);
            }

            if (isShipper)
            {
                // MANDATORY ISOLATION: Shipper can strictly only view deliveries assigned to themselves!
                if (myShipperId.HasValue)
                {
                    query = query.Where(g => g.MaNhanVienGiao == myShipperId.Value);
                    driverId = myShipperId.Value;
                }
                else
                {
                    query = query.Where(g => false);
                }
            }
            else
            {
                if (driverId.HasValue && driverId.Value > 0)
                {
                    query = query.Where(g => g.MaNhanVienGiao == driverId.Value);
                }
                else if (driverId.HasValue && driverId.Value == -1) // Unassigned
                {
                    query = query.Where(g => g.MaNhanVienGiao == null);
                }
            }

            if (fromDate.HasValue)
            {
                var fDate = fromDate.Value.Date;
                query = query.Where(g => g.DonHang.NgayDat >= fDate);
            }

            if (toDate.HasValue)
            {
                var tDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(g => g.DonHang.NgayDat <= tDate);
            }

            var list = query.OrderByDescending(g => g.MaGiaoHang).ToList();

            // Drivers list (prioritize 'Giao hàng', but allow all staff)
            var drivers = db.NhanViens
                .OrderBy(n => n.ChucVu == "Giao hàng" ? 0 : 1)
                .ThenBy(n => n.HoTen)
                .ToList();

            // Fleet vehicles (Part 3.1)
            var vehicles = db.PhuongTiens
                .OrderBy(p => p.TrangThai == "Đang hoạt động" ? 0 : 1)
                .ThenBy(p => p.LoaiXe)
                .ThenBy(p => p.TenPhuongTien)
                .ToList();

            ViewBag.Drivers = drivers;
            ViewBag.Vehicles = vehicles;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentDriver = driverId;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            // Selected delivery for map & details panel
            GiaoHang selectedDelivery = null;
            if (selectedId.HasValue && selectedId.Value > 0)
            {
                selectedDelivery = list.FirstOrDefault(g => g.MaGiaoHang == selectedId.Value);
                if (selectedDelivery == null && !isShipper)
                {
                    selectedDelivery = db.GiaoHangs.Include(g => g.DonHang).Include(g => g.NhanVienGiao).Include(g => g.PhuongTien).FirstOrDefault(g => g.MaGiaoHang == selectedId.Value);
                }
            }
            if (selectedDelivery == null && list.Any())
            {
                selectedDelivery = list.First();
            }

            ViewBag.SelectedDelivery = selectedDelivery;

            if (selectedDelivery != null)
            {
                var orderItems = db.ChiTietDonHangs
                    .Where(c => c.MaDonHang == selectedDelivery.MaDonHang)
                    .Include(c => c.SanPham)
                    .ToList();
                ViewBag.SelectedOrderItems = orderItems;

                // Smart Vehicle & Bundling Recommendation (Part 3.2)
                ViewBag.LogisticsRec = LogisticsHelper.AnalyzeOrderLogistics(orderItems, selectedDelivery.DonHang?.KhuVucGiaoHang);
            }

            return View(list);
        }

        // GET: Admin/DeliveryManager/GetDetailJson/5
        [HttpGet]
        public ActionResult GetDetailJson(int id)
        {
            var delivery = db.GiaoHangs
                .Include(g => g.DonHang)
                .Include(g => g.NhanVienGiao)
                .FirstOrDefault(g => g.MaGiaoHang == id);

            if (delivery == null)
            {
                return Json(new { success = false, message = "Không tìm thấy thông tin chuyến giao hàng." }, JsonRequestBehavior.AllowGet);
            }

            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            if (isShipper && myShipperId.HasValue && delivery.MaNhanVienGiao.HasValue && delivery.MaNhanVienGiao.Value != myShipperId.Value)
            {
                return Json(new { success = false, message = "Bạn không có quyền truy cập thông tin chuyến giao của tài xế khác!" }, JsonRequestBehavior.AllowGet);
            }

            var items = db.ChiTietDonHangs
                .Where(c => c.MaDonHang == delivery.MaDonHang)
                .Select(c => new
                {
                    maSanPham = c.MaSanPham,
                    tenSanPham = c.SanPham.TenSanPham,
                    donViTinh = !string.IsNullOrEmpty(c.DonViTinh) ? c.DonViTinh : (c.SanPham != null ? c.SanPham.DonViTinh : "Bộ"),
                    hinhAnh = c.SanPham.HinhAnh,
                    soLuong = c.SoLuong,
                    donGia = c.DonGia,
                    thanhTien = c.SoLuong * c.DonGia
                })
                .ToList();

            return Json(new
            {
                success = true,
                data = new
                {
                    maGiaoHang = delivery.MaGiaoHang,
                    maDonHang = delivery.MaDonHang,
                    nguoiNhan = delivery.DonHang.NguoiNhan,
                    soDienThoai = delivery.DonHang.SoDienThoaiNhan,
                    diaChi = delivery.DonHang.DiaChiGiao,
                    khuVucGiaoHang = delivery.DonHang.KhuVucGiaoHang ?? "Nội thành",
                    phiVanChuyen = delivery.DonHang.PhiVanChuyen ?? 0,
                    phiVanChuyenDisplay = (delivery.DonHang.PhiVanChuyen ?? 0) > 0 ? (delivery.DonHang.PhiVanChuyen ?? 0).ToString("N0") + " đ" : "Miễn phí (0 đ)",
                    ngayDat = delivery.DonHang.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    ngayGiao = delivery.NgayGiao?.ToString("dd/MM/yyyy HH:mm"),
                    ngayGiaoDuKien = delivery.NgayGiaoDuKien?.ToString("yyyy-MM-ddTHH:mm"),
                    ngayGiaoDuKienDisplay = delivery.NgayGiaoDuKien?.ToString("dd/MM/yyyy HH:mm"),
                    maNhanVienGiao = delivery.MaNhanVienGiao,
                    tenNhanVienGiao = delivery.NhanVienGiao != null ? delivery.NhanVienGiao.HoTen : "Chưa phân công",
                    soDienThoaiNhanVien = delivery.NhanVienGiao?.SoDienThoai ?? "",
                    trangThai = delivery.TrangThai,
                    ghiChu = delivery.GhiChu ?? "",
                    phanLoaiSuCo = delivery.PhanLoaiSuCo ?? "",
                    lyDoThatBai = delivery.LyDoThatBai ?? "",
                    soLanGiaoThatBai = delivery.SoLanGiaoThatBai,
                    thoiGianSuCo = delivery.ThoiGianSuCo?.ToString("dd/MM/yyyy HH:mm"),
                    trangThaiXuLySuCo = delivery.TrangThaiXuLySuCo ?? "",
                    viDo = delivery.ViDo,
                    kinhDo = delivery.KinhDo,
                    tongTien = delivery.DonHang.TongTien,
                    tongTienDisplay = delivery.DonHang.TongTien.ToString("N0") + " đ",
                    maPhuongTien = delivery.MaPhuongTien,
                    tenPhuongTien = delivery.PhuongTien != null ? delivery.PhuongTien.TenPhuongTien : "Chưa chọn phương tiện",
                    bienSoXe = delivery.PhuongTien != null ? delivery.PhuongTien.BienSo : "",
                    hinhAnhXacNhan = delivery.HinhAnhXacNhan ?? "",
                    items = items
                }
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/DeliveryManager/AssignDriver
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignDriver(int maGiaoHang, int? maNhanVien, int? maPhuongTien, DateTime? ngayGiaoDuKien, string ghiChu)
        {
            var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
            if (delivery == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy mã giao hàng #" + maGiaoHang;
                return RedirectToAction("Index");
            }

            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            if (currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro))
            {
                TempData["ErrorMessage"] = "Shipper không có quyền phân công phương tiện hoặc tài xế. Việc điều phối xe do Admin/Nhân viên thực hiện.";
                return RedirectToAction("Index", new { selectedId = maGiaoHang });
            }

            delivery.MaNhanVienGiao = maNhanVien > 0 ? maNhanVien : null;
            delivery.MaPhuongTien = maPhuongTien > 0 ? maPhuongTien : null;

            if (ngayGiaoDuKien.HasValue)
            {
                delivery.NgayGiaoDuKien = ngayGiaoDuKien.Value;
            }

            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                delivery.GhiChu = ghiChu.Trim();
            }

            if (delivery.MaNhanVienGiao.HasValue && (delivery.TrangThai == "Chờ giao hàng" || delivery.TrangThai == "Chờ nhận đơn"))
            {
                delivery.TrangThai = "Đã phân công";
                if (delivery.DonHang != null) delivery.DonHang.TrangThai = "Đang soạn hàng";
            }

            db.SaveChanges();

            string driverName = "chưa phân công";
            if (delivery.MaNhanVienGiao.HasValue)
            {
                var nv = db.NhanViens.Find(delivery.MaNhanVienGiao.Value);
                if (nv != null) driverName = nv.HoTen;
            }

            TempData["SuccessMessage"] = $"Đã cập nhật phân công tài xế ({driverName}) & phương tiện cho đơn hàng #{delivery.MaDonHang}.";
            return RedirectToAction("Index", new { selectedId = maGiaoHang });
        }

        private static bool IsPickupStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return false;
            string s = status.Trim();
            return s == "Shipper đã nhận hàng" || s == "Đang lấy hàng" || s == "Đã lấy hàng từ cửa hàng";
        }

        // POST: Admin/DeliveryManager/AdvanceDeliveryStep (Part 1: Real-time progress stepping for Shipper)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdvanceDeliveryStep(int maGiaoHang, string nextStatus, string ghiChu = null)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            if (IsPickupStatus(nextStatus) && !isShipper)
            {
                string pickupDenied = "Chỉ tài khoản Shipper mới có quyền xác nhận đã lấy hàng từ cửa hàng.";
                if (Response != null)
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                }
                if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = pickupDenied });
                TempData["ErrorMessage"] = pickupDenied;
                return RedirectToAction("Index", new { selectedId = maGiaoHang });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = "Không tìm thấy chuyến giao hàng #" + maGiaoHang });
                        TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                        return RedirectToAction("Index");
                    }

                    if (isShipper && myShipperId.HasValue && delivery.MaNhanVienGiao.HasValue && delivery.MaNhanVienGiao.Value != myShipperId.Value)
                    {
                        string denied = "Bạn không có quyền cập nhật chuyến giao hàng của tài xế khác!";
                        if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = denied });
                        TempData["ErrorMessage"] = denied;
                        return RedirectToAction("Index");
                    }

                    if (IsPickupStatus(nextStatus) && !delivery.MaNhanVienGiao.HasValue)
                    {
                        string notClaimed = "Đơn hàng chưa có Shipper tiếp nhận, không thể xác nhận đã lấy hàng.";
                        if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = notClaimed });
                        TempData["ErrorMessage"] = notClaimed;
                        return RedirectToAction("Index", new { selectedId = maGiaoHang });
                    }

                    // RÀNG BUỘC NGHIỆP VỤ: Tuyệt đối chỉ khi có Shipper nhận đơn mới cho phép bắt đầu vận chuyển
                    bool isTransportStep = nextStatus == "Đang giao" || nextStatus == "Đang giao hàng" || nextStatus == "Đang vận chuyển" || nextStatus == "Đã tới nơi" || nextStatus == "Đã giao";
                    if (isTransportStep)
                    {
                        if (!LogisticsHelper.CanStartDelivery(delivery, out string reason))
                        {
                            if (Request.IsAjaxRequest()) return Json(new { success = false, message = reason });
                            TempData["ErrorMessage"] = reason;
                            return RedirectToAction("Index", new { selectedId = maGiaoHang });
                        }
                    }

                    delivery.TrangThai = nextStatus;
                    if (!string.IsNullOrWhiteSpace(ghiChu))
                    {
                        delivery.GhiChu = ghiChu.Trim();
                    }

                    var donHang = delivery.DonHang;
                    if (nextStatus == "Đang soạn hàng")
                    {
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Đang soạn hàng";
                        }
                    }
                    else if (nextStatus == "Đã bàn giao vận chuyển")
                    {
                        delivery.ThoiGianBanGiaoKho = DateTime.Now;
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Đã bàn giao vận chuyển";
                        }
                    }
                    else if (IsPickupStatus(nextStatus))
                    {
                        delivery.TrangThai = "Shipper đã nhận hàng";
                        delivery.ThoiGianLayHang = DateTime.Now;
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Shipper đã nhận hàng";
                        }
                    }
                    else if (nextStatus == "Đang giao" || nextStatus == "Đang giao hàng")
                    {
                        delivery.ThoiGianBatDauGiao = DateTime.Now;
                        if (!delivery.NgayGiao.HasValue)
                        {
                            delivery.NgayGiao = DateTime.Now;
                        }
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Đang giao";
                        }
                    }
                    else if (nextStatus == "Đã tới nơi")
                    {
                        delivery.ThoiGianToiNoi = DateTime.Now;
                        if (donHang != null && donHang.TrangThai != "Đã hủy" && donHang.TrangThai != "Đã giao")
                        {
                            donHang.TrangThai = "Đã tới nơi";
                        }
                    }
                    else if (nextStatus == "Đã giao")
                    {
                        delivery.NgayGiao = DateTime.Now;
                        delivery.ThoiGianThuTien = DateTime.Now;
                        if (donHang != null)
                        {
                            delivery.SoTienThuThucTe = LogisticsHelper.RoundUpToThousand(donHang.TongTien);
                            delivery.TrangThaiDoiSoat = "Chờ nộp tiền COD";
                            donHang.TrangThai = "Đã giao";
                            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == donHang.MaDonHang);
                            if (thanhToan != null && thanhToan.TrangThai != "Đã thanh toán")
                            {
                                thanhToan.TrangThai = "Đã thanh toán";
                                thanhToan.NgayThanhToan = DateTime.Now;
                            }
                            donHang.DaThanhToan = delivery.SoTienThuThucTe;
                            LogisticsHelper.DeductInventoryForOrder(db, donHang.MaDonHang);
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string msg = $"Đã cập nhật tiến trình chuyến giao #{maGiaoHang} sang '{nextStatus}'.";
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new
                        {
                            success = true,
                            maGiaoHang = maGiaoHang,
                            newStatus = nextStatus,
                            message = msg
                        });
                    }
                    TempData["SuccessMessage"] = msg;
                    return RedirectToAction("Index", new { selectedId = maGiaoHang });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    if (Request.IsAjaxRequest()) return Json(new { success = false, message = "Lỗi khi cập nhật tiến trình: " + ex.Message });
                    TempData["ErrorMessage"] = "Lỗi khi cập nhật tiến trình: " + ex.Message;
                    return RedirectToAction("Index", new { selectedId = maGiaoHang });
                }
            }
        }

        // POST: Admin/DeliveryManager/ReconcileCod (Part 4: Shipper Cash COD Reconciliation)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [VLXDAuthorize(Roles = "ADMIN,EMPLOYEE")]
        public ActionResult ReconcileCod(int maGiaoHang, decimal? soTienNop, string ghiChu = null)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            string staffName = currentNv?.HoTen ?? (currentTk?.TenDangNhap ?? "Kế toán / Admin");

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        if (Request.IsAjaxRequest()) return Json(new { success = false, message = "Không tìm thấy chuyến giao hàng #" + maGiaoHang });
                        TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                        return RedirectToAction("Index");
                    }

                    decimal rawAmount = soTienNop ?? delivery.SoTienThuThucTe ?? (delivery.DonHang != null ? delivery.DonHang.TongTien : 0);
                    decimal actualAmount = LogisticsHelper.RoundUpToThousand(rawAmount);
                    delivery.SoTienThuThucTe = actualAmount;
                    delivery.ThoiGianDoiSoat = DateTime.Now;
                    delivery.NguoiDoiSoat = staffName;
                    delivery.TrangThaiDoiSoat = "Đã đối soát xong";

                    if (!string.IsNullOrWhiteSpace(ghiChu))
                    {
                        delivery.GhiChu = (string.IsNullOrEmpty(delivery.GhiChu) ? "" : delivery.GhiChu + " | ") +
                                          $"[Đối soát COD - {DateTime.Now:dd/MM HH:mm}]: {ghiChu.Trim()}";
                    }

                    if (delivery.DonHang != null)
                    {
                        delivery.DonHang.TrangThai = "Đã đối soát xong";
                        delivery.DonHang.DaThanhToan = actualAmount;

                        var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == delivery.DonHang.MaDonHang);
                        if (thanhToan != null)
                        {
                            thanhToan.TrangThai = "Đã thanh toán";
                            thanhToan.NgayThanhToan = DateTime.Now;
                            thanhToan.SoTien = actualAmount;
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string msg = $"Đối soát thành công {actualAmount:N0} đ từ Shipper cho đơn hàng #{delivery.MaDonHang}! Đơn hàng đã đóng hoàn tất.";
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new
                        {
                            success = true,
                            message = msg,
                            soTien = actualAmount,
                            nguoiDoiSoat = staffName,
                            thoiGian = delivery.ThoiGianDoiSoat.Value.ToString("dd/MM/yyyy HH:mm")
                        });
                    }

                    TempData["SuccessMessage"] = msg;
                    return RedirectToAction("Index", new { selectedId = maGiaoHang });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    if (Request.IsAjaxRequest()) return Json(new { success = false, message = "Lỗi khi đối soát tiền COD: " + ex.Message });
                    TempData["ErrorMessage"] = "Lỗi khi đối soát tiền COD: " + ex.Message;
                    return RedirectToAction("Index", new { selectedId = maGiaoHang });
                }
            }
        }

        // GET: Admin/DeliveryManager/OrderPool (Part 1 & 2: Shipper Order Pool)
        [VLXDAuthorize(Roles = RoleConstants.Shipper)]
        public ActionResult OrderPool(string search, string vehicleFilter, string areaFilter)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            if (!isShipper)
            {
                if (Response != null)
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                }
                TempData["ErrorMessage"] = "Chỉ tài khoản Shipper mới được phép truy cập Hồ Nhận Đơn.";
                return View("~/Views/Shared/Forbidden.cshtml");
            }
            ViewBag.IsShipper = isShipper;

            // Auto-initialize GiaoHang records for any confirmed orders without delivery
            var uninitializedOrders = db.DonHangs
                .Where(o => !db.GiaoHangs.Any(g => g.MaDonHang == o.MaDonHang) && o.TrangThai != "Đã hủy")
                .ToList();
            if (uninitializedOrders.Any())
            {
                foreach (var o in uninitializedOrders)
                {
                    string initialStatus = (o.TrangThai == "Đã xác nhận" || o.TrangThai == "Chờ nhận đơn") ? "Chờ nhận đơn" : "Chờ giao hàng";
                    if (o.TrangThai == "Đã giao") initialStatus = "Đã giao";
                    else if (o.TrangThai == "Đang giao") initialStatus = "Đang giao";

                    db.GiaoHangs.Add(new GiaoHang
                    {
                        MaDonHang = o.MaDonHang,
                        TrangThai = initialStatus,
                        GhiChu = "Tự động khởi tạo phiếu giao hàng cho đơn #" + o.MaDonHang
                    });
                }
                db.SaveChanges();
            }

            // Query unassigned pool deliveries
            var poolList = db.GiaoHangs
                .Include(g => g.DonHang)
                .Include(g => g.DonHang.KhachHang)
                .Include(g => g.DonHang.ChiTietDonHangs)
                .Include(g => g.DonHang.ChiTietDonHangs.Select(c => c.SanPham))
                .Where(g => g.MaNhanVienGiao == null &&
                            (g.TrangThai == "Chờ nhận đơn" || g.TrangThai == "Chờ giao hàng" || g.TrangThai == "Chờ phân công") &&
                            g.DonHang.TrangThai != "Đã hủy" && g.DonHang.TrangThai != "Đã giao" && g.DonHang.TrangThai != "Chờ xác nhận" && g.TrangThai != "Chờ xác nhận")
                .OrderByDescending(g => g.MaGiaoHang)
                .ToList();

            var vm = new OrderPoolIndexViewModel
            {
                CurrentShipperName = currentNv?.HoTen ?? currentTk?.TenDangNhap ?? "Tài xế",
                CurrentShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien,
                SearchTerm = search,
                VehicleFilter = vehicleFilter,
                AreaFilter = areaFilter
            };

            foreach (var g in poolList)
            {
                var dh = g.DonHang;
                if (dh == null) continue;

                var items = dh.ChiTietDonHangs != null ? dh.ChiTietDonHangs.ToList() : new List<ChiTietDonHang>();
                var logistics = LogisticsHelper.AnalyzeOrderLogistics(items, dh.KhuVucGiaoHang);

                // Build materials summary
                var summaryList = new List<string>();
                foreach (var itm in items.Take(3))
                {
                    string spName = itm.SanPham != null ? itm.SanPham.TenSanPham : ("SP#" + itm.MaSanPham);
                    string u = !string.IsNullOrEmpty(itm.DonViTinh) ? itm.DonViTinh : (itm.SanPham != null ? itm.SanPham.DonViTinh : "Cái");
                    summaryList.Add($"{itm.SoLuong} {u} {spName}");
                }
                if (items.Count > 3)
                {
                    summaryList.Add($"+ {items.Count - 3} loại vật liệu khác");
                }
                string matSummary = string.Join(", ", summaryList);

                // Estimate distance
                string dist = "Gần cửa hàng (~3 - 5 km)";
                string addr = (dh.DiaChiGiao ?? "").ToLower();
                string area = dh.KhuVucGiaoHang ?? "Nội thành";
                if (area.Equals("Ngoại thành", StringComparison.OrdinalIgnoreCase))
                {
                    if (addr.Contains("củ chi") || addr.Contains("cần giờ") || addr.Contains("bình dương") || addr.Contains("đồng nai") || addr.Contains("long an"))
                    {
                        dist = "Cách kho ~20 - 35 km (Tuyến ngoại tỉnh/vùng ven)";
                    }
                    else
                    {
                        dist = "Cách kho ~10 - 18 km (Khu vực ngoại thành)";
                    }
                }
                else
                {
                    if (addr.Contains("quận 1") || addr.Contains("quận 3") || addr.Contains("quận 5") || addr.Contains("quận 10") || addr.Contains("bình thạnh") || addr.Contains("phú nhuận"))
                    {
                        dist = "Cách kho ~2 - 4 km (Nội thành trung tâm)";
                    }
                    else
                    {
                        dist = "Cách kho ~5 - 8 km (Nội thành)";
                    }
                }

                var poolItem = new OrderPoolItemViewModel
                {
                    MaGiaoHang = g.MaGiaoHang,
                    MaDonHang = dh.MaDonHang,
                    NgayDat = dh.NgayDat,
                    NguoiNhan = dh.NguoiNhan,
                    SoDienThoaiNhan = dh.SoDienThoaiNhan,
                    DiaChiGiao = dh.DiaChiGiao,
                    KhuVucGiaoHang = area,
                    TongTien = dh.TongTien,
                    PhiVanChuyen = dh.PhiVanChuyen ?? 0,
                    GhiChu = g.GhiChu ?? dh.GhiChu ?? "",
                    TrangThai = g.TrangThai,
                    ChiTietDonHangs = items,
                    LogisticsRec = logistics,
                    EstimatedDistance = dist,
                    MaterialsSummary = matSummary
                };

                // Track counts before filtering
                if (logistics.RecommendedVehicleType == "Xe máy") vm.LightOrdersCount++;
                else if (logistics.RecommendedVehicleType == "Xe ba gác") vm.MediumOrdersCount++;
                else if (logistics.RecommendedVehicleType == "Xe tải") vm.HeavyOrdersCount++;

                // Apply Filters
                bool match = true;
                if (!string.IsNullOrWhiteSpace(search))
                {
                    string kw = search.Trim().ToLower();
                    bool idMatch = dh.MaDonHang.ToString().Contains(kw) || g.MaGiaoHang.ToString().Contains(kw);
                    bool nameMatch = (dh.NguoiNhan ?? "").ToLower().Contains(kw);
                    bool phoneMatch = (dh.SoDienThoaiNhan ?? "").ToLower().Contains(kw);
                    bool addrMatch = (dh.DiaChiGiao ?? "").ToLower().Contains(kw);
                    bool matMatch = matSummary.ToLower().Contains(kw);
                    match = idMatch || nameMatch || phoneMatch || addrMatch || matMatch;
                }

                if (match && !string.IsNullOrWhiteSpace(vehicleFilter))
                {
                    match = logistics.RecommendedVehicleType.Equals(vehicleFilter, StringComparison.OrdinalIgnoreCase);
                }

                if (match && !string.IsNullOrWhiteSpace(areaFilter))
                {
                    match = area.Equals(areaFilter, StringComparison.OrdinalIgnoreCase);
                }

                if (match)
                {
                    vm.PendingOrders.Add(poolItem);
                }
            }

            return View(vm);
        }

        // GET: Admin/DeliveryManager/GetPendingClaimCount (Polling API for real-time notifications - Shipper Only)
        [HttpGet]
        [VLXDAuthorize(Roles = RoleConstants.Shipper)]
        public ActionResult GetPendingClaimCount()
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            if (currentTk == null || !RoleConstants.IsShipper(currentTk.VaiTro))
            {
                if (Response != null)
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                }
                return Json(new { success = false, message = "Chỉ tài khoản Shipper mới có quyền xem Hồ Nhận Đơn." }, JsonRequestBehavior.AllowGet);
            }
            var unassigned = db.GiaoHangs
                .Include(g => g.DonHang)
                .Where(g => g.MaNhanVienGiao == null &&
                            (g.TrangThai == "Chờ nhận đơn" || g.TrangThai == "Chờ giao hàng" || g.TrangThai == "Chờ phân công") &&
                            g.DonHang.TrangThai != "Đã hủy" && g.DonHang.TrangThai != "Đã giao" && g.DonHang.TrangThai != "Chờ xác nhận" && g.TrangThai != "Chờ xác nhận")
                .OrderByDescending(g => g.MaGiaoHang);

            int count = unassigned.Count();
            var latest = unassigned.Select(g => new
            {
                maGiaoHang = g.MaGiaoHang,
                maDonHang = g.MaDonHang,
                nguoiNhan = g.DonHang.NguoiNhan,
                diaChi = g.DonHang.DiaChiGiao,
                tongTien = g.DonHang.TongTien,
                khuVuc = g.DonHang.KhuVucGiaoHang
            }).FirstOrDefault();

            return Json(new
            {
                success = true,
                count = count,
                latest = latest
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/DeliveryManager/ClaimOrder (Part 1.2: Shipper claims order with strict concurrency check - Shipper Only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [VLXDAuthorize(Roles = RoleConstants.Shipper)]
        public ActionResult ClaimOrder(int maGiaoHang)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            if (currentTk == null || !RoleConstants.IsShipper(currentTk.VaiTro))
            {
                string deniedMsg = "Chỉ tài khoản Shipper mới có quyền nhận đơn giao hàng. Admin và Nhân viên chỉ thực hiện phân công điều phối.";
                if (Response != null)
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                }
                if (Request != null && Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = deniedMsg });
                }
                TempData["ErrorMessage"] = deniedMsg;
                return View("~/Views/Shared/Forbidden.cshtml");
            }
            int? staffId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            if (!staffId.HasValue)
            {
                TempData["ErrorMessage"] = "Bạn chưa đăng nhập hoặc không có quyền nhân viên để tiếp nhận đơn hàng này.";
                return RedirectToAction("OrderPool");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                        return RedirectToAction("OrderPool");
                    }

                    // STRICT CONCURRENCY SAFETY: Check if order has already been claimed by another driver!
                    if (delivery.MaNhanVienGiao.HasValue)
                    {
                        var nv = db.NhanViens.Find(delivery.MaNhanVienGiao.Value);
                        string driverName = nv != null ? nv.HoTen : "tài xế khác";
                        TempData["ErrorMessage"] = $"Rất tiếc! Đơn hàng #{delivery.MaDonHang} vừa được {driverName} tiếp nhận trước bạn.";
                        return RedirectToAction("OrderPool");
                    }

                    if (delivery.TrangThai != "Chờ nhận đơn" && delivery.TrangThai != "Chờ giao hàng" && delivery.TrangThai != "Chờ phân công")
                    {
                        TempData["ErrorMessage"] = $"Đơn hàng #{delivery.MaDonHang} hiện không còn ở trạng thái chờ nhận đơn (Trạng thái hiện tại: {delivery.TrangThai}).";
                        return RedirectToAction("OrderPool");
                    }

                    // Assign current shipper & timestamp
                    delivery.MaNhanVienGiao = staffId.Value;
                    delivery.ThoiGianNhanDon = DateTime.Now;
                    delivery.TrangThai = "Đã nhận đơn";

                    if (delivery.DonHang != null)
                    {
                        delivery.DonHang.TrangThai = "Đang soạn hàng";
                        if (!delivery.DonHang.MaNhanVien.HasValue)
                        {
                            delivery.DonHang.MaNhanVien = staffId.Value;
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Tiếp nhận đơn giao #{delivery.MaDonHang} thành công! Đơn hàng đã được đưa vào 'Đơn Giao Của Tôi & Bản Đồ' để bạn tiến hành điều phối phương tiện và giao hàng.";
                    return RedirectToAction("Index", new { selectedId = delivery.MaGiaoHang });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi tiếp nhận đơn hàng: " + ex.Message;
                    return RedirectToAction("OrderPool");
                }
            }
        }

        // POST: Admin/DeliveryManager/AcceptDelivery (Backward compatibility - Shipper Only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [VLXDAuthorize(Roles = RoleConstants.Shipper)]
        public ActionResult AcceptDelivery(int maGiaoHang)
        {
            return ClaimOrder(maGiaoHang);
        }

        // POST: Admin/DeliveryManager/CompleteDelivery (Part 1.5 & Part 2: Confirm delivery with receipt photo)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CompleteDelivery(int maGiaoHang, System.Web.HttpPostedFileBase hinhAnhXacNhan, string ghiChu, string returnUrl = null)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                        return RedirectToAction("Index");
                    }

                    var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
                    var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
                    bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
                    int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

                    if (isShipper && myShipperId.HasValue && delivery.MaNhanVienGiao.HasValue && delivery.MaNhanVienGiao.Value != myShipperId.Value)
                    {
                        TempData["ErrorMessage"] = "Bạn không có quyền hoàn tất đơn giao hàng của tài xế khác!";
                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                        return RedirectToAction("Index");
                    }

                    // Save proof picture if uploaded
                    if (hinhAnhXacNhan != null && hinhAnhXacNhan.ContentLength > 0)
                    {
                        string ext = System.IO.Path.GetExtension(hinhAnhXacNhan.FileName);
                        string fileName = $"delivery_{maGiaoHang}_{DateTime.Now.Ticks}{ext}";
                        string folder = Server.MapPath("~/Uploads/Deliveries/");
                        if (!System.IO.Directory.Exists(folder))
                        {
                            System.IO.Directory.CreateDirectory(folder);
                        }
                        string fullPath = System.IO.Path.Combine(folder, fileName);
                        hinhAnhXacNhan.SaveAs(fullPath);
                        delivery.HinhAnhXacNhan = "/Uploads/Deliveries/" + fileName;
                    }

                    delivery.TrangThai = "Đã giao";
                    delivery.NgayGiao = DateTime.Now;
                    if (!string.IsNullOrWhiteSpace(ghiChu))
                    {
                        delivery.GhiChu = ghiChu.Trim();
                    }

                    var donHang = delivery.DonHang;
                    if (donHang != null)
                    {
                        donHang.TrangThai = "Đã giao";

                        // Collect payment if not fully paid
                        var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == donHang.MaDonHang);
                        if (thanhToan != null)
                        {
                            thanhToan.TrangThai = "Đã thanh toán";
                            thanhToan.NgayThanhToan = DateTime.Now;
                            if (delivery.MaNhanVienGiao.HasValue && !thanhToan.MaNhanVien.HasValue)
                            {
                                thanhToan.MaNhanVien = delivery.MaNhanVienGiao.Value;
                            }
                        }
                        donHang.DaThanhToan = donHang.TongTien;

                        // STRICT INVENTORY RULE: Deduct stock ONLY upon actual delivery!
                        LogisticsHelper.DeductInventoryForOrder(db, donHang.MaDonHang);
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Đã xác nhận giao hàng thành công đơn #{delivery.MaDonHang} kèm biên bản/chữ ký. Tồn kho đã được trừ thực tế.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi xác nhận giao hàng: " + ex.Message;
                }
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", new { selectedId = maGiaoHang });
        }

        // POST: Admin/DeliveryManager/ToggleVehicleStatus (Part 3.1)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleVehicleStatus(int id)
        {
            var pt = db.PhuongTiens.Find(id);
            if (pt != null)
            {
                pt.TrangThai = (pt.TrangThai == "Đang hoạt động") ? "Nghỉ" : "Đang hoạt động";
                db.SaveChanges();
                string msg = $"Đã cập nhật trạng thái phương tiện '{pt.TenPhuongTien}' thành '{pt.TrangThai}'.";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, vehicleId = id, newStatus = pt.TrangThai, message = msg });
                }
                TempData["SuccessMessage"] = msg;
            }
            else
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Không tìm thấy phương tiện #" + id });
                }
            }
            return RedirectToAction("Index");
        }

        // GET: Admin/DeliveryManager/GetVehicleJson/5
        [HttpGet]
        public ActionResult GetVehicleJson(int id)
        {
            var pt = db.PhuongTiens.Find(id);
            if (pt == null)
            {
                return Json(new { success = false, message = "Không tìm thấy phương tiện #" + id }, JsonRequestBehavior.AllowGet);
            }
            return Json(new
            {
                success = true,
                vehicle = new
                {
                    maPhuongTien = pt.MaPhuongTien,
                    tenPhuongTien = pt.TenPhuongTien,
                    loaiXe = pt.LoaiXe,
                    bienSo = pt.BienSo,
                    taiTrongKg = pt.TaiTrongKg,
                    theTichToiDaM3 = pt.TheTichToiDaM3,
                    trangThai = pt.TrangThai,
                    ghiChu = pt.GhiChu
                }
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/DeliveryManager/SaveVehicle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveVehicle(PhuongTien model)
        {
            if (string.IsNullOrWhiteSpace(model.TenPhuongTien))
            {
                return Json(new { success = false, message = "Vui lòng nhập tên phương tiện." });
            }
            if (string.IsNullOrWhiteSpace(model.LoaiXe))
            {
                return Json(new { success = false, message = "Vui lòng chọn loại xe (Xe máy, Xe ba gác, Xe tải)." });
            }
            if (string.IsNullOrWhiteSpace(model.BienSo))
            {
                return Json(new { success = false, message = "Vui lòng nhập biển số xe." });
            }
            if (model.TaiTrongKg <= 0)
            {
                return Json(new { success = false, message = "Tải trọng xe phải lớn hơn 0 kg." });
            }

            string bienSoClean = model.BienSo.Trim();
            bool duplicatePlate = db.PhuongTiens.Any(p => p.BienSo == bienSoClean && p.MaPhuongTien != model.MaPhuongTien);
            if (duplicatePlate)
            {
                return Json(new { success = false, message = $"Biển số xe '{bienSoClean}' đã tồn tại trong hệ thống. Vui lòng kiểm tra lại." });
            }

            // Safe parsing for volume (supports both '.' and ',' across cultures)
            double? parsedVolume = model.TheTichToiDaM3;
            string rawVolume = Request["TheTichToiDaM3"];
            if (!string.IsNullOrWhiteSpace(rawVolume))
            {
                rawVolume = rawVolume.Trim().Replace(',', '.');
                if (double.TryParse(rawVolume, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double v))
                {
                    parsedVolume = v;
                }
            }

            if (model.MaPhuongTien == 0)
            {
                // Thêm mới phương tiện
                var newPt = new PhuongTien
                {
                    TenPhuongTien = model.TenPhuongTien.Trim(),
                    LoaiXe = model.LoaiXe.Trim(),
                    BienSo = bienSoClean,
                    TaiTrongKg = model.TaiTrongKg,
                    TheTichToiDaM3 = parsedVolume,
                    TrangThai = string.IsNullOrWhiteSpace(model.TrangThai) ? "Đang hoạt động" : model.TrangThai.Trim(),
                    GhiChu = model.GhiChu?.Trim()
                };
                db.PhuongTiens.Add(newPt);
                db.SaveChanges();

                string msg = $"Thêm mới phương tiện '{newPt.TenPhuongTien}' ({newPt.BienSo}) thành công!";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, isNew = true, vehicleId = newPt.MaPhuongTien, message = msg });
                }
                TempData["SuccessMessage"] = msg;
                return RedirectToAction("Index");
            }
            else
            {
                // Cập nhật phương tiện hiện có
                var pt = db.PhuongTiens.Find(model.MaPhuongTien);
                if (pt == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy phương tiện cần cập nhật." });
                }

                pt.TenPhuongTien = model.TenPhuongTien.Trim();
                pt.LoaiXe = model.LoaiXe.Trim();
                pt.BienSo = bienSoClean;
                pt.TaiTrongKg = model.TaiTrongKg;
                pt.TheTichToiDaM3 = parsedVolume;
                if (!string.IsNullOrWhiteSpace(model.TrangThai))
                {
                    pt.TrangThai = model.TrangThai.Trim();
                }
                pt.GhiChu = model.GhiChu?.Trim();
                db.SaveChanges();

                string msg = $"Cập nhật thông tin phương tiện '{pt.TenPhuongTien}' thành công!";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, isNew = false, vehicleId = pt.MaPhuongTien, message = msg });
                }
                TempData["SuccessMessage"] = msg;
                return RedirectToAction("Index");
            }
        }

        // POST: Admin/DeliveryManager/DeleteVehicle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteVehicle(int id)
        {
            var pt = db.PhuongTiens.Find(id);
            if (pt == null)
            {
                return Json(new { success = false, message = "Không tìm thấy phương tiện #" + id });
            }

            bool hasDeliveries = db.GiaoHangs.Any(g => g.MaPhuongTien == id);
            if (hasDeliveries)
            {
                pt.TrangThai = "Ngừng hoạt động";
                db.SaveChanges();
                string msg = $"Phương tiện '{pt.TenPhuongTien}' đã có lịch sử đơn giao hàng trong hệ thống. Đã chuyển trạng thái sang 'Ngừng hoạt động' để bảo toàn dữ liệu lịch sử.";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, isDeactivated = true, message = msg });
                }
                TempData["SuccessMessage"] = msg;
                return RedirectToAction("Index");
            }
            else
            {
                string name = pt.TenPhuongTien;
                db.PhuongTiens.Remove(pt);
                db.SaveChanges();
                string msg = $"Đã xóa vĩnh viễn phương tiện '{name}' khỏi hệ thống.";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, isDeleted = true, message = msg });
                }
                TempData["SuccessMessage"] = msg;
                return RedirectToAction("Index");
            }
        }

        // GET: Admin/DeliveryManager/GetFleetSnapshotJson
        [HttpGet]
        public ActionResult GetFleetSnapshotJson()
        {
            var list = db.PhuongTiens
                .OrderBy(p => p.MaPhuongTien)
                .Select(p => new
                {
                    maPhuongTien = p.MaPhuongTien,
                    tenPhuongTien = p.TenPhuongTien,
                    loaiXe = p.LoaiXe,
                    bienSo = p.BienSo,
                    taiTrongKg = p.TaiTrongKg,
                    theTichToiDaM3 = p.TheTichToiDaM3,
                    trangThai = p.TrangThai,
                    ghiChu = p.GhiChu
                })
                .ToList();

            return Json(new
            {
                success = true,
                total = list.Count,
                active = list.Count(v => v.trangThai == "Đang hoạt động"),
                resting = list.Count(v => v.trangThai == "Nghỉ"),
                vehicles = list
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/DeliveryManager/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(int maGiaoHang, string trangThai, string ghiChu, double? viDo, double? kinhDo)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            if (IsPickupStatus(trangThai) && !isShipper)
            {
                string pickupDenied = "Chỉ tài khoản Shipper mới có quyền xác nhận đã lấy hàng từ cửa hàng.";
                if (Response != null)
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                }
                if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = pickupDenied });
                TempData["ErrorMessage"] = pickupDenied;
                return RedirectToAction("Index", new { selectedId = maGiaoHang });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy mã giao hàng #" + maGiaoHang;
                        return RedirectToAction("Index");
                    }

                    if (isShipper && myShipperId.HasValue && delivery.MaNhanVienGiao.HasValue && delivery.MaNhanVienGiao.Value != myShipperId.Value)
                    {
                        string denied = "Bạn không có quyền cập nhật chuyến giao hàng của tài xế khác!";
                        if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = denied });
                        TempData["ErrorMessage"] = denied;
                        return RedirectToAction("Index");
                    }

                    if (IsPickupStatus(trangThai) && !delivery.MaNhanVienGiao.HasValue)
                    {
                        string notClaimed = "Đơn hàng chưa có Shipper tiếp nhận, không thể xác nhận đã lấy hàng.";
                        if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = notClaimed });
                        TempData["ErrorMessage"] = notClaimed;
                        return RedirectToAction("Index", new { selectedId = maGiaoHang });
                    }

                    // RÀNG BUỘC NGHIỆP VỤ: Tuyệt đối chỉ khi có Shipper nhận đơn mới cho phép bắt đầu vận chuyển
                    bool isTransportStep = trangThai == "Đang giao" || trangThai == "Đang vận chuyển" || trangThai == "Đã tới nơi" || trangThai == "Đã giao";
                    if (isTransportStep)
                    {
                        if (!LogisticsHelper.CanStartDelivery(delivery, out string reason))
                        {
                            if (Request != null && Request.IsAjaxRequest()) return Json(new { success = false, message = reason });
                            TempData["ErrorMessage"] = reason;
                            return RedirectToAction("Index", new { selectedId = maGiaoHang });
                        }
                    }

                    delivery.TrangThai = IsPickupStatus(trangThai) ? "Shipper đã nhận hàng" : trangThai;
                    if (!string.IsNullOrWhiteSpace(ghiChu))
                    {
                        delivery.GhiChu = ghiChu.Trim();
                    }

                    if (viDo.HasValue && kinhDo.HasValue && viDo.Value != 0 && kinhDo.Value != 0)
                    {
                        delivery.ViDo = viDo.Value;
                        delivery.KinhDo = kinhDo.Value;
                    }

                    var donHang = delivery.DonHang;

                    // Sync DonHang status according to business logic
                    if (IsPickupStatus(trangThai))
                    {
                        delivery.ThoiGianLayHang = DateTime.Now;
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Shipper đã nhận hàng";
                        }
                    }
                    else if (trangThai == "Đang giao")
                    {
                        delivery.NgayGiao = DateTime.Now;
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Đang giao";
                        }
                    }
                    else if (trangThai == "Đã giao")
                    {
                        delivery.NgayGiao = DateTime.Now;
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Đã giao";
                            // Sync payment if cash on delivery
                            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == donHang.MaDonHang);
                            if (thanhToan != null && thanhToan.TrangThai != "Đã thanh toán")
                            {
                                thanhToan.TrangThai = "Đã thanh toán";
                            }
                            donHang.DaThanhToan = donHang.TongTien;

                            // STRICT INVENTORY RULE: Deduct stock only upon delivery!
                            LogisticsHelper.DeductInventoryForOrder(db, donHang.MaDonHang);
                        }
                    }
                    else if (trangThai == "Đã hủy")
                    {
                        if (donHang != null && donHang.TrangThai != "Đã hủy")
                        {
                            donHang.TrangThai = "Đã hủy";
                            // STRICT INVENTORY RULE: Restore stock ONLY IF it was already deducted!
                            LogisticsHelper.RestoreInventoryForOrder(db, donHang.MaDonHang);
                        }
                    }
                    // "Giao thất bại": keep order as is or flag note, do not mark as completed

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Đã cập nhật trạng thái chuyến giao #{maGiaoHang} thành '{trangThai}'.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi cập nhật trạng thái giao hàng: " + ex.Message;
                }
            }

            return RedirectToAction("Index", new { selectedId = maGiaoHang });
        }

        // POST: Admin/DeliveryManager/SaveCoordinates
        [HttpPost]
        public ActionResult SaveCoordinates(int maGiaoHang, double viDo, double kinhDo)
        {
            var delivery = db.GiaoHangs.Find(maGiaoHang);
            if (delivery == null)
            {
                return Json(new { success = false, message = "Không tìm thấy chuyến giao hàng." });
            }

            delivery.ViDo = viDo;
            delivery.KinhDo = kinhDo;
            db.SaveChanges();

            return Json(new { success = true, message = "Đã lưu tọa độ bản đồ thành công." });
        }

        // POST: Admin/DeliveryManager/RejectAssignedOrder
        // Shipper declines/releases an accepted or assigned order back to OrderPool before transport starts
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RejectAssignedOrder(int maGiaoHang, string lyDoTuChoi = null)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                        return RedirectToAction("Index");
                    }

                    if (isShipper && myShipperId.HasValue && delivery.MaNhanVienGiao.HasValue && delivery.MaNhanVienGiao.Value != myShipperId.Value)
                    {
                        TempData["ErrorMessage"] = "Bạn không có quyền từ chối đơn giao hàng của tài xế khác!";
                        return RedirectToAction("Index");
                    }

                    if (delivery.TrangThai == "Đang giao" || delivery.TrangThai == "Đã tới nơi" || delivery.TrangThai == "Đã giao")
                    {
                        TempData["ErrorMessage"] = "Chuyến hàng đã bắt đầu vận chuyển/hoàn tất. Nếu phát sinh vấn đề trên đường, vui lòng dùng chức năng 'Báo cáo sự cố / Giao thất bại'.";
                        return RedirectToAction("Index", new { selectedId = maGiaoHang });
                    }

                    string actorName = currentNv?.HoTen ?? currentTk?.TenDangNhap ?? "Shipper";
                    string reasonText = string.IsNullOrWhiteSpace(lyDoTuChoi)
                        ? "Shipper bận / quá tải / không phù hợp phương tiện"
                        : lyDoTuChoi.Trim();

                    delivery.MaNhanVienTuChoi = delivery.MaNhanVienGiao ?? myShipperId;
                    delivery.MaNhanVienGiao = null;
                    delivery.MaPhuongTien = null;
                    delivery.ThoiGianNhanDon = null;
                    delivery.TrangThai = "Chờ nhận đơn";
                    delivery.PhanLoaiSuCo = "Shipper từ chối nhận đơn";
                    delivery.LyDoThatBai = reasonText;
                    delivery.ThoiGianSuCo = DateTime.Now;
                    delivery.TrangThaiXuLySuCo = "Chờ điều phối lại";
                    delivery.GhiChu = (string.IsNullOrEmpty(delivery.GhiChu) ? "" : delivery.GhiChu + " | ") +
                                      $"[{actorName} từ chối/trả đơn về Pool - {DateTime.Now:dd/MM HH:mm}]: {reasonText}";

                    if (delivery.DonHang != null && delivery.DonHang.TrangThai != "Đã hủy")
                    {
                        delivery.DonHang.TrangThai = "Đã xác nhận";
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Đã trả chuyến giao hàng #{delivery.MaDonHang} về Bể Đơn Chờ (Order Pool) để tài xế khác tiếp nhận.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi trả đơn về Pool: " + ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        // POST: Admin/DeliveryManager/ReportDeliveryException
        // Handles Delivery Failure / Customer Rejection / Damaged-Shortage goods during delivery
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ReportDeliveryException(int maGiaoHang, string phanLoaiSuCo, string lyDoThatBai, string huongXuLy = "Giao thất bại")
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);
            int? myShipperId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            if (string.IsNullOrWhiteSpace(lyDoThatBai))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập mô tả chi tiết nguyên nhân sự cố giao hàng.";
                return RedirectToAction("Index", new { selectedId = maGiaoHang });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
                    if (delivery == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                        return RedirectToAction("Index");
                    }

                    if (isShipper && myShipperId.HasValue && delivery.MaNhanVienGiao.HasValue && delivery.MaNhanVienGiao.Value != myShipperId.Value)
                    {
                        TempData["ErrorMessage"] = "Bạn không có quyền báo cáo sự cố cho chuyến giao hàng của tài xế khác!";
                        return RedirectToAction("Index");
                    }

                    string actorName = currentNv?.HoTen ?? currentTk?.TenDangNhap ?? "Shipper";
                    string category = string.IsNullOrWhiteSpace(phanLoaiSuCo) ? "Giao thất bại" : phanLoaiSuCo.Trim();
                    string detail = lyDoThatBai.Trim();

                    delivery.SoLanGiaoThatBai += 1;
                    delivery.PhanLoaiSuCo = category;
                    delivery.LyDoThatBai = detail;
                    delivery.ThoiGianSuCo = DateTime.Now;
                    delivery.GhiChu = (string.IsNullOrEmpty(delivery.GhiChu) ? "" : delivery.GhiChu + " | ") +
                                      $"[Sự cố #{delivery.SoLanGiaoThatBai} - {category} ({DateTime.Now:dd/MM HH:mm}) bởi {actorName}]: {detail}";

                    var donHang = delivery.DonHang;
                    bool isReschedule = string.Equals(huongXuLy, "Chờ giao lại", StringComparison.OrdinalIgnoreCase);

                    if (isReschedule)
                    {
                        delivery.TrangThai = "Chờ giao lại";
                        delivery.TrangThaiXuLySuCo = "Chờ hẹn giao lại";
                        if (donHang != null)
                        {
                            donHang.TrangThai = "Chờ giao lại";
                        }

                        db.SaveChanges();
                        transaction.Commit();
                        TempData["SuccessMessage"] = $"Đã ghi nhận sự cố '{category}' cho đơn #{delivery.MaDonHang} và chuyển sang trạng thái 'Chờ giao lại'.";
                    }
                    else
                    {
                        delivery.TrangThai = "Giao thất bại";
                        delivery.TrangThaiXuLySuCo = "Chờ Admin xử lý";

                        bool stockRestored = false;
                        if (donHang != null)
                        {
                            stockRestored = LogisticsHelper.RestoreInventoryForOrder(db, donHang.MaDonHang);
                            donHang.TrangThai = "Giao thất bại";
                            donHang.LyDoHuy = $"{category}: {detail}";

                            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == donHang.MaDonHang);
                            decimal paidAmount = Math.Max(donHang.DaThanhToan ?? 0m,
                                thanhToan != null && thanhToan.TrangThai == "Đã thanh toán" ? thanhToan.SoTien : 0m);

                            if (paidAmount > 0)
                            {
                                donHang.SoTienHoan = paidAmount;
                                if (thanhToan != null) thanhToan.TrangThai = "Chờ hoàn tiền";
                            }
                            else if (thanhToan != null)
                            {
                                thanhToan.TrangThai = "Đã hủy";
                            }
                        }

                        db.SaveChanges();
                        transaction.Commit();

                        string restockText = stockRestored ? " Đã hoàn trả tồn kho." : "";
                        TempData["SuccessMessage"] = $"Đã báo cáo sự cố '{category}' (Lần {delivery.SoLanGiaoThatBai}) cho đơn #{delivery.MaDonHang} và thông báo tới Admin/Bán hàng.{restockText}";
                    }
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi báo cáo sự cố giao hàng: " + ex.Message;
                }
            }

            return RedirectToAction("Index", new { selectedId = maGiaoHang });
        }

        // POST: Admin/DeliveryManager/AdminResetFailedToPool
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdminResetFailedToPool(int maGiaoHang, string ghiChu = null)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            if (currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro))
            {
                TempData["ErrorMessage"] = "Chỉ Admin hoặc Nhân viên điều phối mới có quyền đưa đơn sự cố trở lại Bể Đơn Chờ.";
                return RedirectToAction("Index", new { selectedId = maGiaoHang });
            }

            var delivery = db.GiaoHangs.Include(g => g.DonHang).FirstOrDefault(g => g.MaGiaoHang == maGiaoHang);
            if (delivery == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy chuyến giao hàng #" + maGiaoHang;
                return RedirectToAction("Index");
            }

            delivery.MaNhanVienGiao = null;
            delivery.MaPhuongTien = null;
            delivery.ThoiGianNhanDon = null;
            delivery.TrangThai = "Chờ nhận đơn";
            delivery.TrangThaiXuLySuCo = "Đã xử lý - Đưa lại Pool";
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                delivery.GhiChu = (string.IsNullOrEmpty(delivery.GhiChu) ? "" : delivery.GhiChu + " | ") +
                                  $"[Admin điều phối lại - {DateTime.Now:dd/MM HH:mm}]: {ghiChu.Trim()}";
            }

            if (delivery.DonHang != null)
            {
                delivery.DonHang.TrangThai = "Đã xác nhận";
            }

            db.SaveChanges();
            TempData["SuccessMessage"] = $"Đã khôi phục chuyến giao #{maGiaoHang} (Đơn #{delivery.MaDonHang}) về Bể Đơn Chờ (Order Pool).";
            return RedirectToAction("Index", new { selectedId = maGiaoHang });
        }

        // GET: Admin/DeliveryManager/GetDeliveryExceptionsJson
        [HttpGet]
        public ActionResult GetDeliveryExceptionsJson()
        {
            var exceptions = db.GiaoHangs
                .Include(g => g.DonHang)
                .Include(g => g.NhanVienGiao)
                .Where(g => g.TrangThai == "Giao thất bại" ||
                            g.TrangThai == "Chờ giao lại" ||
                            g.TrangThaiXuLySuCo == "Chờ Admin xử lý" ||
                            g.TrangThaiXuLySuCo == "Chờ điều phối lại")
                .OrderByDescending(g => g.ThoiGianSuCo ?? g.NgayGiao ?? DateTime.Now)
                .Take(10)
                .ToList()
                .Select(g => new
                {
                    maGiaoHang = g.MaGiaoHang,
                    maDonHang = g.MaDonHang,
                    nguoiNhan = g.DonHang != null ? g.DonHang.NguoiNhan : "",
                    shipper = g.NhanVienGiao != null ? g.NhanVienGiao.HoTen : "Đã trả về Pool",
                    trangThai = g.TrangThai,
                    phanLoaiSuCo = g.PhanLoaiSuCo ?? "Sự cố giao hàng",
                    lyDoThatBai = g.LyDoThatBai ?? g.GhiChu,
                    soLanGiaoThatBai = g.SoLanGiaoThatBai,
                    trangThaiXuLySuCo = g.TrangThaiXuLySuCo ?? "",
                    thoiGianSuCo = g.ThoiGianSuCo?.ToString("HH:mm dd/MM") ?? ""
                })
                .ToList();

            return Json(new
            {
                success = true,
                count = exceptions.Count,
                items = exceptions
            }, JsonRequestBehavior.AllowGet);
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
