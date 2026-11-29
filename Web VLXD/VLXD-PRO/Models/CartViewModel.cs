using System;
using System.Collections.Generic;
using System.Linq;

namespace VLXD_PRO.Models
{
    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public string CategoryName { get; set; }
        public string Image { get; set; }
        public int Stock { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int? ConversionId { get; set; }
        public decimal ConversionRatio { get; set; } = 1;
        public string BaseUnit { get; set; }

        // Product Variant support (Part 1)
        public int? VariantId { get; set; }
        public string VariantName { get; set; }

        // Promotions & Discounts support (Quantity & Value Discount)
        public decimal OriginalPrice { get; set; }
        public string PromotionNote { get; set; }
        public int? AppliedPromoId { get; set; }

        public decimal Subtotal => Quantity * UnitPrice;
        public decimal OriginalSubtotal => Quantity * (OriginalPrice > 0 ? OriginalPrice : UnitPrice);
        public decimal TotalSavings => Math.Max(0, OriginalSubtotal - Subtotal);
    }

    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        public decimal ItemsSubtotal => Items.Sum(i => i.Subtotal);
        public int TotalItems => Items.Sum(i => i.Quantity);
        public decimal TotalItemSavings => Items.Sum(i => i.TotalSavings);

        // Order-level promotion support (Định mức tổng tiền - Phần 6)
        public KhuyenMai AppliedOrderPromo { get; set; }
        public decimal OrderDiscountAmount { get; set; }
        public string OrderPromoMessage { get; set; }
        public string OrderPromoHint { get; set; }

        public decimal FinalTotalAmount => Math.Max(0, ItemsSubtotal - OrderDiscountAmount);
        public decimal TotalAmount => FinalTotalAmount;
        public decimal TotalSavings => TotalItemSavings + OrderDiscountAmount;
    }
}
