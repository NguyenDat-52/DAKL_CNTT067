using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,SALES,SHIPPER,EMPLOYEE")]
    public class DashboardController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/Dashboard
        public ActionResult Index(string filterPeriod = "today", DateTime? fromDate = null, DateTime? toDate = null)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            string userRole = currentTk?.VaiTro ?? "";
            bool isAdmin = RoleConstants.IsAdmin(userRole);
            bool isSales = RoleConstants.IsSales(userRole);
            bool isShipper = RoleConstants.IsShipper(userRole);
            int? staffId = currentNv?.MaNhanVien ?? currentTk?.MaNhanVien;

            // Determine Filter Range
            DateTime todayStart = DateTime.Today;
            DateTime todayEnd = DateTime.Today.AddDays(1).AddTicks(-1);

            DateTime filterStartDate = todayStart;
            DateTime filterEndDate = todayEnd;

            switch (filterPeriod?.ToLower())
            {
                case "yesterday":
                    filterStartDate = DateTime.Today.AddDays(-1);
                    filterEndDate = DateTime.Today.AddTicks(-1);
                    break;
                case "week":
                    filterStartDate = DateTime.Today.AddDays(-6);
                    filterEndDate = todayEnd;
                    break;
                case "month":
                    filterStartDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                    filterEndDate = todayEnd;
                    break;
                case "year":
                    filterStartDate = new DateTime(DateTime.Today.Year, 1, 1);
                    filterEndDate = todayEnd;
                    break;
                case "custom":
                    if (fromDate.HasValue) filterStartDate = fromDate.Value.Date;
                    if (toDate.HasValue) filterEndDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                    break;
                case "today":
                default:
                    filterPeriod = "today";
                    filterStartDate = todayStart;
                    filterEndDate = todayEnd;
                    break;
            }

            var vm = new DashboardViewModel
            {
                IsAdmin = isAdmin,
                IsSales = isSales,
                IsShipper = isShipper,
                UserRole = userRole,
                UserName = currentNv != null ? currentNv.HoTen : (currentTk != null ? currentTk.TenDangNhap : "Người dùng"),
                CurrentStaffId = staffId,
                FilterPeriod = filterPeriod,
                FilterStartDate = filterStartDate,
                FilterEndDate = filterEndDate
            };

            // 1. TODAY STOREWIDE PAID PAYMENTS
            var paymentsTodayQuery = db.ThanhToans
                .Include(t => t.DonHang.KhachHang)
                .Include(t => t.DonHang.ChiTietDonHangs.Select(c => c.SanPham))
                .Include(t => t.NhanVien)
                .Where(t => t.TrangThai == "Đã thanh toán" && t.NgayThanhToan >= todayStart && t.NgayThanhToan <= todayEnd);

            var paymentsTodayList = paymentsTodayQuery.OrderByDescending(t => t.NgayThanhToan).ToList();

            vm.TodayTotalRevenue = paymentsTodayList.Sum(t => t.SoTien);
            vm.TodayPaidOrdersCount = paymentsTodayList.Count;
            vm.TodayAllOrdersCount = db.DonHangs.Count(d => d.NgayDat >= todayStart && d.NgayDat <= todayEnd);

            // 2. PERIOD TOTAL REVENUE (FOR SELECTED FILTER)
            var periodPaymentsQuery = db.ThanhToans
                .Where(t => t.TrangThai == "Đã thanh toán" && t.NgayThanhToan >= filterStartDate && t.NgayThanhToan <= filterEndDate);
            vm.FilterPeriodRevenue = periodPaymentsQuery.Sum(t => (decimal?)t.SoTien) ?? 0;
            vm.FilterPeriodOrdersCount = periodPaymentsQuery.Count();

            // 3. MAP TODAY PAID ORDERS TO PAID ORDER SUMMARY
            var paidOrdersToday = new List<PaidOrderSummary>();
            foreach (var t in paymentsTodayList)
            {
                var dh = t.DonHang;
                string productSummary = "";
                if (dh != null && dh.ChiTietDonHangs != null && dh.ChiTietDonHangs.Any())
                {
                    productSummary = string.Join("; ", dh.ChiTietDonHangs.Select(c =>
                        (c.SanPham != null ? c.SanPham.TenSanPham : "SP #" + c.MaSanPham) +
                        " (" + c.SoLuong + " " + (!string.IsNullOrEmpty(c.DonViTinh) ? c.DonViTinh : (c.SanPham != null ? c.SanPham.DonViTinh : "")) + ")"
                    ));
                }

                var staffInCharge = t.NhanVien ?? dh?.NhanVien;

                paidOrdersToday.Add(new PaidOrderSummary
                {
                    MaDonHang = dh != null ? dh.MaDonHang : t.MaDonHang,
                    MaThanhToan = t.MaThanhToan,
                    TenKhachHang = dh != null ? dh.NguoiNhan : "Khách vãng lai",
                    SoDienThoai = dh != null ? dh.SoDienThoaiNhan : "",
                    DiaChi = dh != null ? dh.DiaChiGiao : "",
                    DanhSachSanPham = productSummary,
                    TongTien = t.SoTien,
                    ThoiGianThanhToan = t.NgayThanhToan,
                    PhuongThuc = t.PhuongThuc,
                    TrangThaiDonHang = dh != null ? dh.TrangThai : "Đã thanh toán",
                    TenNhanVien = staffInCharge != null ? staffInCharge.HoTen : "Quản Trị Viên",
                    MaNhanVien = staffInCharge != null ? staffInCharge.MaNhanVien : (int?)null
                });
            }
            vm.PaidOrdersToday = paidOrdersToday;

            // 4. STAFF REVENUE BREAKDOWN TODAY (ADMIN)
            var allStaff = db.NhanViens.Where(n => n.TrangThai).OrderBy(n => n.HoTen).ToList();
            var staffStats = new List<StaffRevenueStat>();

            foreach (var staff in allStaff)
            {
                var sOrders = paidOrdersToday.Where(p => p.MaNhanVien == staff.MaNhanVien).ToList();
                decimal sRev = sOrders.Sum(s => s.TongTien);
                int sCount = sOrders.Count;
                double sRatio = vm.TodayTotalRevenue > 0 ? (double)(sRev / vm.TodayTotalRevenue) * 100 : 0;

                staffStats.Add(new StaffRevenueStat
                {
                    MaNhanVien = staff.MaNhanVien,
                    TenNhanVien = staff.HoTen,
                    ChucVu = staff.ChucVu,
                    SoLuongDon = sCount,
                    TongDoanhThu = sRev,
                    TyLe = Math.Round(sRatio, 1)
                });
            }

            // Include system/unassigned if any
            var unassigned = paidOrdersToday.Where(p => !p.MaNhanVien.HasValue).ToList();
            if (unassigned.Any())
            {
                decimal unRev = unassigned.Sum(u => u.TongTien);
                staffStats.Add(new StaffRevenueStat
                {
                    MaNhanVien = 0,
                    TenNhanVien = "Hệ thống / Trực tuyến",
                    ChucVu = "Cổng thanh toán tự động",
                    SoLuongDon = unassigned.Count,
                    TongDoanhThu = unRev,
                    TyLe = vm.TodayTotalRevenue > 0 ? Math.Round((double)(unRev / vm.TodayTotalRevenue) * 100, 1) : 0
                });
            }

            vm.StaffStats = staffStats.OrderByDescending(s => s.TongDoanhThu).ToList();

            // 5. PERSONAL REVENUE TODAY (FOR SALES STAFF)
            if (staffId.HasValue)
            {
                var personalOrders = paidOrdersToday
                    .Where(p => p.MaNhanVien == staffId.Value)
                    .ToList();

                vm.PersonalPaidOrdersToday = personalOrders;
                vm.PersonalTodayRevenue = personalOrders.Sum(p => p.TongTien);
                vm.PersonalTodayOrdersCount = personalOrders.Count;

                var firstDayOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                vm.PersonalMonthRevenue = db.ThanhToans
                    .Where(t => t.TrangThai == "Đã thanh toán" &&
                               (t.MaNhanVien == staffId.Value || (t.DonHang != null && t.DonHang.MaNhanVien == staffId.Value)) &&
                               t.NgayThanhToan >= firstDayOfMonth)
                    .Sum(t => (decimal?)t.SoTien) ?? 0;

                vm.PersonalPendingOrdersCount = db.DonHangs
                    .Count(d => d.TrangThai == "Chờ xác nhận" || d.TrangThai == "Đang giao");
            }

            // 6. SHIPPER REVENUE & DELIVERIES (FOR SHIPPER ONLY)
            if (isShipper && staffId.HasValue)
            {
                var shipperQuery = db.GiaoHangs
                    .Include(g => g.DonHang)
                    .Include(g => g.DonHang.KhachHang)
                    .Include(g => g.PhuongTien)
                    .Where(g => g.MaNhanVienGiao == staffId.Value && g.DonHang.TrangThai != "Đã hủy");

                vm.ShipperTodayAssignedCount = shipperQuery.Count();
                vm.ShipperTodayDeliveredCount = shipperQuery.Count(g => g.TrangThai == "Đã giao");
                vm.ShipperTodayInTransitCount = shipperQuery.Count(g => g.TrangThai == "Đang giao");
                vm.ShipperAssignedDeliveries = shipperQuery.OrderByDescending(g => g.MaGiaoHang).Take(20).ToList();
            }

            // 7. INVENTORY ALERTS & RECENT ORDERS
            vm.LowStockProducts = db.SanPhams
                .Where(s => s.TrangThai && s.SoLuongTon <= 10)
                .OrderBy(s => s.SoLuongTon)
                .Take(5)
                .ToList();

            vm.RecentOrders = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.NhanVien)
                .OrderByDescending(d => d.NgayDat)
                .Take(5)
                .ToList();

            // 7.1. URGENT PENDING ORDERS QUEUE & BULK ORDERS
            vm.BulkPendingOrdersCount = db.DonHangs.Count(d => d.TrangThai == "Chờ Admin đặt thêm hàng");
            vm.TotalBulkOrders = vm.BulkPendingOrdersCount;
            vm.TotalPendingOrders = db.DonHangs.Count(d => d.TrangThai == "Chờ xác nhận");
            vm.TotalUrgentOrders = db.DonHangs.Count(d => d.TrangThai != "Đã giao" && d.TrangThai != "Đã hủy" && (d.GhiChu != null && (d.GhiChu.Contains("Hẹn giao ngày mai") || d.GhiChu.Contains("gấp"))));
            vm.TotalUnassignedDeliveries = db.GiaoHangs.Count(g => g.MaNhanVienGiao == null && g.TrangThai != "Đã giao" && g.TrangThai != "Đã hủy");

            vm.UrgentOrders = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDonHangs.Select(c => c.SanPham))
                .Include(d => d.ThanhToans)
                .Where(d => d.TrangThai != "Đã hủy" && d.TrangThai != "Đã hủy đơn" && d.TrangThai != "Đã đối soát xong" &&
                            !(d.TrangThai == "Đã giao" && (d.DaThanhToan >= d.TongTien || d.ThanhToans.Any(t => t.TrangThai == "Đã thanh toán"))) &&
                            !(d.TrangThai == "Đã hoàn thành" && (d.DaThanhToan >= d.TongTien || d.ThanhToans.Any(t => t.TrangThai == "Đã thanh toán"))))
                .OrderBy(d => (d.TrangThai == "Chờ xác nhận" || d.TrangThai == "Chờ Admin đặt thêm hàng") ? 0 : 1)
                .ThenByDescending(d => d.NgayDat)
                .Take(15)
                .ToList();

            var urgentStock = new Dictionary<int, OrderStockCheckResult>();
            foreach (var uo in vm.UrgentOrders)
            {
                urgentStock[uo.MaDonHang] = LogisticsHelper.CheckOrderStock(db, uo.MaDonHang);
            }
            vm.UrgentOrdersStock = urgentStock;

            // 7.2. FLEET & SHIPPER SNAPSHOT (Part 5)
            var fleet = db.PhuongTiens.ToList();
            vm.Vehicles = fleet;
            vm.TotalVehicles = fleet.Count;
            vm.ActiveVehicles = fleet.Count(v => v.TrangThai == "Đang hoạt động");
            vm.RestingVehicles = fleet.Count(v => v.TrangThai == "Nghỉ");

            var allShippers = db.NhanViens.Where(n => n.TrangThai && (n.ChucVu == "Giao hàng" || n.ChucVu.Contains("Giao"))).ToList();
            vm.TotalShippers = allShippers.Any() ? allShippers.Count : db.NhanViens.Count(n => n.TrangThai);
            vm.ActiveShippersInTransit = db.GiaoHangs.Where(g => g.TrangThai == "Đang giao" && g.MaNhanVienGiao.HasValue).Select(g => g.MaNhanVienGiao.Value).Distinct().Count();

            // 7.3. QUICK LOOKUP PRODUCTS (Part 5)
            vm.QuickLookupProducts = db.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.GiaBans)
                .Where(s => s.TrangThai)
                .OrderBy(s => s.TenSanPham)
                .Take(50)
                .ToList();

            // 8. CHART DATA FOR SELECTED PERIOD
            PrepareChartData(vm, filterStartDate, filterEndDate, filterPeriod, staffId);

            ViewBag.TotalProducts = db.SanPhams.Count(s => s.TrangThai);
            ViewBag.TotalCustomers = db.KhachHangs.Count();
            ViewBag.TotalEmployees = db.NhanViens.Count();
            ViewBag.TotalOrders = db.DonHangs.Count();
            ViewBag.NewOrders = db.DonHangs.Count(d => d.TrangThai == "Chờ xác nhận");
            ViewBag.PendingOrders = db.DonHangs.Count(d => d.TrangThai == "Đang giao");
            ViewBag.TotalRevenue = db.ThanhToans.Where(t => t.TrangThai == "Đã thanh toán").Sum(t => (decimal?)t.SoTien) ?? 0;
            ViewBag.Categories = db.DanhMucs.Where(d => d.TrangThai).ToList();

            return View(vm);
        }

        private void PrepareChartData(DashboardViewModel vm, DateTime startDate, DateTime endDate, string filterPeriod, int? staffId)
        {
            var baseQuery = db.ThanhToans
                .Where(t => t.TrangThai == "Đã thanh toán" && t.NgayThanhToan >= startDate && t.NgayThanhToan <= endDate);

            if (vm.IsSales && !vm.IsAdmin && staffId.HasValue)
            {
                baseQuery = baseQuery.Where(t => t.MaNhanVien == staffId.Value || (t.DonHang != null && t.DonHang.MaNhanVien == staffId.Value));
            }

            if (filterPeriod == "today" || filterPeriod == "yesterday")
            {
                // Hourly breakdown (e.g., 08:00, 10:00, 12:00, 14:00, 16:00, 18:00, 20:00)
                var hourlyData = baseQuery
                    .GroupBy(t => t.NgayThanhToan.Hour)
                    .Select(g => new { Hour = g.Key, Revenue = g.Sum(x => x.SoTien) })
                    .ToList();

                var labels = new List<string>();
                var values = new List<string>();

                for (int h = 7; h <= 21; h += 2)
                {
                    labels.Add($"'{h:00}:00'");
                    var match = hourlyData.FirstOrDefault(x => x.Hour >= h && x.Hour < h + 2);
                    values.Add((match != null ? match.Revenue : 0).ToString("0"));
                }

                vm.ChartLabels = string.Join(",", labels);
                vm.ChartValues = string.Join(",", values);
            }
            else
            {
                // Daily breakdown
                var dailyData = baseQuery
                    .GroupBy(t => DbFunctions.TruncateTime(t.NgayThanhToan))
                    .Select(g => new { Date = g.Key, Revenue = g.Sum(x => x.SoTien) })
                    .ToList();

                vm.ChartLabels = string.Join(",", dailyData.Select(d => "'" + (d.Date.HasValue ? d.Date.Value.ToString("dd/MM") : "") + "'"));
                vm.ChartValues = string.Join(",", dailyData.Select(d => d.Revenue.ToString("0")));
            }
        }

        // GET: Admin/Dashboard/GetDashboardAlerts
        [HttpGet]
        public JsonResult GetDashboardAlerts()
        {
            int pending = db.DonHangs.Count(d => d.TrangThai == "Chờ xác nhận");
            int bulk = db.DonHangs.Count(d => d.TrangThai == "Chờ Admin đặt thêm hàng");
            int unassigned = db.GiaoHangs.Count(g => g.MaNhanVienGiao == null && g.TrangThai != "Đã giao" && g.TrangThai != "Đã hủy");
            int urgent = db.DonHangs.Count(d => d.TrangThai != "Đã giao" && d.TrangThai != "Đã hủy" && (d.GhiChu != null && (d.GhiChu.Contains("Hẹn giao ngày mai") || d.GhiChu.Contains("gấp"))));

            return Json(new
            {
                success = true,
                pendingCount = pending,
                bulkCount = bulk,
                unassignedCount = unassigned,
                urgentCount = urgent,
                totalAlerts = pending + bulk + unassigned + urgent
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
