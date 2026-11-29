using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("KhuyenMai")]
    public class KhuyenMai
    {
        [Key]
        public int MaKhuyenMai { get; set; }

        public int? MaChienDich { get; set; }

        public int? MaDanhMucApDung { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên khuyến mãi.")]
        [StringLength(200)]
        public string TenKhuyenMai { get; set; }

        public int PhanTramGiam { get; set; }

        public decimal SoTienGiam { get; set; }

        public DateTime TuNgay { get; set; }

        public DateTime DenNgay { get; set; }

        public bool TrangThai { get; set; } = true;

        [StringLength(100)]
        public string LoaiKhuyenMai { get; set; } = "Giảm giá thông thường";

        public int SoLuongToiThieu { get; set; } = 1;

        [NotMapped]
        public int MinQuantity => SoLuongToiThieu > 0 ? SoLuongToiThieu : 1;

        [NotMapped]
        public bool IsQuantityDiscount => !string.IsNullOrEmpty(LoaiKhuyenMai) && 
            (LoaiKhuyenMai.Equals("Mua theo số lượng", StringComparison.OrdinalIgnoreCase) || 
             LoaiKhuyenMai.Equals("QUANTITY_DISCOUNT", StringComparison.OrdinalIgnoreCase));

        [NotMapped]
        public bool IsOrderTotalDiscount => !string.IsNullOrEmpty(LoaiKhuyenMai) && 
            (LoaiKhuyenMai.Equals("Định mức tổng tiền", StringComparison.OrdinalIgnoreCase) || 
             LoaiKhuyenMai.Equals("ORDER_TOTAL", StringComparison.OrdinalIgnoreCase) ||
             LoaiKhuyenMai.Equals("Mua nhiều giảm giá", StringComparison.OrdinalIgnoreCase));

        [NotMapped]
        public decimal DinhMucTongTien => SoLuongToiThieu;

        [NotMapped]
        public bool IsParentCampaignValid
        {
            get
            {
                if (ChienDich == null) return true;
                var now = DateTime.Now;
                return ChienDich.TrangThai && ChienDich.NgayBatDau <= now && ChienDich.NgayKetThuc >= now;
            }
        }

        [NotMapped]
        public bool IsEffectiveNow
        {
            get
            {
                var now = DateTime.Now;
                return TrangThai && TuNgay <= now && DenNgay >= now && IsParentCampaignValid;
            }
        }

        [ForeignKey("MaChienDich")]
        public virtual ChienDichKhuyenMai ChienDich { get; set; }

        [ForeignKey("MaDanhMucApDung")]
        public virtual DanhMuc DanhMucApDung { get; set; }

        public virtual ICollection<SanPham_KhuyenMai> SanPham_KhuyenMais { get; set; }
        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}
