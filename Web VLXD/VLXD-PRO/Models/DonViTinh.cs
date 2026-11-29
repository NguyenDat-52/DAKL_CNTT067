using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("DonViTinh")]
    public class DonViTinh
    {
        [Key]
        public int MaDonVi { get; set; }

        [Required(ErrorMessage = "Tên đơn vị tính không được để trống.")]
        [StringLength(50)]
        public string TenDonVi { get; set; }

        [StringLength(200)]
        public string MoTa { get; set; }

        public bool LaMacDinh { get; set; } = false;

        public bool TrangThai { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }
}
