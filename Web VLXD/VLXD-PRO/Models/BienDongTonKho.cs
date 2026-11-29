using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("BienDongTonKho")]
    public class BienDongTonKho
    {
        [Key]
        public int MaBienDong { get; set; }

        [Column(TypeName = "date")]
        public DateTime Ngay { get; set; } = DateTime.Today;

        public int MaSanPham { get; set; }

        public int? MaBienThe { get; set; }

        public int TonDauNgay { get; set; } = 0;

        public int NhapTrongNgay { get; set; } = 0;

        public int XuatTrongNgay { get; set; } = 0;

        public int BienDong { get; set; } = 0;

        public int TonCuoiNgay { get; set; } = 0;

        [StringLength(255)]
        public string GhiChu { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        [ForeignKey("MaBienThe")]
        public virtual BienTheSanPham BienTheSanPham { get; set; }
    }
}
