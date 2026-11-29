using System;
using System.ComponentModel.DataAnnotations;

namespace VLXD_PRO.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        [StringLength(100)]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại người nhận")]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Số điện thoại người nhận phải gồm đúng 10 chữ số (chỉ bao gồm các số từ 0-9)")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Số điện thoại người nhận phải có độ dài đúng 10 chữ số")]
        public string SoDienThoai { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(100)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng công trình")]
        [StringLength(255)]
        public string DiaChi { get; set; }

        [StringLength(500)]
        public string GhiChu { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn khu vực giao hàng")]
        public string KhuVucGiaoHang { get; set; } = "Nội thành"; // "Nội thành" hoặc "Ngoại thành"

        public decimal PhiVanChuyen { get; set; } = 150000;

        // Scheduled Tomorrow Delivery (Part 3)
        public bool HenGiaoNgayMai { get; set; } = false;
        public DateTime? NgayHenGiao { get; set; }

        // Flexible Shipping Fee & Pickup Method (Part 3)
        public string HinhThucNhanHang { get; set; } = "delivery"; // "delivery" or "pickup"
        public string QuyCachTinhPhi { get; set; } = "KhuVuc"; // "KhoangCach", "KhoiLuongTheTich", "KhuVuc", "PhuongTien", "TuCho"
        public decimal KhoangCachKm { get; set; } = 0;
        public string LoaiPhuongTien { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        public string PhuongThucThanhToan { get; set; } = "Tiền mặt"; // "Tiền mặt" hoặc "Chuyển khoản"

        public bool ChonDatCoc { get; set; } = false; // Đặt cọc theo chính sách đơn hàng lớn
        public decimal PhanTramDatCoc { get; set; } = 30;
        public bool BatBuocDatCoc { get; set; } = false; // Bắt buộc đặt cọc theo chính sách cấu hình JSON của Admin
        public decimal NguongDatCoc { get; set; } = 5000000m;
        public bool DaXacNhanDatCoc { get; set; } = false; // Khách hàng xác nhận đã chuyển cọc / cam kết nhận hàng

        public CartViewModel Cart { get; set; } = new CartViewModel();

        public decimal TongTienHang => Cart?.TotalAmount ?? 0;
        public decimal TongThanhToan => TongTienHang + PhiVanChuyen;
        public decimal SoTienDatCoc => (BatBuocDatCoc || (TongThanhToan >= NguongDatCoc && ChonDatCoc)) ? Math.Round(TongThanhToan * (PhanTramDatCoc / 100m), 0) : TongThanhToan;
        public decimal SoTienConLai => Math.Max(0, TongThanhToan - SoTienDatCoc);
    }
}
