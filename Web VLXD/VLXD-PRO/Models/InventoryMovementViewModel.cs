using System;
using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class InventoryMovementVariantViewModel
    {
        public int MaBienThe { get; set; }
        public string TenBienThe { get; set; }
        public string MaSKU { get; set; }
        public int TonDauNgay { get; set; }
        public int NhapTrongNgay { get; set; }
        public int XuatTrongNgay { get; set; }
        public int BienDongRong { get; set; }
        public int TonCuoiNgay { get; set; }
    }

    public class InventoryMovementItemViewModel
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string TenDanhMuc { get; set; }
        public string DonViTinh { get; set; }
        public int TonDauNgay { get; set; }
        public int NhapTrongNgay { get; set; }
        public int XuatTrongNgay { get; set; }
        public int BienDongRong { get; set; }
        public int TonCuoiNgay { get; set; }

        public List<InventoryMovementVariantViewModel> Variants { get; set; } = new List<InventoryMovementVariantViewModel>();
    }
}
