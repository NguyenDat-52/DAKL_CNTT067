using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using VLXD_PRO.Services;

namespace VLXD_PRO.Models
{
    public class PromotionPricingResult
    {
        public decimal OriginalPrice { get; set; }
        public decimal FinalPrice { get; set; }
        public decimal DiscountAmount => Math.Max(0, OriginalPrice - FinalPrice);
        public KhuyenMai AppliedPromotion { get; set; }
        public bool IsDiscounted => FinalPrice < OriginalPrice;
        public string PromoMessage { get; set; }
    }

    public static class PromotionHelper
    {
        private static readonly object SweepLock = new object();
        private static DateTime _lastSweepUtc = DateTime.MinValue;

        public static bool IsOrderTotalPromotionType(string loaiKhuyenMai)
        {
            return loaiKhuyenMai == "Định mức tổng tiền"
                || loaiKhuyenMai == "ORDER_TOTAL"
                || loaiKhuyenMai == "Mua nhiều giảm giá";
        }

        public static bool IsCampaignActive(ChienDichKhuyenMai campaign, DateTime? atTime = null)
        {
            if (campaign == null) return false;
            var now = atTime ?? DateTime.Now;
            return campaign.TrangThai && campaign.NgayBatDau <= now && campaign.NgayKetThuc >= now;
        }

        public static bool IsPromotionActive(KhuyenMai km, DateTime? atTime = null)
        {
            if (km == null) return false;
            var now = atTime ?? DateTime.Now;
            if (!km.TrangThai || km.TuNgay > now || km.DenNgay < now)
                return false;

            if (km.ChienDich != null && !IsCampaignActive(km.ChienDich, now))
                return false;

            return true;
        }

        /// <summary>
        /// Tự động chuyển TrangThai = false cho các Chiến dịch đã hết hạn (NgayKetThuc < now)
        /// và các Khuyến mãi con đã hết hạn hoặc thuộc chiến dịch đã hết hạn.
        /// Nếu Chiến dịch bị Admin tạm tắt thủ công (chưa hết hạn), chỉ chặn hiệu lực thực tế khi tính giá,
        /// không ghi đè mất cấu hình TrangThai của các KM con.
        /// </summary>
        public static int AutoDeactivateExpiredPromotions(VLXDContext db, bool force = false)
        {
            if (db == null) return 0;

            if (!force)
            {
                var utcNow = DateTime.UtcNow;
                lock (SweepLock)
                {
                    if ((utcNow - _lastSweepUtc).TotalSeconds < 15)
                        return 0;
                    _lastSweepUtc = utcNow;
                }
            }

            var now = DateTime.Now;
            int updatedCount = 0;

            var expiredCampaigns = db.ChienDichKhuyenMais
                .Where(c => c.TrangThai && c.NgayKetThuc < now)
                .ToList();

            foreach (var camp in expiredCampaigns)
            {
                camp.TrangThai = false;
                updatedCount++;
            }

            var expiredPromotions = db.KhuyenMais
                .Include(k => k.ChienDich)
                .Where(k => k.TrangThai && (k.DenNgay < now || (k.ChienDich != null && k.ChienDich.NgayKetThuc < now)))
                .ToList();

            foreach (var km in expiredPromotions)
            {
                km.TrangThai = false;
                updatedCount++;
            }

            if (updatedCount > 0)
            {
                db.SaveChanges();
                CacheService.InvalidateCatalogCaches();
                lock (SweepLock)
                {
                    _lastSweepUtc = DateTime.UtcNow;
                }
            }
            else if (force)
            {
                lock (SweepLock)
                {
                    _lastSweepUtc = DateTime.UtcNow;
                }
            }

            return updatedCount;
        }

        /// <summary>
        /// Retrieves all currently valid and active promotions for a product using DB context.
        /// Excludes order-level threshold promotions (Định mức tổng tiền) to prevent banner clutter and false unit discounts.
        /// </summary>
        public static List<KhuyenMai> GetActivePromotions(VLXDContext db, int productId)
        {
            if (db == null || productId <= 0) return new List<KhuyenMai>();

            var now = DateTime.Now;
            return db.SanPham_KhuyenMais
                .Include(sk => sk.KhuyenMai.ChienDich)
                .Where(sk => sk.MaSanPham == productId
                          && sk.KhuyenMai != null
                          && sk.KhuyenMai.TrangThai
                          && sk.KhuyenMai.TuNgay <= now
                          && sk.KhuyenMai.DenNgay >= now
                          && (sk.KhuyenMai.ChienDich == null
                              || (sk.KhuyenMai.ChienDich.TrangThai
                                  && sk.KhuyenMai.ChienDich.NgayBatDau <= now
                                  && sk.KhuyenMai.ChienDich.NgayKetThuc >= now)))
                .Select(sk => sk.KhuyenMai)
                .Where(km => km.LoaiKhuyenMai != "Định mức tổng tiền" && km.LoaiKhuyenMai != "ORDER_TOTAL" && km.LoaiKhuyenMai != "Mua nhiều giảm giá")
                .ToList();
        }

        /// <summary>
        /// Retrieves all currently valid and active promotions for a product using in-memory model.
        /// Excludes order-level threshold promotions (Định mức tổng tiền).
        /// </summary>
        public static List<KhuyenMai> GetActivePromotions(SanPham product)
        {
            if (product == null || product.SanPham_KhuyenMais == null) return new List<KhuyenMai>();

            var now = DateTime.Now;
            return product.SanPham_KhuyenMais
                .Select(spkm => spkm.KhuyenMai)
                .Where(km => IsPromotionActive(km, now) && !IsOrderTotalPromotionType(km.LoaiKhuyenMai))
                .ToList();
        }

        /// <summary>
        /// Retrieves all currently valid order-level promotions (Định mức tổng tiền) ordered by minimum subtotal.
        /// </summary>
        public static List<KhuyenMai> GetActiveOrderTotalPromotions(VLXDContext db)
        {
            if (db == null) return new List<KhuyenMai>();
            var now = DateTime.Now;
            return db.KhuyenMais
                .Include(km => km.ChienDich)
                .Where(km => km.TrangThai
                          && km.TuNgay <= now
                          && km.DenNgay >= now
                          && (km.ChienDich == null
                              || (km.ChienDich.TrangThai
                                  && km.ChienDich.NgayBatDau <= now
                                  && km.ChienDich.NgayKetThuc >= now))
                          && (km.LoaiKhuyenMai == "Định mức tổng tiền" || km.LoaiKhuyenMai == "ORDER_TOTAL" || km.LoaiKhuyenMai == "Mua nhiều giảm giá"))
                .OrderBy(km => km.SoLuongToiThieu)
                .ToList();
        }

        /// <summary>
        /// Calculates the final unit price using DB context.
        /// </summary>
        public static PromotionPricingResult CalculateItemPrice(VLXDContext db, int productId, decimal baseOriginalPrice, int quantity)
        {
            var activePromos = (db != null) ? GetActivePromotions(db, productId) : new List<KhuyenMai>();
            return CalculateFromPromotions(activePromos, baseOriginalPrice, quantity);
        }

        /// <summary>
        /// Calculates the final unit price using loaded Product model.
        /// </summary>
        public static PromotionPricingResult CalculateItemPrice(SanPham product, decimal baseOriginalPrice, int quantity)
        {
            var activePromos = GetActivePromotions(product);
            return CalculateFromPromotions(activePromos, baseOriginalPrice, quantity);
        }

        private static PromotionPricingResult CalculateFromPromotions(List<KhuyenMai> activePromos, decimal baseOriginalPrice, int quantity)
        {
            var result = new PromotionPricingResult
            {
                OriginalPrice = baseOriginalPrice,
                FinalPrice = baseOriginalPrice,
                AppliedPromotion = null,
                PromoMessage = null
            };

            if (baseOriginalPrice <= 0 || activePromos == null || !activePromos.Any())
            {
                return result;
            }

            KhuyenMai bestPromo = null;
            decimal lowestPrice = baseOriginalPrice;

            foreach (var promo in activePromos)
            {
                // Check quantity requirement if it's a quantity discount
                bool isQuantityPromo = promo.IsQuantityDiscount || 
                    (!string.IsNullOrEmpty(promo.LoaiKhuyenMai) && promo.LoaiKhuyenMai.Equals("Mua theo số lượng", StringComparison.OrdinalIgnoreCase)) ||
                    promo.SoLuongToiThieu > 1;

                if (isQuantityPromo && quantity < promo.MinQuantity)
                {
                    // Customer has not met the threshold
                    continue;
                }

                decimal priceWithPromo = baseOriginalPrice;

                if (promo.PhanTramGiam > 0)
                {
                    priceWithPromo = baseOriginalPrice * (100 - promo.PhanTramGiam) / 100;
                }
                else if (promo.SoTienGiam > 0)
                {
                    priceWithPromo = Math.Max(0, baseOriginalPrice - promo.SoTienGiam);
                }

                if (priceWithPromo < lowestPrice)
                {
                    lowestPrice = priceWithPromo;
                    bestPromo = promo;
                }
            }

            if (bestPromo != null && lowestPrice < baseOriginalPrice)
            {
                result.FinalPrice = lowestPrice;
                result.AppliedPromotion = bestPromo;

                if (bestPromo.IsQuantityDiscount || bestPromo.SoLuongToiThieu > 1)
                {
                    result.PromoMessage = bestPromo.PhanTramGiam > 0
                        ? $"Ưu đãi mua từ {bestPromo.MinQuantity}: Giảm {bestPromo.PhanTramGiam}%"
                        : $"Ưu đãi mua từ {bestPromo.MinQuantity}: Giảm {bestPromo.SoTienGiam:N0} đ";
                }
                else
                {
                    result.PromoMessage = bestPromo.PhanTramGiam > 0
                        ? $"Khuyến mãi giảm {bestPromo.PhanTramGiam}%"
                        : $"Khuyến mãi giảm {bestPromo.SoTienGiam:N0} đ";
                }
            }

            return result;
        }
    }
}
