using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("GiaoHang")]
    public class GiaoHang
    {
        [Key]
        public int MaGiaoHang { get; set; }

        public int MaDonHang { get; set; }

        public int? MaNhanVienGiao { get; set; }

        public DateTime? NgayGiao { get; set; }

        public DateTime? NgayGiaoDuKien { get; set; }

        public double? ViDo { get; set; }

        public double? KinhDo { get; set; }

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ giao hàng";

        [StringLength(500)]
        public string GhiChu { get; set; }

        public int? MaPhuongTien { get; set; }

        public DateTime? ThoiGianNhanDon { get; set; }

        public DateTime? ThoiGianBanGiaoKho { get; set; }

        public DateTime? ThoiGianLayHang { get; set; }

        public DateTime? ThoiGianBatDauGiao { get; set; }

        public DateTime? ThoiGianToiNoi { get; set; }

        public DateTime? ThoiGianThuTien { get; set; }

        public decimal? SoTienThuThucTe { get; set; }

        public DateTime? ThoiGianDoiSoat { get; set; }

        [StringLength(100)]
        public string NguoiDoiSoat { get; set; }

        [StringLength(50)]
        public string TrangThaiDoiSoat { get; set; } = "Chưa đối soát";

        [StringLength(500)]
        public string HinhAnhXacNhan { get; set; }

        [StringLength(100)]
        public string PhanLoaiSuCo { get; set; }

        [StringLength(500)]
        public string LyDoThatBai { get; set; }

        public int SoLanGiaoThatBai { get; set; } = 0;

        public DateTime? ThoiGianSuCo { get; set; }

        public int? MaNhanVienTuChoi { get; set; }

        [StringLength(100)]
        public string TrangThaiXuLySuCo { get; set; }

        [ForeignKey("MaDonHang")]
        public virtual DonHang DonHang { get; set; }

        [ForeignKey("MaNhanVienGiao")]
        public virtual NhanVien NhanVienGiao { get; set; }

        [ForeignKey("MaPhuongTien")]
        public virtual PhuongTien PhuongTien { get; set; }
    }
}
