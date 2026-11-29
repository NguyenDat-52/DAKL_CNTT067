using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("DanhMuc")]
    public class DanhMuc
    {
        [Key]
        public int MaDanhMuc { get; set; }

        [Required]
        [StringLength(100)]
        public string TenDanhMuc { get; set; }

        [StringLength(500)]
        public string MoTa { get; set; }

        [StringLength(255)]
        public string HinhAnh { get; set; }

        public bool TrangThai { get; set; } = true;

        public virtual ICollection<SanPham> SanPhams { get; set; }
        public virtual ICollection<QuyCachKyThuat> QuyCachKyThuats { get; set; } = new List<QuyCachKyThuat>();
    }
}
