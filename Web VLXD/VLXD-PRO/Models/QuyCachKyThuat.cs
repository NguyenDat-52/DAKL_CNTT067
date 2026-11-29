using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("QuyCachKyThuat")]
    public class QuyCachKyThuat
    {
        [Key]
        public int MaQuyCach { get; set; }

        public int? MaDanhMuc { get; set; }

        [Required(ErrorMessage = "Tên quy cách kỹ thuật không được để trống.")]
        [StringLength(150)]
        public string TenQuyCach { get; set; }

        [StringLength(300)]
        public string MoTa { get; set; }

        public bool TrangThai { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        [ForeignKey("MaDanhMuc")]
        public virtual DanhMuc DanhMuc { get; set; }

        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}
