using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("ThanhToan")]
    public class ThanhToan
    {
        [Key]
        public int MaThanhToan { get; set; }

        public int MaDonHang { get; set; }

        [Required]
        [StringLength(50)]
        public string PhuongThuc { get; set; } = "Tiền mặt";

        public decimal SoTien { get; set; }

        public DateTime NgayThanhToan { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chưa thanh toán";

        public int? MaNhanVien { get; set; }

        [ForeignKey("MaDonHang")]
        public virtual DonHang DonHang { get; set; }

        [ForeignKey("MaNhanVien")]
        public virtual NhanVien NhanVien { get; set; }
    }
}
