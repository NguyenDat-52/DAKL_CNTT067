using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("PhieuNhap")]
    public class PhieuNhap
    {
        [Key]
        public int MaPhieuNhap { get; set; }

        public int MaNhaCungCap { get; set; }

        public int MaNhanVien { get; set; }

        public DateTime NgayNhap { get; set; } = DateTime.Now;

        public decimal TongTien { get; set; }

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ nghiệm thu";

        [StringLength(50)]
        public string TrangThaiNghiemThu { get; set; } = "Chờ nghiệm thu";

        public DateTime? NgayNghiemThu { get; set; }

        [StringLength(100)]
        public string NguoiNghiemThu { get; set; }

        public decimal TongTienThucTe { get; set; } = 0;

        [StringLength(500)]
        public string GhiChu { get; set; }

        [ForeignKey("MaNhaCungCap")]
        public virtual NhaCungCap NhaCungCap { get; set; }

        [ForeignKey("MaNhanVien")]
        public virtual NhanVien NhanVien { get; set; }

        public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }
        public virtual ICollection<BienBanSuCoNhap> BienBanSuCoNhaps { get; set; }
        public virtual ICollection<CongNoNCC> CongNoNCCs { get; set; }
    }
}
