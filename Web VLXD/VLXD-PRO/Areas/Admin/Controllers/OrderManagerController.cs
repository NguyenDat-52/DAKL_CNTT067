using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,SALES,EMPLOYEE")]
    public class OrderManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/OrderManager
        public ActionResult Index(string search, string status, DateTime? fromDate, DateTime? toDate, bool? henGiaoNgayMai, string timeFilter = "all")
        {
            var tr = TimeFilterHelper.Resolve(timeFilter, fromDate, toDate, "all");

            var query = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.NhanVien)
                .Include(d => d.ThanhToans.Select(t => t.NhanVien))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                if (int.TryParse(kw, out int orderId))
                {
                    query = query.Where(o => o.MaDonHang == orderId);
                }
                else
                {
                    query = query.Where(o => o.NguoiNhan.Contains(kw) || o.SoDienThoaiNhan.Contains(kw));
                }
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(o => o.TrangThai == status);
            }

            if (henGiaoNgayMai.HasValue && henGiaoNgayMai.Value)
            {
                query = query.Where(o => o.HenGiaoNgayMai);
            }

            if (tr.FromDate.HasValue)
            {
                var fDate = tr.FromDate.Value;
                query = query.Where(o => o.NgayDat >= fDate);
            }

            if (tr.ToDate.HasValue)
            {
                var tDate = tr.ToDate.Value;
                query = query.Where(o => o.NgayDat <= tDate);
            }

            var orders = query.OrderByDescending(o => o.NgayDat).ToList();

            // Check stock status for pending orders (Part 1.1 & Bulk Orders)
            var stockStatusDict = new System.Collections.Generic.Dictionary<int, OrderStockCheckResult>();
            foreach (var o in orders.Where(o => o.TrangThai == "Chờ xác nhận" || o.TrangThai == "Chờ Admin đặt thêm hàng"))
            {
                stockStatusDict[o.MaDonHang] = LogisticsHelper.CheckOrderStock(db, o.MaDonHang);
            }
            ViewBag.StockStatusDict = stockStatusDict;

            ViewBag.CurrentSearch = search;
            ViewBag.CurrentStatus = status;
            ViewBag.HenGiaoNgayMai = henGiaoNgayMai ?? false;
            ViewBag.TimeFilter = tr.TimeFilter;
            ViewBag.FilterTitle = tr.FilterLabel;
            ViewBag.FromDate = tr.FromDateInput;
            ViewBag.ToDate = tr.ToDateInput;

            return View(orders);
        }

        // POST: Admin/OrderManager/SetTomorrowDelivery (Part 3)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetTomorrowDelivery(int orderId)
        {
            var donHang = db.DonHangs.Find(orderId);
            if (donHang == null)
            {
                if (Request.IsAjaxRequest()) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            donHang.HenGiaoNgayMai = true;
            donHang.NgayHenGiao = DateTime.Today.AddDays(1);
            db.SaveChanges();

            string msg = $"Đã thiết lập Hẹn giao ngày mai ({donHang.NgayHenGiao.Value.ToString("dd/MM/yyyy")}) cho đơn hàng #{orderId}!";
            if (Request.IsAjaxRequest()) return Json(new { success = true, message = msg, ngayHenGiao = donHang.NgayHenGiao.Value.ToString("dd/MM/yyyy") });
            TempData["SuccessMessage"] = msg;
            return RedirectToAction("Detail", new { id = orderId });
        }

        // POST: Admin/OrderManager/UpdateShippingFee (Part 3: Flexible Shipping Fee Engine)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateShippingFee(int orderId, decimal phiVanChuyen, string quyCachTinhPhi)
        {
            var donHang = db.DonHangs.Include(o => o.ChiTietDonHangs).FirstOrDefault(o => o.MaDonHang == orderId);
            if (donHang == null)
            {
                if (Request.IsAjaxRequest()) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            decimal oldFee = donHang.PhiVanChuyen ?? 0;
            donHang.PhiVanChuyen = Math.Max(0, phiVanChuyen);
            donHang.QuyCachTinhPhi = string.IsNullOrWhiteSpace(quyCachTinhPhi) ? "KhuVuc" : quyCachTinhPhi.Trim();

            // Recalculate grand total
            decimal subtotal = donHang.ChiTietDonHangs.Sum(c => c.DonGia * c.SoLuong);
            donHang.TongTien = subtotal + (donHang.PhiVanChuyen ?? 0);

            // Sync payment amount if exists and not yet completed
            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == orderId);
            if (thanhToan != null && thanhToan.TrangThai != "Đã thanh toán")
            {
                thanhToan.SoTien = donHang.TongTien;
            }

            db.SaveChanges();

            string msg = $"Đã cập nhật phí vận chuyển đơn #{orderId} thành {(donHang.PhiVanChuyen ?? 0):N0} đ (Quy cách: {donHang.QuyCachTinhPhi}).";
            if (Request.IsAjaxRequest())
            {
                return Json(new
                {
                    success = true,
                    message = msg,
                    phiVanChuyen = donHang.PhiVanChuyen,
                    quyCach = donHang.QuyCachTinhPhi,
                    tongTien = donHang.TongTien
                });
            }

            TempData["SuccessMessage"] = msg;
            return RedirectToAction("Detail", new { id = orderId });
        }

        // GET: Admin/OrderManager/Detail/5
        public ActionResult Detail(int id)
        {
            var donHang = db.DonHangs
                .Include(o => o.KhachHang)
                .Include(o => o.NhanVien)
                .Include(o => o.ChiTietDonHangs.Select(c => c.SanPham))
                .FirstOrDefault(o => o.MaDonHang == id);

            if (donHang == null)
            {
                return HttpNotFound();
            }

            ViewBag.ThanhToan = db.ThanhToans.Include(t => t.NhanVien).FirstOrDefault(t => t.MaDonHang == id);
            ViewBag.GiaoHang = db.GiaoHangs.Include(g => g.NhanVienGiao).Include(g => g.PhuongTien).FirstOrDefault(g => g.MaDonHang == id);

            // Stock check & Logistics recommendation (Part 1 & Part 3)
            ViewBag.StockCheck = LogisticsHelper.CheckOrderStock(db, id);
            ViewBag.LogisticsRec = LogisticsHelper.AnalyzeOrderLogistics(donHang.ChiTietDonHangs, donHang.KhuVucGiaoHang);

            return View(donHang);
        }

        // GET: Admin/OrderManager/GetAdminOrderDetailJson/5
        [HttpGet]
        public ActionResult GetAdminOrderDetailJson(int id)
        {
            var donHang = db.DonHangs
                .Include(o => o.KhachHang)
                .Include(o => o.NhanVien)
                .Include(o => o.ChiTietDonHangs.Select(c => c.SanPham))
                .FirstOrDefault(o => o.MaDonHang == id);

            if (donHang == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng #" + id }, JsonRequestBehavior.AllowGet);
            }

            var stockCheck = LogisticsHelper.CheckOrderStock(db, id);
            var logistics = LogisticsHelper.AnalyzeOrderLogistics(donHang.ChiTietDonHangs, donHang.KhuVucGiaoHang);
            var thanhToan = db.ThanhToans.Include(t => t.NhanVien).FirstOrDefault(t => t.MaDonHang == id);
            var giaoHang = db.GiaoHangs.Include(g => g.NhanVienGiao).Include(g => g.PhuongTien).FirstOrDefault(g => g.MaDonHang == id);

            var items = donHang.ChiTietDonHangs.Select(c =>
            {
                var sDetail = stockCheck.Items.FirstOrDefault(i => i.MaSanPham == c.MaSanPham);
                return new
                {
                    maSanPham = c.MaSanPham,
                    tenSanPham = c.SanPham != null ? c.SanPham.TenSanPham : "Sản phẩm #" + c.MaSanPham,
                    donViTinh = c.DonViTinh ?? (c.SanPham != null ? c.SanPham.DonViTinh : ""),
                    soLuong = c.SoLuong,
                    tonKhoHienTai = sDetail != null ? sDetail.SoLuongTon : (c.SanPham != null ? c.SanPham.SoLuongTon : 0),
                    isSufficient = sDetail != null ? sDetail.IsSufficient : true,
                    soLuongThieu = sDetail != null ? sDetail.SoLuongThieu : 0,
                    donGia = c.DonGia,
                    thanhTien = c.SoLuong * c.DonGia,
                    hinhAnh = c.SanPham != null ? c.SanPham.HinhAnh : ""
                };
            }).ToList();

            return Json(new
            {
                success = true,
                order = new
                {
                    maDonHang = donHang.MaDonHang,
                    ngayDat = donHang.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    nguoiNhan = donHang.NguoiNhan,
                    soDienThoai = donHang.SoDienThoaiNhan,
                    diaChi = donHang.DiaChiGiao,
                    khuVuc = donHang.KhuVucGiaoHang ?? "Nội thành",
                    phiVanChuyen = donHang.PhiVanChuyen,
                    tongTien = donHang.TongTien,
                    trangThai = donHang.TrangThai,
                    daTruKho = donHang.DaTruKho,
                    ghiChu = donHang.GhiChu,
                    isStockSufficient = stockCheck.IsStockSufficient,
                    missingItemsCount = stockCheck.MissingItemsCount,
                    thanhToan = new
                    {
                        phuongThuc = thanhToan?.PhuongThuc ?? "Chưa thanh toán",
                        trangThai = thanhToan?.TrangThai ?? "Chưa thanh toán",
                        nguoiThu = thanhToan?.NhanVien?.HoTen ?? (donHang.NhanVien?.HoTen ?? "Chưa có")
                    },
                    giaoHang = new
                    {
                        trangThai = giaoHang?.TrangThai ?? "Chờ giao",
                        shipper = giaoHang?.NhanVienGiao?.HoTen ?? "Chờ nhận đơn",
                        xe = giaoHang?.PhuongTien?.TenPhuongTien ?? "Chưa gán xe",
                        bienSo = giaoHang?.PhuongTien?.BienSo ?? ""
                    },
                    logistics = new
                    {
                        recommendedVehicle = logistics.RecommendedVehicleType,
                        totalWeightKg = logistics.TotalWeightKg,
                        vehicleReason = logistics.RecommendationReason
                    },
                    items = items
                }
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Admin/OrderManager/ConfirmOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmOrder(int id, string returnUrl = null)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs.Include(o => o.ChiTietDonHangs).FirstOrDefault(o => o.MaDonHang == id);
                    if (donHang == null)
                    {
                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = false, message = "Không tìm thấy đơn hàng #" + id });
                        }
                        return HttpNotFound();
                    }

                    var stockCheck = LogisticsHelper.CheckOrderStock(db, id);
                    if (!stockCheck.IsStockSufficient)
                    {
                        string shortageMsg = $"Kho không đủ hàng ({stockCheck.MissingItemsCount} mặt hàng thiếu). Vui lòng nhập thêm hàng trước khi xác nhận đơn.";
                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = false, isShortage = true, message = shortageMsg });
                        }
                        TempData["ErrorMessage"] = shortageMsg;
                        return RedirectToAction("Detail", new { id });
                    }

                    var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
                    var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
                    int? staffId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

                    donHang.TrangThai = "Đã xác nhận";
                    if (!donHang.MaNhanVien.HasValue) donHang.MaNhanVien = staffId;

                    // Ensure GiaoHang is initialized in "Chờ nhận đơn"
                    var gh = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == id);
                    if (gh == null)
                    {
                        gh = new GiaoHang
                        {
                            MaDonHang = id,
                            TrangThai = "Chờ nhận đơn",
                            GhiChu = "Đơn đã duyệt đủ hàng, chờ Shipper nhận đơn giao."
                        };
                        db.GiaoHangs.Add(gh);
                    }
                    else
                    {
                        if (gh.TrangThai == "Chờ giao hàng" || gh.TrangThai == "Chờ nhận đơn" || gh.TrangThai == "Chờ xác nhận" || string.IsNullOrEmpty(gh.TrangThai))
                        {
                            gh.TrangThai = "Chờ nhận đơn";
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string successMsg = $"Đã xác nhận đơn hàng #{id} thành công! Đơn hàng đã chuyển sang trạng thái chờ Shipper tiếp nhận.";
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = true, orderId = id, newStatus = "Đã xác nhận", message = successMsg });
                    }
                    TempData["SuccessMessage"] = successMsg;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    string errorMsg = "Lỗi khi xác nhận đơn hàng: " + ex.Message;
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = errorMsg });
                    }
                    TempData["ErrorMessage"] = errorMsg;
                }
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Detail", new { id });
        }

        // POST: Admin/OrderManager/ConfirmPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmPayment(int id, string ghiChu = null)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs.FirstOrDefault(o => o.MaDonHang == id);
                    if (donHang == null)
                    {
                        return HttpNotFound();
                    }

                    var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
                    var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
                    int? staffId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

                    var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
                    if (thanhToan == null)
                    {
                        thanhToan = new ThanhToan
                        {
                            MaDonHang = id,
                            PhuongThuc = "Tiền mặt",
                            SoTien = donHang.TongTien,
                            TrangThai = "Đã thanh toán",
                            NgayThanhToan = DateTime.Now,
                            MaNhanVien = staffId
                        };
                        db.ThanhToans.Add(thanhToan);
                    }
                    else
                    {
                        thanhToan.TrangThai = "Đã thanh toán";
                        thanhToan.NgayThanhToan = DateTime.Now;
                        thanhToan.MaNhanVien = staffId;
                    }

                    donHang.MaNhanVien = staffId;
                    if (donHang.TrangThai == "Chờ xác nhận")
                    {
                        donHang.TrangThai = "Đã xác nhận";
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string staffName = currentNv != null ? currentNv.HoTen : (currentTk != null ? currentTk.TenDangNhap : "Nhân viên");
                    TempData["SuccessMessage"] = $"Đã xác nhận thanh toán thành công số tiền {donHang.TongTien:N0} đ cho đơn hàng #{id} bởi nhân viên {staffName}.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi xác nhận thanh toán: " + ex.Message;
                }
            }

            return RedirectToAction("Detail", new { id });
        }

        // POST: Admin/OrderManager/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(int id, string newStatus, string ghiChu = null, string returnUrl = null)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs
                        .Include(o => o.ChiTietDonHangs)
                        .FirstOrDefault(o => o.MaDonHang == id);

                    if (donHang == null)
                    {
                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = false, message = "Không tìm thấy đơn hàng #" + id });
                        }
                        return HttpNotFound();
                    }

                    var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
                    var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
                    int? staffId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;
                    bool isShipper = currentTk != null && RoleConstants.IsShipper(currentTk.VaiTro);

                    string trimmedStatus = newStatus != null ? newStatus.Trim() : "";
                    if ((trimmedStatus == "Shipper đã nhận hàng" || trimmedStatus == "Đang lấy hàng" || trimmedStatus == "Đã lấy hàng từ cửa hàng") && !isShipper)
                    {
                        string pickupDenied = "Chỉ tài khoản Shipper mới có quyền xác nhận đã lấy hàng từ cửa hàng.";
                        if (Response != null)
                        {
                            Response.StatusCode = 403;
                            Response.TrySkipIisCustomErrors = true;
                        }
                        if (Request != null && Request.IsAjaxRequest())
                        {
                            return Json(new { success = false, message = pickupDenied });
                        }
                        TempData["ErrorMessage"] = pickupDenied;
                        return RedirectToAction("Detail", new { id = id });
                    }

                    // RÀNG BUỘC NGHIỆP VỤ: Tuyệt đối chỉ khi có Shipper nhận đơn mới cho phép bắt đầu vận chuyển
                    bool isTransportStep = newStatus == "Đang giao" || newStatus == "Đang vận chuyển" || newStatus == "Đã giao" || newStatus == "Hoàn thành";
                    if (isTransportStep)
                    {
                        var giaoHangCheck = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == id);
                        if (!LogisticsHelper.CanStartDelivery(giaoHangCheck, out string reason))
                        {
                            if (Request.IsAjaxRequest()) return Json(new { success = false, message = reason });
                            TempData["ErrorMessage"] = reason;
                            return RedirectToAction("Detail", new { id = id });
                        }
                    }

                    string oldStatus = donHang.TrangThai;
                    donHang.TrangThai = newStatus;

                    string actorName = currentNv?.HoTen ?? currentTk?.TenDangNhap ?? "Quản trị viên";
                    if (newStatus == "Đã hủy" && oldStatus != "Đã hủy")
                    {
                        donHang.LyDoHuy = !string.IsNullOrWhiteSpace(ghiChu)
                            ? ghiChu.Trim()
                            : "Admin/Nhân viên hủy đơn hàng trước hoàn tất";
                        donHang.NgayHuy = DateTime.Now;
                        donHang.NguoiHuy = actorName;
                    }

                    var giaoHang = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == id);
                    if (giaoHang != null)
                    {
                        if (newStatus == "Đang giao")
                        {
                            giaoHang.TrangThai = "Đang giao";
                            giaoHang.NgayGiao = DateTime.Now;
                        }
                        else if (newStatus == "Đã giao" || newStatus == "Hoàn thành")
                        {
                            giaoHang.TrangThai = "Đã giao";
                            giaoHang.NgayGiao = DateTime.Now;
                        }
                        else if (newStatus == "Đã hủy")
                        {
                            giaoHang.TrangThai = "Đã hủy";
                            giaoHang.MaNhanVienGiao = null;
                            giaoHang.MaPhuongTien = null;
                            giaoHang.ThoiGianNhanDon = null;
                        }
                        else if (newStatus == "Khiếu nại")
                        {
                            giaoHang.TrangThai = "Khiếu nại";
                        }
                        else if (newStatus == "Đang soạn hàng" || newStatus == "Đã xác nhận")
                        {
                            if (giaoHang.TrangThai == "Chờ giao hàng")
                            {
                                giaoHang.TrangThai = "Chờ nhận đơn";
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(ghiChu))
                        {
                            giaoHang.GhiChu = ghiChu;
                        }
                    }

                    var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
                    if (thanhToan != null)
                    {
                        if (newStatus == "Đã giao" || newStatus == "Hoàn thành")
                        {
                            thanhToan.TrangThai = "Đã thanh toán";
                            thanhToan.NgayThanhToan = DateTime.Now;
                            if (!thanhToan.MaNhanVien.HasValue) thanhToan.MaNhanVien = staffId;
                            donHang.DaThanhToan = donHang.TongTien;
                        }
                        else if (newStatus == "Đã hủy")
                        {
                            decimal paidAmount = Math.Max(donHang.DaThanhToan ?? 0m,
                                thanhToan.TrangThai == "Đã thanh toán" ? thanhToan.SoTien : 0m);
                            if (paidAmount > 0)
                            {
                                donHang.SoTienHoan = paidAmount;
                                thanhToan.TrangThai = "Chờ hoàn tiền";
                            }
                            else
                            {
                                thanhToan.TrangThai = "Đã hủy";
                            }
                        }
                    }
                    else if (newStatus == "Đã hủy" && (donHang.DaThanhToan ?? 0m) > 0)
                    {
                        donHang.SoTienHoan = donHang.DaThanhToan ?? 0m;
                    }

                    if ((newStatus == "Đã giao" || newStatus == "Hoàn thành") && !donHang.MaNhanVien.HasValue)
                    {
                        donHang.MaNhanVien = staffId;
                    }

                    // STRICT INVENTORY RULE (Part 2):
                    // Deduct stock ONLY when delivered or completed!
                    if (newStatus == "Đã giao" || newStatus == "Hoàn thành")
                    {
                        LogisticsHelper.DeductInventoryForOrder(db, id);
                    }
                    // Restore stock ONLY IF inventory was actually deducted previously!
                    else if (newStatus == "Đã hủy" && oldStatus != "Đã hủy")
                    {
                        LogisticsHelper.RestoreInventoryForOrder(db, id);
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string successMsg = $"Đã cập nhật trạng thái đơn hàng #{id} thành '{newStatus}'.";
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = true, orderId = id, newStatus = newStatus, message = successMsg });
                    }
                    TempData["SuccessMessage"] = successMsg;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    string errorMsg = "Lỗi khi cập nhật đơn hàng: " + ex.Message;
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = errorMsg });
                    }
                    TempData["ErrorMessage"] = errorMsg;
                }
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Detail", new { id = id });
        }

        // POST: Admin/OrderManager/AdjustOrderQuantity (Admin/Sales post-confirm item adjustment before shipping)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdjustOrderQuantity(int id, int[] maSanPhams, int[] maBienThes, int[] soLuongs, string lyDoDieuChinh = null)
        {
            if (maSanPhams == null || soLuongs == null || maSanPhams.Length == 0 || maSanPhams.Length != soLuongs.Length)
            {
                TempData["ErrorMessage"] = "Dữ liệu điều chỉnh số lượng không hợp lệ.";
                return RedirectToAction("Detail", new { id });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs
                        .Include(o => o.ChiTietDonHangs)
                        .FirstOrDefault(o => o.MaDonHang == id);

                    if (donHang == null)
                    {
                        return HttpNotFound();
                    }

                    var giaoHang = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == id);
                    if (!OrderStatusRules.CanCustomerModifyOrCancel(donHang.TrangThai, giaoHang?.TrangThai))
                    {
                        TempData["ErrorMessage"] = $"Đơn hàng #{id} đang ở trạng thái '{donHang.TrangThai}' nên không thể điều chỉnh số lượng trực tiếp.";
                        return RedirectToAction("Detail", new { id });
                    }

                    int remainingSum = soLuongs.Where(q => q > 0).Sum();
                    if (remainingSum <= 0)
                    {
                        TempData["ErrorMessage"] = "Đơn hàng phải có ít nhất 1 sản phẩm. Nếu muốn hủy đơn, hãy cập nhật trạng thái 'Đã hủy'.";
                        return RedirectToAction("Detail", new { id });
                    }

                    decimal newSubtotal = 0m;
                    bool stockChanged = false;
                    bool shortageDetected = false;
                    DateTime today = DateTime.Today;

                    for (int i = 0; i < maSanPhams.Length; i++)
                    {
                        int spId = maSanPhams[i];
                        int? btId = (maBienThes != null && i < maBienThes.Length && maBienThes[i] > 0) ? (int?)maBienThes[i] : null;
                        int newQty = Math.Max(0, soLuongs[i]);

                        var detail = donHang.ChiTietDonHangs.FirstOrDefault(c => c.MaSanPham == spId && c.MaBienThe == btId)
                                     ?? donHang.ChiTietDonHangs.FirstOrDefault(c => c.MaSanPham == spId);
                        if (detail == null) continue;

                        int delta = newQty - detail.SoLuong;
                        var sp = db.SanPhams.Find(detail.MaSanPham);
                        if (delta != 0 && sp != null)
                        {
                            int absDeltaBase = Math.Abs(delta);
                            if (!string.IsNullOrEmpty(detail.DonViTinh) && detail.DonViTinh != sp.DonViTinh)
                            {
                                var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == sp.MaSanPham && q.TenDonViQuyDoi == detail.DonViTinh && q.TrangThai);
                                if (qd != null && qd.HeSoQuyDoi > 0)
                                {
                                    absDeltaBase = (int)Math.Max(1, Math.Ceiling((decimal)Math.Abs(delta) / qd.HeSoQuyDoi));
                                }
                            }

                            if (donHang.DaTruKho)
                            {
                                if (delta > 0)
                                {
                                    if (sp.SoLuongTon < absDeltaBase)
                                        throw new InvalidOperationException($"Sản phẩm '{sp.TenSanPham}' không đủ tồn kho (còn {sp.SoLuongTon}).");
                                    sp.SoLuongTon -= absDeltaBase;
                                }
                                else
                                {
                                    sp.SoLuongTon += absDeltaBase;
                                }

                                if (detail.MaBienThe.HasValue && detail.MaBienThe.Value > 0)
                                {
                                    var bt = db.BienTheSanPhams.Find(detail.MaBienThe.Value);
                                    if (bt != null) bt.SoLuongTon = Math.Max(0, bt.SoLuongTon - delta);
                                }
                                stockChanged = true;

                                try
                                {
                                    var bd = db.BienDongTonKhos.FirstOrDefault(b => b.Ngay == today && b.MaSanPham == sp.MaSanPham && b.MaBienThe == detail.MaBienThe);
                                    if (bd != null)
                                    {
                                        if (delta > 0) bd.XuatTrongNgay += absDeltaBase;
                                        else bd.NhapTrongNgay += absDeltaBase;
                                        bd.BienDong = bd.NhapTrongNgay - bd.XuatTrongNgay;
                                        bd.TonCuoiNgay = sp.SoLuongTon;
                                    }
                                }
                                catch { }
                            }
                            else if (delta > 0 && sp.SoLuongTon < newQty)
                            {
                                shortageDetected = true;
                            }
                        }

                        if (newQty == 0)
                        {
                            db.ChiTietDonHangs.Remove(detail);
                        }
                        else
                        {
                            detail.SoLuong = newQty;
                            newSubtotal += detail.SoLuong * detail.DonGia;
                        }
                    }

                    decimal oldTotal = donHang.TongTien;
                    decimal newTotal = newSubtotal + (donHang.PhiVanChuyen ?? 0m);
                    donHang.TongTien = newTotal;

                    string reasonLog = string.IsNullOrWhiteSpace(lyDoDieuChinh)
                        ? "Nhân viên điều chỉnh số lượng theo yêu cầu khách hàng"
                        : lyDoDieuChinh.Trim();
                    donHang.LyDoDieuChinh = $"{reasonLog} ({DateTime.Now:dd/MM/yyyy HH:mm}: {oldTotal:N0}đ -> {newTotal:N0}đ)";

                    if (!donHang.DaTruKho && shortageDetected && donHang.TrangThai != "Chờ xác nhận")
                    {
                        donHang.TrangThai = "Chờ Admin đặt thêm hàng";
                    }

                    var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
                    decimal paid = Math.Max(donHang.DaThanhToan ?? 0m,
                        thanhToan != null && thanhToan.TrangThai == "Đã thanh toán" ? thanhToan.SoTien : 0m);

                    if (paid > newTotal)
                    {
                        donHang.SoTienHoan = paid - newTotal;
                        if (thanhToan != null) thanhToan.TrangThai = "Chờ hoàn tiền (Chênh lệch)";
                    }
                    else if (thanhToan != null && thanhToan.TrangThai != "Đã thanh toán")
                    {
                        thanhToan.SoTien = newTotal;
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    if (stockChanged) CacheService.InvalidateCatalogCaches();

                    TempData["SuccessMessage"] = $"Đã điều chỉnh đơn hàng #{id} thành công! Tổng tiền mới: {newTotal:N0} đ.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi điều chỉnh đơn hàng: " + ex.Message;
                }
            }

            return RedirectToAction("Detail", new { id });
        }

        // POST: Admin/OrderManager/MarkRefundCompleted
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkRefundCompleted(int id, string ghiChu = null)
        {
            var donHang = db.DonHangs.FirstOrDefault(o => o.MaDonHang == id);
            if (donHang == null) return HttpNotFound();

            decimal refundAmt = donHang.SoTienHoan;
            if (refundAmt <= 0)
            {
                TempData["ErrorMessage"] = $"Đơn hàng #{id} không có số tiền chờ hoàn lại.";
                return RedirectToAction("Detail", new { id });
            }

            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
            if (thanhToan != null)
            {
                thanhToan.TrangThai = donHang.TrangThai == "Đã hủy" || donHang.TrangThai == "Giao thất bại"
                    ? "Đã hoàn tiền"
                    : "Đã thanh toán";
            }

            donHang.DaThanhToan = Math.Max(0m, (donHang.DaThanhToan ?? 0m) - refundAmt);
            donHang.SoTienHoan = 0m;
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                donHang.GhiChu = (string.IsNullOrEmpty(donHang.GhiChu) ? "" : donHang.GhiChu + " | ") +
                                 $"[Hoàn tiền {refundAmt:N0}đ - {DateTime.Now:dd/MM HH:mm}]: {ghiChu.Trim()}";
            }
            db.SaveChanges();

            TempData["SuccessMessage"] = $"Đã xác nhận hoàn trả {refundAmt:N0} đ cho khách hàng ở đơn #{id}.";
            return RedirectToAction("Detail", new { id });
        }

        /// <summary>
        /// API endpoint for real-time notification polling of newly placed customer orders (TrangThai == "Chờ xác nhận")
        /// </summary>
        [HttpGet]
        public ActionResult GetNewOrdersNotificationJson()
        {
            var newOrders = db.DonHangs
                .Where(d => d.TrangThai == "Chờ xác nhận")
                .OrderByDescending(d => d.NgayDat)
                .Take(5)
                .Select(d => new
                {
                    maDonHang = d.MaDonHang,
                    nguoiNhan = d.NguoiNhan,
                    soDienThoai = d.SoDienThoaiNhan,
                    diaChi = d.DiaChiGiao,
                    tongTien = d.TongTien,
                    ngayDat = d.NgayDat
                })
                .ToList()
                .Select(d => new
                {
                    maDonHang = d.maDonHang,
                    nguoiNhan = d.nguoiNhan,
                    soDienThoai = d.soDienThoai,
                    diaChi = d.diaChi,
                    tongTien = d.tongTien,
                    ngayDat = d.ngayDat.ToString("HH:mm dd/MM")
                })
                .ToList();

            int count = db.DonHangs.Count(d => d.TrangThai == "Chờ xác nhận");
            int exceptionCount = db.GiaoHangs.Count(g => g.TrangThaiXuLySuCo == "Chờ Admin xử lý" || g.TrangThaiXuLySuCo == "Chờ điều phối lại" || g.TrangThai == "Giao thất bại");

            return Json(new 
            { 
                success = true, 
                count = count, 
                exceptionCount = exceptionCount,
                orders = newOrders, 
                latest = newOrders.FirstOrDefault() 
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
