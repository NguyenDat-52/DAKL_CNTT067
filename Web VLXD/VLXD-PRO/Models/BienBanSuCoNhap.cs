using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("BienBanSuCoNhap")]
    public class BienBanSuCoNhap
    {
        [Key]
        public int MaSuCo { get; set; }

        public int MaPhieuNhap { get; set; }

        public int? MaSanPham { get; set; }

        public int? MaNhanVienLap { get; set; }

        public DateTime NgayLap { get; set; } = DateTime.Now;

        [Required]
        [StringLength(100)]
        public string LoaiSuCo { get; set; }

        public int SoLuongThieu { get; set; } = 0;

        public int SoLuongLoi { get; set; } = 0;

        public decimal GiaTriGiamTru { get; set; } = 0;

        [Required]
        [StringLength(500)]
        public string MoTaChiTiet { get; set; }

        [StringLength(200)]
        public string HuongXuLy { get; set; } = "Trả lại NCC & Giảm trừ công nợ";

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ xử lý";

        [ForeignKey("MaPhieuNhap")]
        public virtual PhieuNhap PhieuNhap { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        [ForeignKey("MaNhanVienLap")]
        public virtual NhanVien NhanVien { get; set; }
    }
}
