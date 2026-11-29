using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VLXD_PRO.Models
{
    [Table("CauHinhThanhToan")]
    public class CauHinhThanhToan
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MaCauHinh { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tên ngân hàng")]
        public string TenNganHang { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Số tài khoản")]
        public string SoTaiKhoan { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Chủ tài khoản")]
        public string ChuTaiKhoan { get; set; }

        [StringLength(500)]
        [Display(Name = "Hình ảnh mã QR")]
        public string HinhAnhQR { get; set; }

        [StringLength(500)]
        [Display(Name = "Mã QR dự phòng / Dữ liệu")]
        public string MaQRDuPhong { get; set; }

        [StringLength(200)]
        [Display(Name = "Cú pháp nội dung chuyển khoản")]
        public string CuPhapNoiDung { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú hướng dẫn")]
        public string GhiChuHuongDan { get; set; }

        public DateTime NgayCapNhat { get; set; } = DateTime.Now;
    }
}
