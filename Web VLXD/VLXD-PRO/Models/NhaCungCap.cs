using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("NhaCungCap")]
    public class NhaCungCap
    {
        [Key]
        public int MaNhaCungCap { get; set; }

        [Required]
        [StringLength(200)]
        public string TenNhaCungCap { get; set; }

        [StringLength(20)]
        public string SoDienThoai { get; set; }

        [StringLength(100)]
        public string Email { get; set; }

        [StringLength(255)]
        public string DiaChi { get; set; }

        public bool TrangThai { get; set; } = true;

        public virtual ICollection<PhieuNhap> PhieuNhaps { get; set; }
        public virtual ICollection<NhaCungCap_SanPham> NhaCungCap_SanPhams { get; set; }
    }
}
