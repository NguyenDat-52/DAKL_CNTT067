using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("XacThucOTP")]
    public class XacThucOTP
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Email { get; set; }

        [Required]
        [StringLength(10)]
        public string MaOTP { get; set; }

        public DateTime ThoiGianHetHan { get; set; }

        public bool DaSuDung { get; set; } = false;

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }
}
