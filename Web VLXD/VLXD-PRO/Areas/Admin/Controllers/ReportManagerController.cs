using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    public class RevenuePeriodViewModel
    {
        public string PeriodLabel { get; set; }
        public DateTime? Date { get; set; }
        public int? Month { get; set; }
        public int? Year { get; set; }
        public decimal Revenue { get; set; }
        public int CompletedOrders { get; set; }
        public double Percentage { get; set; }
    }

    public class TopProductViewModel
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string DonViTinh { get; set; }
        public int TongSoLuong { get; set; }
        public decimal TongDoanhThu { get; set; }
    }

    // Keep DailyRevenueViewModel for backwards compatibility
    public class DailyRevenueViewModel
    {
        public DateTime? Ngay { get; set; }
        public decimal DoanhThu { get; set; }
        public int SoDon { get; set; }
    }

    [VLXDAuthorize(Roles = "ADMIN")]
    public class ReportManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/ReportManager
        public ActionResult Index(string mode, int? month, int? year, DateTime? fromDate, DateTime? toDate)
        {
            // Normalize parameters
            string currentMode = string.IsNullOrEmpty(mode) ? "day" : mode.ToLower();
            int currentYear = year ?? DateTime.Now.Year;
            int currentMonth = month ?? DateTime.Now.Month;

            DateTime startDate;
            DateTime endDate;

            if (currentMode == "year")
            {
                // Multi-year comparison (last 5 years)
                startDate = new DateTime(currentYear - 4, 1, 1);
                endDate = new DateTime(currentYear, 12, 31, 23, 59, 59);
            }
            else if (currentMode == "month")
            {
                // Full selected year (12 months)
                startDate = new DateTime(currentYear, 1, 1);
                endDate = new DateTime(currentYear, 12, 31, 23, 59, 59);
            }
            else // "day" mode
            {
                if (fromDate.HasValue && toDate.HasValue)
                {
                    startDate = fromDate.Value.Date;
                    endDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                }
                else
                {
                    // Full selected month
                    startDate = new DateTime(currentYear, currentMonth, 1);
                    int daysInMonth = DateTime.DaysInMonth(currentYear, currentMonth);
                    endDate = new DateTime(currentYear, currentMonth, daysInMonth, 23, 59, 59);
                }
            }

            // Query DonHang directly to avoid duplicated revenue from joins
            var ordersInPeriod = db.DonHangs
                .Where(o => o.NgayDat >= startDate && o.NgayDat <= endDate)
                .ToList();

            var totalOrders = ordersInPeriod.Count;
            var completedOrders = ordersInPeriod.Where(o => o.TrangThai == "Đã giao").ToList();
            var completedCount = completedOrders.Count;
            var cancelledCount = ordersInPeriod.Count(o => o.TrangThai == "Đã hủy");
            var pendingCount = ordersInPeriod.Count(o => o.TrangThai != "Đã giao" && o.TrangThai != "Đã hủy");

            decimal totalRevenue = completedOrders.Sum(o => o.TongTien);
            decimal avgOrderValue = completedCount > 0 ? (totalRevenue / completedCount) : 0;

            // Generate period breakdown based on mode
            var periodData = new List<RevenuePeriodViewModel>();

            if (currentMode == "year")
            {
                for (int y = currentYear - 4; y <= currentYear; y++)
                {
                    var yOrders = completedOrders.Where(o => o.NgayDat.Year == y).ToList();
                    decimal yRev = yOrders.Sum(o => o.TongTien);
                    periodData.Add(new RevenuePeriodViewModel
                    {
                        PeriodLabel = "Năm " + y,
                        Year = y,
                        Revenue = yRev,
                        CompletedOrders = yOrders.Count,
                        Percentage = totalRevenue > 0 ? (double)(yRev / totalRevenue * 100) : 0
                    });
                }
            }
            else if (currentMode == "month")
            {
                for (int m = 1; m <= 12; m++)
                {
                    var mOrders = completedOrders.Where(o => o.NgayDat.Year == currentYear && o.NgayDat.Month == m).ToList();
                    decimal mRev = mOrders.Sum(o => o.TongTien);
                    periodData.Add(new RevenuePeriodViewModel
                    {
                        PeriodLabel = $"Tháng {m:D2}/{currentYear}",
                        Month = m,
                        Year = currentYear,
                        Revenue = mRev,
                        CompletedOrders = mOrders.Count,
                        Percentage = totalRevenue > 0 ? (double)(mRev / totalRevenue * 100) : 0
                    });
                }
            }
            else // "day" mode
            {
                // Day by day in date range
                for (var d = startDate.Date; d <= endDate.Date; d = d.AddDays(1))
                {
                    var dOrders = completedOrders.Where(o => o.NgayDat.Date == d).ToList();
                    decimal dRev = dOrders.Sum(o => o.TongTien);
                    periodData.Add(new RevenuePeriodViewModel
                    {
                        PeriodLabel = d.ToString("dd/MM/yyyy"),
                        Date = d,
                        Revenue = dRev,
                        CompletedOrders = dOrders.Count,
                        Percentage = totalRevenue > 0 ? (double)(dRev / totalRevenue * 100) : 0
                    });
                }
            }

            // Top Products
            var topProducts = db.ChiTietDonHangs
                .Where(c => c.DonHang.NgayDat >= startDate && c.DonHang.NgayDat <= endDate && c.DonHang.TrangThai == "Đã giao")
                .GroupBy(c => new { c.MaSanPham, c.SanPham.TenSanPham, c.SanPham.DonViTinh })
                .Select(g => new TopProductViewModel
                {
                    MaSanPham = g.Key.MaSanPham,
                    TenSanPham = g.Key.TenSanPham,
                    DonViTinh = g.Key.DonViTinh,
                    TongSoLuong = g.Sum(x => x.SoLuong),
                    TongDoanhThu = g.Sum(x => (decimal?)(x.SoLuong * x.DonGia)) ?? 0
                })
                .OrderByDescending(g => g.TongDoanhThu)
                .Take(10)
                .ToList();

            ViewBag.CurrentMode = currentMode;
            ViewBag.CurrentMonth = currentMonth;
            ViewBag.CurrentYear = currentYear;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd") ?? startDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd") ?? endDate.ToString("yyyy-MM-dd");

            ViewBag.TotalOrders = totalOrders;
            ViewBag.CompletedOrders = completedCount;
            ViewBag.CancelledOrders = cancelledCount;
            ViewBag.PendingOrders = pendingCount;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.AvgOrderValue = avgOrderValue;
            ViewBag.PeriodData = periodData;
            ViewBag.TopProducts = topProducts;

            // Chart JSON data
            ViewBag.ChartLabels = periodData.Select(p => p.PeriodLabel).ToArray();
            ViewBag.ChartRevenues = periodData.Select(p => p.Revenue).ToArray();
            ViewBag.ChartOrders = periodData.Select(p => p.CompletedOrders).ToArray();

            return View();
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