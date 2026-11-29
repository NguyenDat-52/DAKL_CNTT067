using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("GiaBan")]
    public class GiaBan
    {
        [Key]
        public int MaGia { get; set; }

        public int MaSanPham { get; set; }

        public decimal Gia { get; set; }

        public DateTime TuNgay { get; set; } = DateTime.Now;

        public DateTime? DenNgay { get; set; }

        public bool TrangThai { get; set; } = true;

        [StringLength(255)]
        public string LyDo { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }
    }
}
