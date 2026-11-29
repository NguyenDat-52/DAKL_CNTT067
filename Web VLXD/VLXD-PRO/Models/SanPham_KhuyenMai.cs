using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("SanPham_KhuyenMai")]
    public class SanPham_KhuyenMai
    {
        [Key, Column(Order = 0)]
        public int MaSanPham { get; set; }

        [Key, Column(Order = 1)]
        public int MaKhuyenMai { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        [ForeignKey("MaKhuyenMai")]
        public virtual KhuyenMai KhuyenMai { get; set; }
    }
}
