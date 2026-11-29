using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("ChiTietDoiTra")]
    public class ChiTietDoiTra
    {
        [Key]
        public int MaChiTietDoiTra { get; set; }

        public int MaDoiTra { get; set; }

        public int MaSanPham { get; set; }

        public int? MaBienThe { get; set; }

        public int SoLuong { get; set; }

        [ForeignKey("MaDoiTra")]
        public virtual DoiTra DoiTra { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }

        [ForeignKey("MaBienThe")]
        public virtual BienTheSanPham BienTheSanPham { get; set; }
    }
}
