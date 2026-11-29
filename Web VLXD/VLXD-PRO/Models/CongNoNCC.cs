using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("CongNoNCC")]
    public class CongNoNCC
    {
        [Key]
        public int MaCongNo { get; set; }

        public int MaNhaCungCap { get; set; }

        public int MaPhieuNhap { get; set; }

        public DateTime NgayGhiNhan { get; set; } = DateTime.Now;

        public DateTime? HanThanhToan { get; set; }

        public decimal TongTienPhieu { get; set; } = 0;

        public decimal GiaTriGiamTru { get; set; } = 0;

        public decimal SoTienPhaiTra { get; set; } = 0;

        public decimal SoTienDaTra { get; set; } = 0;

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chưa thanh toán";

        [StringLength(500)]
        public string GhiChu { get; set; }

        [NotMapped]
        public decimal ConLaiPhaiTra => SoTienPhaiTra > SoTienDaTra ? (SoTienPhaiTra - SoTienDaTra) : 0;

        [ForeignKey("MaNhaCungCap")]
        public virtual NhaCungCap NhaCungCap { get; set; }

        [ForeignKey("MaPhieuNhap")]
        public virtual PhieuNhap PhieuNhap { get; set; }
    }
}
