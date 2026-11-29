using System;
using System.Linq;

namespace VLXD_PRO.Models
{
    public class RetailValidationResult
    {
        public bool IsValid { get; set; }
        public string Message { get; set; }
        public int MinQuantity { get; set; }
        public string Unit { get; set; }
    }

    public static class RetailPolicyHelper
    {
        /// <summary>
        /// Validates retail order thresholds according to VLXD-PRO business rules:
        /// - Gạch: Mua lẻ từ 50 viên trở lên
        /// - Xi măng: Mua lẻ từ 1 kg trở lên (hoặc 1 bao)
        /// - Cát, Đá: Mua lẻ từ 0.5 khối (m³) trở lên
        /// - Sắt thép: Mua lẻ từ 1 cây hoặc 5 kg trở lên
        /// - Sơn & Chống thấm: Mua lẻ từ 1 lít / 1 lon / 1 thùng trở lên
        /// </summary>
        public static RetailValidationResult ValidateRetailItem(string categoryName, string productName, string unit, int quantity)
        {
            string cat = (categoryName ?? "").Trim().ToLower();
            string prod = (productName ?? "").Trim().ToLower();
            string u = (unit ?? "").Trim().ToLower();

            // 1. Gạch: Mua lẻ từ 50 viên trở lên
            if (cat.Contains("gạch") || prod.Contains("gạch") || u.Contains("viên"))
            {
                if (u.Contains("viên") && quantity < 50)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 50,
                        Unit = "Viên",
                        Message = "Quy định bán lẻ tại quầy: Gạch xây dựng mua lẻ tối thiểu từ 50 viên trở lên (khách tự chở hoặc giao)."
                    };
                }
            }

            // 2. Xi măng: Mua lẻ từ 1 kg trở lên (hoặc 1 bao)
            if (cat.Contains("xi măng") || prod.Contains("xi măng"))
            {
                if (u.Contains("kg") && quantity < 1)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 1,
                        Unit = "Kg",
                        Message = "Quy định bán lẻ: Xi măng mua lẻ tối thiểu từ 1 kg trở lên."
                    };
                }
                if (u.Contains("bao") && quantity < 1)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 1,
                        Unit = "Bao",
                        Message = "Quy định bán lẻ: Xi măng mua tối thiểu 1 bao."
                    };
                }
            }

            // 3. Sắt thép: từ 5 kg hoặc 1 cây/mét
            if (cat.Contains("thép") || prod.Contains("thép") || cat.Contains("sắt") || prod.Contains("sắt"))
            {
                if (u.Contains("kg") && quantity < 5)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 5,
                        Unit = "Kg",
                        Message = "Quy định bán lẻ: Sắt thép cuộn mua lẻ tối thiểu từ 5 kg trở lên."
                    };
                }
                if ((u.Contains("cây") || u.Contains("mét") || u.Contains("m")) && quantity < 1)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 1,
                        Unit = unit,
                        Message = "Quy định bán lẻ: Sắt thép cây mua tối thiểu 1 cây hoặc 1 mét cắt lẻ."
                    };
                }
            }

            // 4. Cát, Đá: tối thiểu 1 khối (m³)
            if (cat.Contains("cát") || prod.Contains("cát") || cat.Contains("đá") || prod.Contains("đá"))
            {
                if ((u.Contains("khối") || u.Contains("m3") || u.Contains("m³")) && quantity < 1)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 1,
                        Unit = "Khối (m³)",
                        Message = "Quy định bán lẻ: Cát/Đá xây dựng mua tối thiểu từ 1 khối (m³) trở lên."
                    };
                }
            }

            // 5. Sơn: tối thiểu 1 lít hoặc 1 lon/thùng
            if (cat.Contains("sơn") || prod.Contains("sơn"))
            {
                if (quantity < 1)
                {
                    return new RetailValidationResult
                    {
                        IsValid = false,
                        MinQuantity = 1,
                        Unit = unit,
                        Message = "Quy định bán lẻ: Sơn & Chống thấm mua tối thiểu từ 1 lít hoặc 1 thùng."
                    };
                }
            }

            return new RetailValidationResult
            {
                IsValid = true,
                MinQuantity = 1,
                Unit = unit,
                Message = ""
            };
        }

        public static int GetRecommendedMinimum(string categoryName, string productName, string unit)
        {
            var res = ValidateRetailItem(categoryName, productName, unit, 0);
            return res.MinQuantity > 0 ? res.MinQuantity : 1;
        }
    }
}
