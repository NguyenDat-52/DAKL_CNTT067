using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("NhaCungCap_SanPham")]
    public class NhaCungCap_SanPham
    {
        [Key, Column(Order = 0)]
        public int MaNhaCungCap { get; set; }

        [Key, Column(Order = 1)]
        public int MaSanPham { get; set; }

        public DateTime? NgayLienKet { get; set; } = DateTime.Now;

        [ForeignKey("MaNhaCungCap")]
        public virtual NhaCungCap NhaCungCap { get; set; }

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }
    }
}
