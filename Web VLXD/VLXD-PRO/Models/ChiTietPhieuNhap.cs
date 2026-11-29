using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("ChiTietPhieuNhap")]
    public class ChiTietPhieuNhap
    {
        [Key]
        public int MaChiTietPhieuNhap { get; set; }

        public int MaPhieuNhap { get; set; }

        public int MaSanPham { get; set; }

        public int? MaBienThe { get; set; }

        public int SoLuong { get; set; }

        public decimal DonGiaNhap { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public decimal ThanhTien { get; set; }

        public int? SoLuongThucNhan { get; set; }

        public int SoLuongLoi { get; set; } = 0;

        [StringLength(500)]
        public string GhiChuKiemTra { get; set; }

        [ForeignKey("MaPhieuNhap")]
        public virtual PhieuNhap PhieuNhap { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        [ForeignKey("MaBienThe")]
        public virtual BienTheSanPham BienTheSanPham { get; set; }
    }
}
