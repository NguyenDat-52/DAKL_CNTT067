using System;
using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class ProductItemViewModel
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string DonViTinh { get; set; }
        public string TenDanhMuc { get; set; }
        public string HinhAnh { get; set; }
        public int SoLuongTon { get; set; }
        public decimal GiaGoc { get; set; }
        public decimal GiaKhuyenMai { get; set; }
        public int PhanTramGiam { get; set; }
        public string TenKhuyenMai { get; set; }
        public bool CoKhuyenMai => PhanTramGiam > 0 || GiaKhuyenMai < GiaGoc;
        public double SoSaoTrungBinh { get; set; } = 5.0;
        public int SoLuotDanhGia { get; set; } = 0;
    }

    public class HomeViewModel
    {
        public List<DanhMuc> Categories { get; set; } = new List<DanhMuc>();
        public List<ProductItemViewModel> PromotionalProducts { get; set; } = new List<ProductItemViewModel>();
        public List<ProductItemViewModel> BestSellers { get; set; } = new List<ProductItemViewModel>();
        public List<ProductItemViewModel> FeaturedProducts { get; set; } = new List<ProductItemViewModel>();
    }
}
