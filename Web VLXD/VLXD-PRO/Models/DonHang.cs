using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("DonHang")]
    public class DonHang
    {
        [Key]
        public int MaDonHang { get; set; }

        public int MaKhachHang { get; set; }

        public DateTime NgayDat { get; set; } = DateTime.Now;

        [Required]
        [StringLength(100)]
        public string NguoiNhan { get; set; }

        [Required]
        [StringLength(20)]
        public string SoDienThoaiNhan { get; set; }

        [Required]
        [StringLength(255)]
        public string DiaChiGiao { get; set; }

        public decimal TongTien { get; set; }

        public decimal? PhiVanChuyen { get; set; } = 0;

        [StringLength(100)]
        public string QuyCachTinhPhi { get; set; }

        public bool HenGiaoNgayMai { get; set; } = false;

        public DateTime? NgayHenGiao { get; set; }

        [StringLength(50)]
        public string KhuVucGiaoHang { get; set; } = "Nội thành";

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ xác nhận";

        [StringLength(500)]
        public string GhiChu { get; set; }

        public bool DaTruKho { get; set; } = false;

        public decimal? SoTienDatCoc { get; set; } = 0;

        public decimal? DaThanhToan { get; set; } = 0;

        [StringLength(500)]
        public string LyDoHuy { get; set; }

        public DateTime? NgayHuy { get; set; }

        [StringLength(100)]
        public string NguoiHuy { get; set; }

        public decimal SoTienHoan { get; set; } = 0;

        [StringLength(500)]
        public string LyDoDieuChinh { get; set; }

        public int? MaNhanVien { get; set; }

        [ForeignKey("MaKhachHang")]
        public virtual KhachHang KhachHang { get; set; }

        [ForeignKey("MaNhanVien")]
        public virtual NhanVien NhanVien { get; set; }

        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public virtual ICollection<ThanhToan> ThanhToans { get; set; }
        public virtual ICollection<GiaoHang> GiaoHangs { get; set; }
        public virtual ICollection<DoiTra> DoiTras { get; set; }
        public virtual ICollection<DanhGia> DanhGias { get; set; }
    }
}
