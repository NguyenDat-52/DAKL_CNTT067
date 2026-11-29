using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("DoiTra")]
    public class DoiTra
    {
        [Key]
        public int MaDoiTra { get; set; }

        public int MaDonHang { get; set; }

        public int MaKhachHang { get; set; }

        public DateTime NgayYeuCau { get; set; } = DateTime.Now;

        [Required]
        [StringLength(500)]
        public string LyDo { get; set; }

        [StringLength(50)]
        public string LoaiYeuCau { get; set; } = "Đổi hàng";

        [StringLength(100)]
        public string PhuongAn { get; set; }

        [StringLength(500)]
        public string HinhAnh { get; set; }

        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ duyệt";

        [StringLength(500)]
        public string GhiChu { get; set; }

        [ForeignKey("MaDonHang")]
        public virtual DonHang DonHang { get; set; }

        [ForeignKey("MaKhachHang")]
        public virtual KhachHang KhachHang { get; set; }

        public virtual ICollection<ChiTietDoiTra> ChiTietDoiTras { get; set; }
    }
}
