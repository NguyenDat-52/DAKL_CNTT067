using System;
using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class OrderPoolItemViewModel
    {
        public int MaGiaoHang { get; set; }
        public int MaDonHang { get; set; }
        public DateTime NgayDat { get; set; }
        public string NguoiNhan { get; set; }
        public string SoDienThoaiNhan { get; set; }
        public string DiaChiGiao { get; set; }
        public string KhuVucGiaoHang { get; set; }
        public decimal TongTien { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public string GhiChu { get; set; }
        public string TrangThai { get; set; }
        public List<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public VehicleRecommendation LogisticsRec { get; set; }
        public string EstimatedDistance { get; set; }
        public string MaterialsSummary { get; set; }
    }

    public class OrderPoolIndexViewModel
    {
        public List<OrderPoolItemViewModel> PendingOrders { get; set; } = new List<OrderPoolItemViewModel>();
        public int TotalAvailableCount => PendingOrders != null ? PendingOrders.Count : 0;
        public int LightOrdersCount { get; set; }
        public int MediumOrdersCount { get; set; }
        public int HeavyOrdersCount { get; set; }
        public string CurrentShipperName { get; set; }
        public int? CurrentShipperId { get; set; }
        public string SearchTerm { get; set; }
        public string VehicleFilter { get; set; }
        public string AreaFilter { get; set; }
    }
}
