using System;
using System.ComponentModel.DataAnnotations;

namespace VLXD_PRO.Models
{
    public class BulkOrderViewModel
    {
        [Required]
        public int ProductId { get; set; }

        public string ProductName { get; set; }
        public string ProductImage { get; set; }
        public string CategoryName { get; set; }
        public int CurrentStock { get; set; }
        public string BaseUnit { get; set; }

        public int? ConversionId { get; set; }
        public string SelectedUnit { get; set; }
        public decimal UnitPrice { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng cần đặt.")]
        [Range(1, 1000000, ErrorMessage = "Số lượng đặt phải từ 1 trở lên.")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận hoặc đại diện công trình.")]
        [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
        public string CustomerName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ.")]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Số điện thoại phải gồm đúng 10 chữ số (chỉ bao gồm các số từ 0-9).")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Số điện thoại phải có độ dài đúng 10 chữ số.")]
        public string CustomerPhone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ công trình hoặc nơi giao nhận.")]
        [StringLength(255, ErrorMessage = "Địa chỉ không được vượt quá 255 ký tự.")]
        public string DeliveryAddress { get; set; }

        [StringLength(50)]
        public string DeliveryZone { get; set; } = "Nội thành";

        [StringLength(100)]
        public string ExpectedDeliveryDate { get; set; }

        [StringLength(500)]
        public string Notes { get; set; }

        public decimal EstimatedTotal { get; set; }
        public decimal EstimatedShippingFee { get; set; }
        public decimal EstimatedGrandTotal { get; set; }
    }
}
