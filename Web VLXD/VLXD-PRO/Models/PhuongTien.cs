using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("PhuongTien")]
    public class PhuongTien
    {
        [Key]
        public int MaPhuongTien { get; set; }

        [Required]
        [StringLength(100)]
        public string TenPhuongTien { get; set; }

        [Required]
        [StringLength(50)]
        public string LoaiXe { get; set; } // 'Xe máy', 'Xe ba gác', 'Xe tải'

        [Required]
        [StringLength(30)]
        public string BienSo { get; set; }

        public int TaiTrongKg { get; set; }

        public double? TheTichToiDaM3 { get; set; }

        [Required]
        [StringLength(50)]
        public string TrangThai { get; set; } = "Đang hoạt động"; // 'Đang hoạt động', 'Nghỉ'

        [StringLength(255)]
        public string GhiChu { get; set; }

        public virtual ICollection<GiaoHang> GiaoHangs { get; set; }
    }
}
