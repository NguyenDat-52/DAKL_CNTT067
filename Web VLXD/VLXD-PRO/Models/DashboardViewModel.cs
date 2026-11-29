using System;
using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class StaffRevenueStat
    {
        public int MaNhanVien { get; set; }
        public string TenNhanVien { get; set; }
        public string ChucVu { get; set; }
        public int SoLuongDon { get; set; }
        public decimal TongDoanhThu { get; set; }
        public double TyLe { get; set; }
    }

    public class PaidOrderSummary
    {
        public int MaDonHang { get; set; }
        public int MaThanhToan { get; set; }
        public string TenKhachHang { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public string DanhSachSanPham { get; set; }
        public decimal TongTien { get; set; }
        public DateTime ThoiGianThanhToan { get; set; }
        public string PhuongThuc { get; set; }
        public string TrangThaiDonHang { get; set; }
        public string TenNhanVien { get; set; }
        public int? MaNhanVien { get; set; }
    }

    public class DashboardViewModel
    {
        public bool IsAdmin { get; set; }
        public bool IsSales { get; set; }
        public bool IsShipper { get; set; }
        public string UserRole { get; set; }
        public string UserName { get; set; }
        public int? CurrentStaffId { get; set; }
        public string FilterPeriod { get; set; } = "today"; // today, week, month, year, custom
        public DateTime FilterStartDate { get; set; }
        public DateTime FilterEndDate { get; set; }

        // Storewide KPI (Admin)
        public decimal TodayTotalRevenue { get; set; }
        public int TodayPaidOrdersCount { get; set; }
        public int TodayAllOrdersCount { get; set; }
        public int BulkPendingOrdersCount { get; set; }
        public int TotalPendingOrders { get; set; }
        public int TotalBulkOrders { get; set; }
        public int TotalUrgentOrders { get; set; }
        public int TotalUnassignedDeliveries { get; set; }
        public decimal FilterPeriodRevenue { get; set; }
        public int FilterPeriodOrdersCount { get; set; }

        // Personal KPI (Sales)
        public decimal PersonalTodayRevenue { get; set; }
        public int PersonalTodayOrdersCount { get; set; }
        public decimal PersonalMonthRevenue { get; set; }
        public int PersonalPendingOrdersCount { get; set; }

        // Shipper KPI (Shipper)
        public int ShipperTodayAssignedCount { get; set; }
        public int ShipperTodayDeliveredCount { get; set; }
        public int ShipperTodayInTransitCount { get; set; }

        // Tables
        public List<StaffRevenueStat> StaffStats { get; set; } = new List<StaffRevenueStat>();
        public List<PaidOrderSummary> PaidOrdersToday { get; set; } = new List<PaidOrderSummary>();
        public List<PaidOrderSummary> PersonalPaidOrdersToday { get; set; } = new List<PaidOrderSummary>();
        public List<SanPham> LowStockProducts { get; set; } = new List<SanPham>();
        public List<DonHang> RecentOrders { get; set; } = new List<DonHang>();
        public List<DonHang> UrgentOrders { get; set; } = new List<DonHang>();
        public Dictionary<int, OrderStockCheckResult> UrgentOrdersStock { get; set; } = new Dictionary<int, OrderStockCheckResult>();
        public List<GiaoHang> ShipperAssignedDeliveries { get; set; } = new List<GiaoHang>();
        public List<PhuongTien> Vehicles { get; set; } = new List<PhuongTien>();
        public List<SanPham> QuickLookupProducts { get; set; } = new List<SanPham>();

        // Fleet and Shipper KPI (Part 5)
        public int TotalVehicles { get; set; }
        public int ActiveVehicles { get; set; }
        public int RestingVehicles { get; set; }
        public int TotalShippers { get; set; }
        public int ActiveShippersInTransit { get; set; }

        // Chart Data
        public string ChartLabels { get; set; } = "";
        public string ChartValues { get; set; } = "";
    }
}
