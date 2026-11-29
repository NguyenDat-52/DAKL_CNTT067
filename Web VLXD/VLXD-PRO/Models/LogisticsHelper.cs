using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace VLXD_PRO.Models
{
    public class VehicleRecommendation
    {
        public double TotalWeightKg { get; set; }
        public double EstimatedVolumeM3 { get; set; }
        public string RecommendedVehicleType { get; set; } // "Xe máy", "Xe ba gác", "Xe tải"
        public string RecommendationReason { get; set; }
        public bool CanBundle { get; set; }
        public string BundleSuggestion { get; set; }
        public string BadgeClass { get; set; }
    }

    public class OrderStockCheckResult
    {
        public bool IsStockSufficient { get; set; }
        public int TotalItemsCount { get; set; }
        public int MissingItemsCount { get; set; }
        public List<StockItemDetail> Items { get; set; } = new List<StockItemDetail>();
    }

    public class StockItemDetail
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string HinhAnh { get; set; }
        public string DonViTinh { get; set; }
        public string DonViTinhGoc { get; set; }
        public int SoLuongYeuCau { get; set; }
        public int SoLuongYeuCauGoc { get; set; }
        public int SoLuongTon { get; set; }
        public bool IsSufficient { get; set; }
        public int SoLuongThieu { get; set; }
    }

    public static class LogisticsHelper
    {
        /// <summary>
        /// Calculate estimated weight and volume for an order, then recommend the appropriate vehicle.
        /// </summary>
        public static VehicleRecommendation AnalyzeOrderLogistics(IEnumerable<ChiTietDonHang> items, string deliveryArea = "")
        {
            double totalWeightKg = 0;
            double totalVolumeM3 = 0;
            bool hasBulkySteelOrSand = false;

            if (items != null)
            {
                foreach (var item in items)
                {
                    var sp = item.SanPham;
                    string name = (sp?.TenSanPham ?? "").ToLower();
                    string unit = (item.DonViTinh ?? sp?.DonViTinh ?? "").ToLower();
                    int qty = item.SoLuong;

                    if (name.Contains("xi măng"))
                    {
                        if (unit.Contains("bao"))
                        {
                            totalWeightKg += qty * 50.0;
                            totalVolumeM3 += qty * 0.035;
                        }
                        else
                        {
                            totalWeightKg += qty * 1.0;
                            totalVolumeM3 += qty * 0.001;
                        }
                    }
                    else if (name.Contains("gạch"))
                    {
                        if (unit.Contains("thùng"))
                        {
                            totalWeightKg += qty * 16.0;
                            totalVolumeM3 += qty * 0.015;
                        }
                        else // Viên
                        {
                            totalWeightKg += qty * 1.8;
                            totalVolumeM3 += qty * 0.0012;
                        }
                    }
                    else if (name.Contains("thép") || name.Contains("sắt"))
                    {
                        hasBulkySteelOrSand = true;
                        if (unit.Contains("cây"))
                        {
                            totalWeightKg += qty * 8.5; // average D10/D12
                            totalVolumeM3 += qty * 0.05;
                        }
                        else
                        {
                            totalWeightKg += qty * 1.0;
                            totalVolumeM3 += qty * 0.001;
                        }
                    }
                    else if (name.Contains("cát") || name.Contains("đá"))
                    {
                        hasBulkySteelOrSand = true;
                        if (unit.Contains("khối") || unit.Contains("m3") || unit.Contains("m³"))
                        {
                            totalWeightKg += qty * 1450.0;
                            totalVolumeM3 += qty * 1.0;
                        }
                        else
                        {
                            totalWeightKg += qty * 25.0; // bao
                            totalVolumeM3 += qty * 0.02;
                        }
                    }
                    else if (name.Contains("sơn"))
                    {
                        if (unit.Contains("thùng"))
                        {
                            totalWeightKg += qty * 20.0;
                            totalVolumeM3 += qty * 0.025;
                        }
                        else
                        {
                            totalWeightKg += qty * 1.2;
                            totalVolumeM3 += qty * 0.001;
                        }
                    }
                    else
                    {
                        totalWeightKg += qty * 2.0;
                        totalVolumeM3 += qty * 0.005;
                    }
                }
            }

            totalWeightKg = Math.Round(totalWeightKg, 1);
            totalVolumeM3 = Math.Round(totalVolumeM3, 2);

            var rec = new VehicleRecommendation
            {
                TotalWeightKg = totalWeightKg,
                EstimatedVolumeM3 = totalVolumeM3
            };

            // Business Rules for Vehicle selection & bundling:
            // 1. Light retail (< 80 kg) and not long steel/bulk sand -> Xe máy & Suggest Bundling
            if (totalWeightKg <= 80 && !hasBulkySteelOrSand)
            {
                rec.RecommendedVehicleType = "Xe máy";
                rec.RecommendationReason = $"Đơn hàng gọn nhẹ ({totalWeightKg} kg, ~{totalVolumeM3} m³). Phù hợp vận chuyển nhanh bằng Xe máy.";
                rec.CanBundle = true;
                rec.BundleSuggestion = string.IsNullOrEmpty(deliveryArea) 
                    ? "Gợi ý: Đơn hàng nhỏ, có thể gộp với các đơn lân cận để giao một chuyến bằng Xe máy."
                    : $"Gợi ý: Đơn hàng nhỏ ({totalWeightKg} kg), đề xuất gộp cùng các đơn khác ở khu vực '{deliveryArea}' để tối ưu chi phí xe máy.";
                rec.BadgeClass = "bg-info text-dark";
            }
            // 2. Medium (80 - 1000 kg) or non-bulky medium load -> Xe ba gác
            else if (totalWeightKg <= 1000 && totalVolumeM3 <= 1.5)
            {
                rec.RecommendedVehicleType = "Xe ba gác";
                rec.RecommendationReason = $"Khối lượng trung bình ({totalWeightKg} kg, ~{totalVolumeM3} m³). Phù hợp chở ngõ hẻm/công trình vừa bằng Xe ba gác.";
                rec.CanBundle = false;
                rec.BundleSuggestion = "Đơn hàng độc lập, khuyến nghị điều xe ba gác máy chở trực tiếp tới công trình.";
                rec.BadgeClass = "bg-warning text-dark";
            }
            // 3. Heavy (> 1000 kg or bulky) -> Xe tải
            else
            {
                rec.RecommendedVehicleType = "Xe tải";
                rec.RecommendationReason = $"Đơn hàng tải trọng nặng ({totalWeightKg} kg, ~{totalVolumeM3} m³ hoặc sắt thép/cát đá cồng kềnh). Bắt buộc sử dụng Xe tải chuyên dụng (2.5T - 5T).";
                rec.CanBundle = false;
                rec.BundleSuggestion = "Đơn hàng trọng tải lớn, cần xe tải ben hoặc xe tải thùng kèm bốc xếp.";
                rec.BadgeClass = "bg-danger text-white";
            }

            return rec;
        }

        /// <summary>
        /// Check actual stock availability for all items in an order.
        /// </summary>
        public static OrderStockCheckResult CheckOrderStock(VLXDContext db, int orderId)
        {
            var result = new OrderStockCheckResult();
            var items = db.ChiTietDonHangs
                .Include(c => c.SanPham)
                .Where(c => c.MaDonHang == orderId)
                .ToList();

            result.TotalItemsCount = items.Count;
            bool allSufficient = true;

            foreach (var item in items)
            {
                var sp = item.SanPham;
                int reqBase = item.SoLuong;
                string baseUnit = sp != null ? sp.DonViTinh : item.DonViTinh;

                // Check unit conversion
                if (sp != null && !string.IsNullOrEmpty(item.DonViTinh) && item.DonViTinh != sp.DonViTinh)
                {
                    var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == sp.MaSanPham && q.TenDonViQuyDoi == item.DonViTinh && q.TrangThai);
                    if (qd != null && qd.HeSoQuyDoi > 0)
                    {
                        reqBase = (int)Math.Max(1, Math.Ceiling((decimal)item.SoLuong / qd.HeSoQuyDoi));
                    }
                }

                int inStock = sp?.SoLuongTon ?? 0;
                bool isSufficient = inStock >= reqBase;
                if (!isSufficient)
                {
                    allSufficient = false;
                    result.MissingItemsCount++;
                }

                result.Items.Add(new StockItemDetail
                {
                    MaSanPham = item.MaSanPham,
                    TenSanPham = sp?.TenSanPham ?? ("Sản phẩm #" + item.MaSanPham),
                    HinhAnh = sp?.HinhAnh ?? "/Images/no-image.jpg",
                    DonViTinh = item.DonViTinh,
                    DonViTinhGoc = baseUnit,
                    SoLuongYeuCau = item.SoLuong,
                    SoLuongYeuCauGoc = reqBase,
                    SoLuongTon = inStock,
                    IsSufficient = isSufficient,
                    SoLuongThieu = isSufficient ? 0 : (reqBase - inStock)
                });
            }

            result.IsStockSufficient = allSufficient;
            return result;
        }

        /// <summary>
        /// Strictly deduct inventory ONLY when order reaches 'Đã giao' or 'Hoàn thành'.
        /// Idempotent: checks DaTruKho flag to prevent double deduction.
        /// </summary>
        /// <summary>
        /// 4 Flexible Shipping Fee rules (Part 3)
        /// 1. KhoangCach: Theo km (30,000đ cho 3km đầu + 10,000đ/km tiếp theo)
        /// 2. KhoiLuongTheTich: 500đ/kg hoặc 150,000đ/m3
        /// 3. KhuVuc: Nội thành 150k, Ngoại thành 350k
        /// 4. PhuongTien: Xe máy 50k, Ba gác 150k, Xe tải 350k
        /// 5. TuCho: Tự chở = 0đ
        /// </summary>
        public static decimal CalculateFlexibleShippingFee(string feeMode, decimal distanceKm = 0, decimal totalWeightKg = 0, decimal totalVolumeM3 = 0, string area = "Nội thành", string vehicleType = "Xe tải")
        {
            if (string.Equals(feeMode, "TuCho", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(feeMode, "KhoangCach", StringComparison.OrdinalIgnoreCase))
            {
                if (distanceKm <= 0) distanceKm = 5;
                if (distanceKm <= 3) return 30000;
                return 30000 + (Math.Ceiling(distanceKm - 3) * 10000);
            }

            if (string.Equals(feeMode, "KhoiLuongTheTich", StringComparison.OrdinalIgnoreCase))
            {
                decimal feeByWeight = totalWeightKg * 500;
                decimal feeByVolume = totalVolumeM3 * 150000;
                decimal maxFee = Math.Max(feeByWeight, feeByVolume);
                return Math.Max(50000, Math.Round(maxFee / 1000, 0) * 1000);
            }

            if (string.Equals(feeMode, "PhuongTien", StringComparison.OrdinalIgnoreCase))
            {
                string v = (vehicleType ?? "").ToLower();
                if (v.Contains("máy")) return 50000;
                if (v.Contains("ba gác") || v.Contains("ba-gác") || v.Contains("bagac")) return 150000;
                return 350000;
            }

            // Default: "KhuVuc"
            string a = (area ?? "").ToLower();
            if (a.Contains("ngoại")) return 350000;
            return 150000;
        }

        /// <summary>
        /// Business constraint: Chỉ khi có Shipper nhận đơn và được phân công phương tiện cụ thể mới cho phép bắt đầu vận chuyển.
        /// </summary>
        public static bool CanStartDelivery(GiaoHang delivery, out string reason)
        {
            if (delivery == null)
            {
                reason = "Không tìm thấy thông tin chuyến giao hàng.";
                return false;
            }

            if (!delivery.MaNhanVienGiao.HasValue || delivery.MaNhanVienGiao.Value <= 0)
            {
                reason = "Đơn hàng chưa có shipper nhận, không thể bắt đầu vận chuyển";
                return false;
            }

            if (!delivery.MaPhuongTien.HasValue || delivery.MaPhuongTien.Value <= 0)
            {
                reason = "Đơn hàng chưa được phân công phương tiện vận chuyển (xe máy, ba gác hoặc xe tải), không thể bắt đầu giao.";
                return false;
            }

            reason = null;
            return true;
        }

        /// <summary>
        /// Quy tắc đối soát COD & làm tròn tiền lẻ:
        /// Nếu số tiền tổng thu có phần lẻ (như 500đ), hệ thống tự động làm tròn lên sao cho đủ 3 chữ số 0 ở đuôi
        /// Math.Ceiling(amount / 1000m) * 1000m (ví dụ 500đ -> 1.000đ, 12.500đ -> 13.000đ, 10.000đ -> 10.000đ).
        /// </summary>
        public static decimal RoundUpToThousand(decimal amount)
        {
            if (amount <= 0) return 0;
            return Math.Ceiling(amount / 1000m) * 1000m;
        }

        public static bool DeductInventoryForOrder(VLXDContext db, int orderId)
        {
            var donHang = db.DonHangs.Include(o => o.ChiTietDonHangs).FirstOrDefault(o => o.MaDonHang == orderId);
            if (donHang == null) return false;

            // Strict Business Rule: ONLY deduct if not yet deducted
            if (donHang.DaTruKho) return false;

            DateTime today = DateTime.Today;

            foreach (var item in donHang.ChiTietDonHangs)
            {
                var sp = db.SanPhams.Find(item.MaSanPham);
                if (sp != null)
                {
                    int baseDeduct = item.SoLuong;
                    if (!string.IsNullOrEmpty(item.DonViTinh) && item.DonViTinh != sp.DonViTinh)
                    {
                        var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == sp.MaSanPham && q.TenDonViQuyDoi == item.DonViTinh && q.TrangThai);
                        if (qd != null && qd.HeSoQuyDoi > 0)
                        {
                            baseDeduct = (int)Math.Max(1, Math.Ceiling((decimal)item.SoLuong / qd.HeSoQuyDoi));
                        }
                    }

                    int tonTruoc = sp.SoLuongTon;
                    sp.SoLuongTon = Math.Max(0, sp.SoLuongTon - baseDeduct);

                    // Deduct variant stock if specified
                    if (item.MaBienThe.HasValue && item.MaBienThe.Value > 0)
                    {
                        var bt = db.BienTheSanPhams.Find(item.MaBienThe.Value);
                        if (bt != null)
                        {
                            bt.SoLuongTon = Math.Max(0, bt.SoLuongTon - item.SoLuong);
                        }
                    }

                    // Record daily inventory movement
                    try
                    {
                        var bd = db.BienDongTonKhos.FirstOrDefault(b => b.Ngay == today && b.MaSanPham == sp.MaSanPham && b.MaBienThe == item.MaBienThe);
                        if (bd == null)
                        {
                            bd = new BienDongTonKho
                            {
                                Ngay = today,
                                MaSanPham = sp.MaSanPham,
                                MaBienThe = item.MaBienThe,
                                TonDauNgay = tonTruoc,
                                NhapTrongNgay = 0,
                                XuatTrongNgay = baseDeduct,
                                BienDong = -baseDeduct,
                                TonCuoiNgay = sp.SoLuongTon,
                                GhiChu = $"Xuất bán đơn #{orderId}"
                            };
                            db.BienDongTonKhos.Add(bd);
                        }
                        else
                        {
                            bd.XuatTrongNgay += baseDeduct;
                            bd.BienDong = bd.NhapTrongNgay - bd.XuatTrongNgay;
                            bd.TonCuoiNgay = sp.SoLuongTon;
                        }
                    }
                    catch { }
                }
            }

            donHang.DaTruKho = true;
            db.SaveChanges();
            VLXD_PRO.Services.CacheService.InvalidateCatalogCaches();
            return true;
        }

        /// <summary>
        /// Restore inventory ONLY IF it was already deducted (DaTruKho == true).
        /// Used when canceling or processing return for a delivered order.
        /// </summary>
        public static bool RestoreInventoryForOrder(VLXDContext db, int orderId)
        {
            var donHang = db.DonHangs.Include(o => o.ChiTietDonHangs).FirstOrDefault(o => o.MaDonHang == orderId);
            if (donHang == null) return false;

            // Only restore if inventory was actually deducted previously!
            if (!donHang.DaTruKho) return false;

            DateTime today = DateTime.Today;

            foreach (var item in donHang.ChiTietDonHangs)
            {
                var sp = db.SanPhams.Find(item.MaSanPham);
                if (sp != null)
                {
                    int baseRestore = item.SoLuong;
                    if (!string.IsNullOrEmpty(item.DonViTinh) && item.DonViTinh != sp.DonViTinh)
                    {
                        var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == sp.MaSanPham && q.TenDonViQuyDoi == item.DonViTinh && q.TrangThai);
                        if (qd != null && qd.HeSoQuyDoi > 0)
                        {
                            baseRestore = (int)Math.Max(1, Math.Ceiling((decimal)item.SoLuong / qd.HeSoQuyDoi));
                        }
                    }

                    int tonTruoc = sp.SoLuongTon;
                    sp.SoLuongTon += baseRestore;

                    if (item.MaBienThe.HasValue && item.MaBienThe.Value > 0)
                    {
                        var bt = db.BienTheSanPhams.Find(item.MaBienThe.Value);
                        if (bt != null)
                        {
                            bt.SoLuongTon += item.SoLuong;
                        }
                    }

                    // Record daily inventory movement (restored/canceled)
                    try
                    {
                        var bd = db.BienDongTonKhos.FirstOrDefault(b => b.Ngay == today && b.MaSanPham == sp.MaSanPham && b.MaBienThe == item.MaBienThe);
                        if (bd == null)
                        {
                            bd = new BienDongTonKho
                            {
                                Ngay = today,
                                MaSanPham = sp.MaSanPham,
                                MaBienThe = item.MaBienThe,
                                TonDauNgay = tonTruoc,
                                NhapTrongNgay = baseRestore,
                                XuatTrongNgay = 0,
                                BienDong = baseRestore,
                                TonCuoiNgay = sp.SoLuongTon,
                                GhiChu = $"Hoàn tồn đơn hủy #{orderId}"
                            };
                            db.BienDongTonKhos.Add(bd);
                        }
                        else
                        {
                            bd.NhapTrongNgay += baseRestore;
                            bd.BienDong = bd.NhapTrongNgay - bd.XuatTrongNgay;
                            bd.TonCuoiNgay = sp.SoLuongTon;
                        }
                    }
                    catch { }
                }
            }

            donHang.DaTruKho = false;
            db.SaveChanges();
            VLXD_PRO.Services.CacheService.InvalidateCatalogCaches();
            return true;
        }
    }
}
