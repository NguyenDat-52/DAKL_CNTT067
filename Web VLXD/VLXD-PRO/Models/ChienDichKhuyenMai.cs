using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace VLXD_PRO.Models
{
    [Table("ChienDichKhuyenMai")]
    public class ChienDichKhuyenMai
    {
        [Key]
        public int MaChienDich { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên chiến dịch khuyến mãi.")]
        [StringLength(200)]
        public string TenChienDich { get; set; }

        [StringLength(500)]
        public string MoTa { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu chiến dịch.")]
        public DateTime NgayBatDau { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc chiến dịch.")]
        public DateTime NgayKetThuc { get; set; }

        public bool TrangThai { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public virtual ICollection<KhuyenMai> KhuyenMais { get; set; } = new List<KhuyenMai>();

        [NotMapped]
        public bool IsExpired => DateTime.Now > NgayKetThuc;

        [NotMapped]
        public bool IsNotStarted => DateTime.Now < NgayBatDau;

        [NotMapped]
        public bool IsCurrentlyActive => TrangThai && !IsExpired && !IsNotStarted;

        [NotMapped]
        public string EffectiveStatusLabel
        {
            get
            {
                if (IsExpired) return "Hết hạn (Tự động tắt)";
                if (!TrangThai) return "Đã tắt";
                if (IsNotStarted) return "Sắp diễn ra";
                return "Đang diễn ra";
            }
        }

        [NotMapped]
        public int ActiveRuleCount => KhuyenMais == null
            ? 0
            : KhuyenMais.Count(k => k.TrangThai && k.TuNgay <= DateTime.Now && k.DenNgay >= DateTime.Now && IsCurrentlyActive);
    }
}
