using System;
using System.ComponentModel.DataAnnotations;

namespace VLXD_PRO.Models
{
    public class DepositSettings
    {
        [Display(Name = "Bật bắt buộc đặt cọc")]
        public bool IsEnabled { get; set; } = true;

        [Display(Name = "Ngưỡng đơn hàng tối thiểu (VNĐ)")]
        [Range(1, double.MaxValue, ErrorMessage = "Ngưỡng tiền tối thiểu phải lớn hơn 0 và không bắt đầu bằng số 0.")]
        public decimal MinOrderAmount { get; set; } = 5000000m;

        [Display(Name = "Tỷ lệ cọc (%)")]
        [Range(1, 100, ErrorMessage = "Tỷ lệ đặt cọc phải từ 1% đến 100%.")]
        public int DepositPercent { get; set; } = 30;

        [Display(Name = "Thời gian cập nhật")]
        public DateTime? UpdatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Người cập nhật")]
        public string UpdatedBy { get; set; } = "Admin";

        /// <summary>
        /// Kiểm tra đơn hàng có bắt buộc đặt cọc hay không theo ngưỡng cấu hình
        /// </summary>
        public bool RequiresDeposit(decimal orderTotal)
        {
            return IsEnabled && orderTotal >= MinOrderAmount && DepositPercent > 0;
        }

        /// <summary>
        /// Tính số tiền cọc bắt buộc (làm tròn lên hàng nghìn nếu cần)
        /// </summary>
        public decimal CalculateDepositAmount(decimal orderTotal)
        {
            if (!RequiresDeposit(orderTotal)) return 0;
            decimal raw = orderTotal * (DepositPercent / 100m);
            return Math.Round(raw, 0);
        }

        /// <summary>
        /// Tính số tiền còn lại cần thu khi nhận hàng (COD)
        /// </summary>
        public decimal CalculateRemainingCod(decimal orderTotal)
        {
            if (!RequiresDeposit(orderTotal)) return orderTotal;
            return Math.Max(0, orderTotal - CalculateDepositAmount(orderTotal));
        }
    }
}
