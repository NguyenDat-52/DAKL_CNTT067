using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("DanhGia")]
    public class DanhGia
    {
        [Key]
        public int MaDanhGia { get; set; }

        public int MaSanPham { get; set; }

        public int MaKhachHang { get; set; }

        public int MaDonHang { get; set; }

        [Range(1, 5)]
        public int SoSao { get; set; }

        [StringLength(1000)]
        public string NoiDung { get; set; }

        public DateTime NgayDanhGia { get; set; } = DateTime.Now;

        public bool TrangThai { get; set; } = true;

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        [ForeignKey("MaKhachHang")]
        public virtual KhachHang KhachHang { get; set; }

        [ForeignKey("MaDonHang")]
        public virtual DonHang DonHang { get; set; }
    }
}
