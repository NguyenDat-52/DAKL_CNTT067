using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers
{
    public class CheckoutController : Controller
    {
        private VLXDContext db = new VLXDContext();
        private const string CART_SESSION_KEY = "VLXD_CART";

        private List<CartItem> GetCartFromSession()
        {
            return (Session[CART_SESSION_KEY] as List<CartItem>) ?? new List<CartItem>();
        }

        // GET: Checkout
        public ActionResult Index()
        {
            var currentKh = TabSessionManager.GetCurrentKhachHang(HttpContext) ?? Session["KhachHang"] as KhachHang;
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? Session["TaiKhoan"] as TaiKhoan;
            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để thực hiện thanh toán.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
            }

            var cartItems = GetCartFromSession();
            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang rỗng. Vui lòng chọn sản phẩm trước khi thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            decimal subtotal = cartItems.Sum(i => i.Subtotal);
            decimal shippingFee = subtotal >= 10000000 ? 0 : 150000;

            var depositSettings = DepositSettingsService.GetSettings();
            ViewBag.DepositSettings = depositSettings;

            decimal estimatedTotal = subtotal + shippingFee;
            bool requiresDeposit = depositSettings.RequiresDeposit(estimatedTotal);

            var viewModel = new CheckoutViewModel
            {
                Cart = new CartViewModel { Items = cartItems },
                KhuVucGiaoHang = "Nội thành",
                PhiVanChuyen = shippingFee,
                PhuongThucThanhToan = requiresDeposit ? "Chuyển khoản (Đặt cọc)" : "Tiền mặt",
                BatBuocDatCoc = requiresDeposit,
                NguongDatCoc = depositSettings.MinOrderAmount,
                PhanTramDatCoc = depositSettings.DepositPercent,
                ChonDatCoc = requiresDeposit
            };

            // Tự động điền thông tin đã lưu mới nhất từ DB/hồ sơ (Khách hàng có thể chỉnh sửa tự do)
            var autofill = CustomerAutofillService.Resolve(db, HttpContext);
            if (autofill.HasSavedInfo)
            {
                viewModel.HoTen = autofill.HoTen;
                viewModel.SoDienThoai = autofill.SoDienThoai;
                viewModel.Email = autofill.Email;
                viewModel.DiaChi = autofill.DiaChi;
            }
            ViewBag.IsAutofilled = autofill.HasSavedInfo;

            ViewBag.PaymentConfig = db.CauHinhThanhToans.FirstOrDefault();
            return View(viewModel);
        }

        // POST: Checkout/ProcessOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ProcessOrder(CheckoutViewModel model)
        {
            var currentKh = TabSessionManager.GetCurrentKhachHang(HttpContext) ?? Session["KhachHang"] as KhachHang;
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? Session["TaiKhoan"] as TaiKhoan;
            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để thực hiện thanh toán.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
            }

            var depositSettings = DepositSettingsService.GetSettings();
            ViewBag.DepositSettings = depositSettings;
            ViewBag.PaymentConfig = db.CauHinhThanhToans.FirstOrDefault();
            var cartItems = GetCartFromSession();

            if (string.IsNullOrWhiteSpace(model.SoDienThoai) || !System.Text.RegularExpressions.Regex.IsMatch(model.SoDienThoai.Trim(), @"^[0-9]{10}$"))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại người nhận phải gồm đúng 10 chữ số (chỉ bao gồm số từ 0-9).");
            }

            if (!ModelState.IsValid)
            {
                model.Cart = new CartViewModel { Items = cartItems };
                model.BatBuocDatCoc = depositSettings.RequiresDeposit(model.TongThanhToan);
                model.NguongDatCoc = depositSettings.MinOrderAmount;
                model.PhanTramDatCoc = depositSettings.DepositPercent;
                return View("Index", model);
            }

            // 1. Empty Cart Protection
            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng rỗng! Không thể tạo đơn hàng.";
                return RedirectToAction("Index", "Cart");
            }

            model.Cart = new CartViewModel { Items = cartItems };

            // 2. Real-time Inventory Stock Validation before Order Creation
            foreach (var item in cartItems)
            {
                var sp = db.SanPhams.Find(item.ProductId);
                if (sp == null || !sp.TrangThai)
                {
                    ModelState.AddModelError("", $"Sản phẩm '{item.ProductName}' không còn tồn tại hoặc đã ngừng kinh doanh.");
                    return View("Index", model);
                }

                if (!sp.ChoPhepBanLe)
                {
                    ModelState.AddModelError("", $"Sản phẩm '{sp.TenSanPham}' chỉ bán sỉ / công trình lớn, không hỗ trợ đặt lẻ qua giỏ hàng.");
                    return View("Index", model);
                }

                if (sp.ApDungGioiHan)
                {
                    if (sp.SoLuongToiThieu.HasValue && item.Quantity < sp.SoLuongToiThieu.Value)
                    {
                        ModelState.AddModelError("", $"Sản phẩm '{sp.TenSanPham}' yêu cầu số lượng đặt mua tối thiểu là {sp.SoLuongToiThieu.Value} {sp.DonViTinh}.");
                        return View("Index", model);
                    }
                    if (sp.SoLuongToiDa.HasValue && item.Quantity > sp.SoLuongToiDa.Value)
                    {
                        ModelState.AddModelError("", $"Sản phẩm '{sp.TenSanPham}' giới hạn số lượng đặt mua tối đa là {sp.SoLuongToiDa.Value} {sp.DonViTinh}.");
                        return View("Index", model);
                    }
                }

                decimal requiredBaseUnits = (item.ConversionRatio > 0 && item.ConversionId.HasValue)
                    ? Math.Ceiling((decimal)item.Quantity / item.ConversionRatio)
                    : item.Quantity;

                if (requiredBaseUnits > sp.SoLuongTon)
                {
                    ModelState.AddModelError("", $"Sản phẩm '{sp.TenSanPham}' chỉ còn tồn kho {sp.SoLuongTon} {sp.DonViTinh} (bạn đặt {item.Quantity} {item.Unit}). Vui lòng điều chỉnh lại số lượng trong giỏ hàng.");
                    return View("Index", model);
                }
            }

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 3. Resolve Customer Account
                    int customerId = 1; // Default fallback guest customer
                    var khSession = TabSessionManager.GetCurrentKhachHang(HttpContext);
                    if (khSession != null)
                    {
                        customerId = khSession.MaKhachHang;
                    }
                    else
                    {
                        // Check if guest phone exists in KhachHang table
                        var existingKh = db.KhachHangs.FirstOrDefault(k => k.SoDienThoai == model.SoDienThoai);
                        if (existingKh != null)
                        {
                            customerId = existingKh.MaKhachHang;
                        }
                        else
                        {
                            var newKh = new KhachHang
                            {
                                HoTen = model.HoTen,
                                SoDienThoai = model.SoDienThoai,
                                Email = model.Email,
                                DiaChi = model.DiaChi,
                                MatKhau = PasswordHasher.HashPassword("123456"), // Default password for auto-created guest
                                NgayTao = DateTime.Now,
                                TrangThai = true
                            };
                            db.KhachHangs.Add(newKh);
                            db.SaveChanges();
                            customerId = newKh.MaKhachHang;
                        }
                    }

                    // 4. Calculate Shipping Fee & Grand Total
                    decimal subtotalAmount = cartItems.Sum(i => i.Subtotal);
                    string area = model.KhuVucGiaoHang ?? "Nội thành";
                    decimal shippingFee = 0;

                    string feeMode = model.QuyCachTinhPhi ?? (model.HinhThucNhanHang == "pickup" ? "TuCho" : "KhuVuc");
                    if (model.HinhThucNhanHang == "pickup")
                    {
                        shippingFee = 0;
                    }
                    else if (feeMode == "KhoangCach" && model.KhoangCachKm > 0)
                    {
                        shippingFee = LogisticsHelper.CalculateFlexibleShippingFee("KhoangCach", model.KhoangCachKm);
                    }
                    else
                    {
                        // Standard Zone Calculation
                        if (area.Equals("Nội thành", StringComparison.OrdinalIgnoreCase))
                        {
                            shippingFee = subtotalAmount >= 10000000 ? 0 : 150000;
                        }
                        else
                        {
                            shippingFee = subtotalAmount >= 15000000 ? 150000 : 350000;
                        }
                    }

                    // Order-level promotion discount (Định mức tổng tiền đơn hàng)
                    decimal orderDiscount = 0;
                    try
                    {
                        var orderPromos = PromotionHelper.GetActiveOrderTotalPromotions(db);
                        var matchedPromo = orderPromos.Where(p => subtotalAmount >= p.SoLuongToiThieu).OrderByDescending(p => p.SoLuongToiThieu).FirstOrDefault();
                        if (matchedPromo != null)
                        {
                            orderDiscount = matchedPromo.PhanTramGiam > 0 ? (subtotalAmount * matchedPromo.PhanTramGiam / 100m) : matchedPromo.SoTienGiam;
                        }
                    }
                    catch { }

                    decimal grandTotal = Math.Max(0, subtotalAmount - orderDiscount) + shippingFee;

                    // Deposit calculation & Validation via DepositSettings (JSON Config)
                    bool isDepositRequired = depositSettings.RequiresDeposit(grandTotal);
                    decimal depositAmount = grandTotal;
                    decimal remainingCod = 0;

                    if (isDepositRequired)
                    {
                        depositAmount = depositSettings.CalculateDepositAmount(grandTotal);
                        remainingCod = depositSettings.CalculateRemainingCod(grandTotal);

                        model.BatBuocDatCoc = true;
                        model.NguongDatCoc = depositSettings.MinOrderAmount;
                        model.PhanTramDatCoc = depositSettings.DepositPercent;
                        model.PhuongThucThanhToan = "Chuyển khoản (Đặt cọc)";

                        if (!model.DaXacNhanDatCoc)
                        {
                            transaction.Rollback();
                            model.Cart = new CartViewModel { Items = cartItems };
                            ModelState.AddModelError("DaXacNhanDatCoc", $"Đơn hàng của bạn có tổng giá trị {grandTotal:N0} đ (đạt ngưỡng quy định bắt buộc đặt cọc {depositSettings.DepositPercent}% = {depositAmount:N0} đ). Vui lòng xác nhận chuyển khoản cọc để tiếp tục.");
                            return View("Index", model);
                        }
                    }
                    else if (grandTotal >= 5000000 && model.ChonDatCoc)
                    {
                        depositAmount = Math.Round(grandTotal * 0.3m, 0);
                        remainingCod = Math.Max(0, grandTotal - depositAmount);
                    }
                    else
                    {
                        depositAmount = (model.PhuongThucThanhToan == "Chuyển khoản") ? grandTotal : 0;
                        remainingCod = (model.PhuongThucThanhToan == "Tiền mặt") ? grandTotal : 0;
                    }

                    // 5. Create DonHang (Record deposit & COD details)
                    string depositNote = null;
                    if (isDepositRequired)
                    {
                        depositNote = $"[ĐẶT CỌC BẮT BUỘC {depositSettings.DepositPercent}%]: Tiền cọc = {depositAmount:N0} đ (Khách đã xác nhận cọc). Số tiền COD còn lại thu khi giao hàng = {remainingCod:N0} đ.";
                    }
                    else if (grandTotal >= 5000000 && model.ChonDatCoc)
                    {
                        depositNote = $"[ĐẶT CỌC 30%]: Tiền cọc = {depositAmount:N0} đ. Số tiền COD còn lại thu khi giao hàng = {remainingCod:N0} đ.";
                    }

                    string finalOrderNote = model.GhiChu;
                    if (!string.IsNullOrEmpty(depositNote))
                    {
                        finalOrderNote = string.IsNullOrEmpty(model.GhiChu)
                            ? depositNote
                            : $"{depositNote} | Ghi chú thêm: {model.GhiChu}";
                    }
                    if (!string.IsNullOrEmpty(finalOrderNote) && finalOrderNote.Length > 500)
                    {
                        finalOrderNote = finalOrderNote.Substring(0, 500);
                    }

                    var donHang = new DonHang
                    {
                        MaKhachHang = customerId,
                        NgayDat = DateTime.Now,
                        NguoiNhan = model.HoTen,
                        SoDienThoaiNhan = model.SoDienThoai,
                        DiaChiGiao = model.DiaChi,
                        KhuVucGiaoHang = area,
                        PhiVanChuyen = shippingFee,
                        TongTien = grandTotal,
                        SoTienDatCoc = (isDepositRequired || (grandTotal >= 5000000 && model.ChonDatCoc)) ? depositAmount : ((model.PhuongThucThanhToan == "Chuyển khoản") ? grandTotal : 0),
                        DaThanhToan = 0,
                        DaTruKho = false, // STRICT RULE: Absolutely DO NOT deduct inventory at checkout!
                        TrangThai = "Chờ xác nhận",
                        HenGiaoNgayMai = model.HenGiaoNgayMai,
                        NgayHenGiao = model.HenGiaoNgayMai ? DateTime.Today.AddDays(1) : (DateTime?)null,
                        QuyCachTinhPhi = feeMode,
                        GhiChu = finalOrderNote
                    };

                    db.DonHangs.Add(donHang);
                    db.SaveChanges();

                    // 6. Create ChiTietDonHang (Including Variants)
                    foreach (var item in cartItems)
                    {
                        var ctdh = new ChiTietDonHang
                        {
                            MaDonHang = donHang.MaDonHang,
                            MaSanPham = item.ProductId,
                            MaBienThe = item.VariantId,
                            TenBienThe = item.VariantName,
                            SoLuong = item.Quantity,
                            DonGia = item.UnitPrice,
                            DonViTinh = !string.IsNullOrEmpty(item.Unit) ? item.Unit : (item.BaseUnit ?? "Bộ")
                        };
                        db.ChiTietDonHangs.Add(ctdh);
                    }

                    // 7. Create ThanhToan
                    string paymentMethod;
                    string paymentStatus;
                    decimal paymentAmount;

                    if (isDepositRequired)
                    {
                        paymentMethod = "Chuyển khoản (Đặt cọc)";
                        paymentStatus = "Chờ xác nhận tiền cọc";
                        paymentAmount = depositAmount;
                    }
                    else if (grandTotal >= 5000000 && model.ChonDatCoc)
                    {
                        paymentMethod = "Chuyển khoản (Đặt cọc 30%)";
                        paymentStatus = "Chờ xác nhận tiền cọc";
                        paymentAmount = depositAmount;
                    }
                    else
                    {
                        paymentMethod = model.PhuongThucThanhToan;
                        paymentStatus = (model.PhuongThucThanhToan == "Tiền mặt") ? "Chưa thanh toán" : "Chờ xác nhận chuyển khoản";
                        paymentAmount = grandTotal;
                    }

                    var thanhToan = new ThanhToan
                    {
                        MaDonHang = donHang.MaDonHang,
                        PhuongThuc = paymentMethod,
                        SoTien = paymentAmount,
                        NgayThanhToan = DateTime.Now,
                        TrangThai = paymentStatus
                    };
                    db.ThanhToans.Add(thanhToan);

                    // 8. Create GiaoHang in "Chờ xác nhận" (Chờ Cửa hàng duyệt đơn mới chuyển sang "Chờ nhận đơn" / Đơn treo)
                    string deliveryNote = $"Giao công trình ({area}). Phí vận chuyển: {(shippingFee > 0 ? shippingFee.ToString("N0") + " đ" : "Miễn phí")}.";
                    if (isDepositRequired || (grandTotal >= 5000000 && model.ChonDatCoc))
                    {
                        deliveryNote += $" [Số tiền COD cần thu khi giao hàng: {remainingCod:N0} đ].";
                    }
                    if (!string.IsNullOrEmpty(model.GhiChu))
                    {
                        deliveryNote += " " + model.GhiChu;
                    }
                    if (deliveryNote.Length > 500)
                    {
                        deliveryNote = deliveryNote.Substring(0, 500);
                    }

                    var giaoHang = new GiaoHang
                    {
                        MaDonHang = donHang.MaDonHang,
                        TrangThai = "Chờ xác nhận", // Customer placed order, waiting for Admin/Staff confirmation
                        GhiChu = deliveryNote
                    };
                    db.GiaoHangs.Add(giaoHang);

                    db.SaveChanges();
                    transaction.Commit();

                    // 9. Clear Session Cart
                    Session[CART_SESSION_KEY] = null;
                    Session["CartCount"] = 0;

                    return RedirectToAction("Success", new { id = donHang.MaDonHang });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Đã xảy ra lỗi khi tạo đơn hàng: " + ex.Message);
                    model.Cart = new CartViewModel { Items = cartItems };
                    return View("Index", model);
                }
            }
        }

        // GET: Checkout/Success/5
        public ActionResult Success(int id)
        {
            var donHang = db.DonHangs.Find(id);
            if (donHang == null)
            {
                return HttpNotFound();
            }

            ViewBag.PaymentConfig = db.CauHinhThanhToans.FirstOrDefault();
            ViewBag.DepositSettings = DepositSettingsService.GetSettings();
            return View(donHang);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
