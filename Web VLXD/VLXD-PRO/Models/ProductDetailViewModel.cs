using System;
using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class ReviewItemViewModel
    {
        public int MaDanhGia { get; set; }
        public string TenKhachHang { get; set; }
        public int SoSao { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayDanhGia { get; set; }
        public bool DaMuaHang { get; set; } = true;
        public DateTime? NgayMuaHang { get; set; }
    }

    public class ProductDetailViewModel
    {
        public int MaSanPham { get; set; }
        public int MaDanhMuc { get; set; }
        public string TenDanhMuc { get; set; }
        public string TenSanPham { get; set; }
        public string DonViTinh { get; set; }
        public string MoTa { get; set; }
        public string HinhAnh { get; set; }
        public int SoLuongTon { get; set; }
        public DateTime NgayTao { get; set; }
        public bool ChoPhepBanLe { get; set; } = true;
        public bool ApDungGioiHan { get; set; } = false;
        public int? SoLuongToiThieu { get; set; }
        public int? SoLuongToiDa { get; set; }

        public decimal GiaGoc { get; set; }
        public decimal GiaKhuyenMai { get; set; }
        public int PhanTramGiam { get; set; }
        public string TenKhuyenMai { get; set; }
        public bool CoKhuyenMai => PhanTramGiam > 0 || GiaKhuyenMai < GiaGoc;

        public List<GiaBan> LichSuGia { get; set; } = new List<GiaBan>();
        public List<ReviewItemViewModel> DanhGias { get; set; } = new List<ReviewItemViewModel>();
        public double SoSaoTrungBinh { get; set; } = 5.0;
        public int TongSoDanhGia { get; set; } = 0;

        // Review Eligibility for Logged-In Customer
        public bool CanReview { get; set; } = false;
        public string ReviewEligibilityMessage { get; set; }
        public DateTime? CustomerPurchasedDate { get; set; }

        // Unit Conversions & Flexible Retail Sales
        public List<QuyDoiDonVi> QuyDoiDonVis { get; set; } = new List<QuyDoiDonVi>();

        // Product Variants (Part 1)
        public List<BienTheSanPham> BienThes { get; set; } = new List<BienTheSanPham>();
        public int? SelectedBienTheId { get; set; }

        // Promotions & Quantity-based Discounts
        public List<KhuyenMai> ActivePromotions { get; set; } = new List<KhuyenMai>();
        public KhuyenMai QuantityPromotion { get; set; }

        public List<ProductItemViewModel> SanPhamLienQuan { get; set; } = new List<ProductItemViewModel>();
    }
}
