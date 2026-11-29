using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VLXD_PRO.Models
{
    public class ImportItemViewModel
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string TenDanhMuc { get; set; }
        public string DonViTinh { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGiaNhap { get; set; }
        public decimal ThanhTien => SoLuong * DonGiaNhap;
    }

    public class ImportCreateViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp.")]
        public int MaNhaCungCap { get; set; }

        public DateTime NgayNhap { get; set; } = DateTime.Now;

        public string GhiChu { get; set; }

        public string ActionType { get; set; } // "Draft" or "Confirm"

        public List<ImportItemViewModel> Items { get; set; } = new List<ImportItemViewModel>();
    }

    public class BatchProductItemViewModel
    {
        [Required(ErrorMessage = "Tên sản phẩm không được để trống.")]
        public string TenSanPham { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
        public int MaDanhMuc { get; set; }

        public string LoaiSanPham { get; set; }

        public int? MaQuyCach { get; set; }

        public string QuyCach { get; set; }

        public string TenBienThe { get; set; }

        public string MaSKU { get; set; }

        public decimal? GiaBanBienThe { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập đơn vị tính.")]
        public string DonViTinh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá bán.")]
        [Range(1000, 1000000000, ErrorMessage = "Giá bán phải lớn hơn 0.")]
        public decimal GiaBan { get; set; }

        public bool ChoPhepBanLe { get; set; } = true;

        public string HinhAnh { get; set; }

        public string MoTa { get; set; }
    }

    public class BatchProductCreateViewModel
    {
        public List<BatchProductItemViewModel> Products { get; set; } = new List<BatchProductItemViewModel>();
    }

    public class ImportAcceptItemInput
    {
        public int MaChiTietPhieuNhap { get; set; }
        public int MaSanPham { get; set; }
        public int SoLuongDat { get; set; }
        public int SoLuongThucNhan { get; set; }
        public int SoLuongLoi { get; set; }
        public string LoaiSuCo { get; set; }
        public string GhiChuKiemTra { get; set; }
        public decimal DonGiaNhap { get; set; }
    }

    public class SupplierDebtDashboardViewModel
    {
        public List<CongNoNCC> CongNoList { get; set; } = new List<CongNoNCC>();
        public decimal TongTienPhieu { get; set; }
        public decimal TongGiamTru { get; set; }
        public decimal TongPhaiTra { get; set; }
        public decimal TongDaTra { get; set; }
        public decimal TongConLai => TongPhaiTra > TongDaTra ? (TongPhaiTra - TongDaTra) : 0m;
    }
}
