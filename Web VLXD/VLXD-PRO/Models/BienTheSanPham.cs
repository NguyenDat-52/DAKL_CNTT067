using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("BienTheSanPham")]
    public class BienTheSanPham
    {
        [Key]
        public int MaBienThe { get; set; }

        public int MaSanPham { get; set; }

        [Required]
        [StringLength(100)]
        public string TenBienThe { get; set; }

        [StringLength(50)]
        public string MaSKU { get; set; }

        public decimal GiaNhap { get; set; } = 0;

        public decimal GiaBan { get; set; } = 0;

        public int SoLuongTon { get; set; } = 0;

        [StringLength(500)]
        public string HinhAnh { get; set; }

        public bool TrangThai { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        public virtual System.Collections.Generic.ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new System.Collections.Generic.List<ChiTietDonHang>();
        public virtual System.Collections.Generic.ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new System.Collections.Generic.List<ChiTietPhieuNhap>();
        public virtual System.Collections.Generic.ICollection<ChiTietDoiTra> ChiTietDoiTras { get; set; } = new System.Collections.Generic.List<ChiTietDoiTra>();
        public virtual System.Collections.Generic.ICollection<BienDongTonKho> BienDongTonKhos { get; set; } = new System.Collections.Generic.List<BienDongTonKho>();
    }
}
