using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("QuyDoiDonVi")]
    public class QuyDoiDonVi
    {
        [Key]
        public int MaQuyDoi { get; set; }

        public int MaSanPham { get; set; }

        [Required]
        [StringLength(50)]
        public string TenDonViQuyDoi { get; set; }

        [Required]
        [StringLength(50)]
        public string TenDonViGoc { get; set; }

        public decimal HeSoQuyDoi { get; set; }

        public decimal GiaBanQuyDoi { get; set; }

        [StringLength(255)]
        public string GhiChu { get; set; }

        public bool TrangThai { get; set; } = true;

        [ForeignKey("MaSanPham")]
        public virtual SanPham SanPham { get; set; }
    }
}
