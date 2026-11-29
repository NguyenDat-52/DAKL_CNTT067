using System;
using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class BatchPromotionRowViewModel
    {
        public int? MaChienDich { get; set; }
        public int? MaDanhMucApDung { get; set; }
        public string TenKhuyenMai { get; set; }
        public string LoaiKhuyenMai { get; set; } = "Giảm giá thông thường";
        public int SoLuongToiThieu { get; set; } = 1;
        public int PhanTramGiam { get; set; }
        public decimal SoTienGiam { get; set; }
        public DateTime TuNgay { get; set; } = DateTime.Today;
        public DateTime DenNgay { get; set; } = DateTime.Today.AddDays(30);
        public List<int> SelectedProductIds { get; set; } = new List<int>();
    }
}
