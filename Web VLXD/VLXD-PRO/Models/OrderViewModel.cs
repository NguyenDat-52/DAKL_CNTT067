using System;
using System.Collections.Generic;
using VLXD_PRO.Models;

namespace VLXD_PRO.Models
{
    public static class OrderStatusRules
    {
        public static bool CanCustomerModifyOrCancel(string orderStatus, string deliveryStatus = null)
        {
            if (string.IsNullOrWhiteSpace(orderStatus)) return false;

            string[] lockedOrderStatuses = new[]
            {
                "Đang giao", "Đang giao hàng", "Đang vận chuyển",
                "Đã tới nơi", "Đã giao", "Đã đối soát xong",
                "Hoàn thành", "Đã hủy", "Giao thất bại"
            };

            if (Array.Exists(lockedOrderStatuses, s => string.Equals(s, orderStatus, StringComparison.OrdinalIgnoreCase)))
                return false;

            if (!string.IsNullOrWhiteSpace(deliveryStatus))
            {
                string[] lockedDeliveryStatuses = new[]
                {
                    "Đang giao", "Đang giao hàng", "Đang vận chuyển", "Đã tới nơi", "Đã giao"
                };
                if (Array.Exists(lockedDeliveryStatuses, s => string.Equals(s, deliveryStatus, StringComparison.OrdinalIgnoreCase)))
                    return false;
            }

            return true;
        }
    }

    public class OrderListItemViewModel
    {
        public int MaDonHang { get; set; }
        public DateTime NgayDat { get; set; }
        public string NguoiNhan { get; set; }
        public string SoDienThoaiNhan { get; set; }
        public string DiaChiGiao { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
        public int SoLuongSanPham { get; set; }
        public string PhuongThucThanhToan { get; set; }
        public string TrangThaiThanhToan { get; set; }
        public string TrangThaiGiaoHang { get; set; }
        public bool CanCancel => OrderStatusRules.CanCustomerModifyOrCancel(TrangThai, TrangThaiGiaoHang);
    }

    public class TrackingStepViewModel
    {
        public int StepIndex { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string IconClass { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsCurrent { get; set; }
        public DateTime? Date { get; set; }
    }

    public class OrderTrackingViewModel
    {
        public DonHang DonHang { get; set; }
        public List<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public ThanhToan ThanhToan { get; set; }
        public GiaoHang GiaoHang { get; set; }
        public List<TrackingStepViewModel> TimelineSteps { get; set; } = new List<TrackingStepViewModel>();
        public bool CanCancel => DonHang != null && OrderStatusRules.CanCustomerModifyOrCancel(DonHang.TrangThai, GiaoHang?.TrangThai);
        public bool CanModifyBeforeDelivery => CanCancel;
    }

    public class OrderLookupViewModel
    {
        public string SearchKeyword { get; set; }
        public List<OrderListItemViewModel> Orders { get; set; } = new List<OrderListItemViewModel>();
        public bool HasSearched { get; set; }
    }
}
