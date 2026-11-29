using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("SanPham")]
    public class SanPham
    {
        [Key]
        public int MaSanPham { get; set; }

        public int MaDanhMuc { get; set; }

        [Required]
        [StringLength(200)]
        public string TenSanPham { get; set; }

        [Required]
        [StringLength(50)]
        public string DonViTinh { get; set; }

        public int? MaQuyCach { get; set; }

        [StringLength(150)]
        public string TenQuyCach { get; set; }

        public string MoTa { get; set; }

        [StringLength(500)]
        public string HinhAnh { get; set; }

        public int SoLuongTon { get; set; }

        public bool TrangThai { get; set; } = true;

        public bool ChoPhepBanLe { get; set; } = true;

        public bool ApDungGioiHan { get; set; } = false;

        public int? SoLuongToiThieu { get; set; }

        public int? SoLuongToiDa { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        [ForeignKey("MaDanhMuc")]
        public virtual DanhMuc DanhMuc { get; set; }

        [ForeignKey("MaQuyCach")]
        public virtual QuyCachKyThuat QuyCachKyThuat { get; set; }

        public virtual ICollection<GiaBan> GiaBans { get; set; }
        public virtual ICollection<BienTheSanPham> BienTheSanPhams { get; set; } = new List<BienTheSanPham>();
        public virtual ICollection<SanPham_KhuyenMai> SanPham_KhuyenMais { get; set; }
        public virtual ICollection<KhuyenMai> KhuyenMais { get; set; } = new List<KhuyenMai>();
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }
        public virtual ICollection<ChiTietDoiTra> ChiTietDoiTras { get; set; }
        public virtual ICollection<DanhGia> DanhGias { get; set; }
        public virtual ICollection<NhaCungCap_SanPham> NhaCungCap_SanPhams { get; set; }
        public virtual ICollection<QuyDoiDonVi> QuyDoiDonVis { get; set; }
        public virtual ICollection<BienDongTonKho> BienDongTonKhos { get; set; } = new List<BienDongTonKho>();
    }
}
