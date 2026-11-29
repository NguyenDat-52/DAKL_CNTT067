using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Controllers
{
    public class CartController : Controller
    {
        private VLXDContext db = new VLXDContext();
        private const string CART_SESSION_KEY = "VLXD_CART";

        private bool IsLoggedIn()
        {
            var tk = TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? Session["TaiKhoan"] as TaiKhoan;
            var kh = TabSessionManager.GetCurrentKhachHang(HttpContext) ?? Session["KhachHang"] as KhachHang;
            return tk != null || kh != null;
        }

        private List<CartItem> GetCartFromSession()
        {
            var cart = Session[CART_SESSION_KEY] as List<CartItem>;
            if (cart == null)
            {
                cart = new List<CartItem>();
                Session[CART_SESSION_KEY] = cart;
            }
            return cart;
        }

        private void SaveCartToSession(List<CartItem> cart)
        {
            Session[CART_SESSION_KEY] = cart;
            Session["CartCount"] = cart.Sum(i => i.Quantity);
        }

        // GET: Cart
        public ActionResult Index()
        {
            // PHẦN 1: Bắt buộc đăng nhập khi xem giỏ hàng
            if (!IsLoggedIn())
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để xem và quản lý giỏ hàng của bạn.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
            }

            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var cart = GetCartFromSession();

            // Re-evaluate active promotions and quantity discounts on cart view
            foreach (var item in cart)
            {
                var product = db.SanPhams.Find(item.ProductId);
                if (product != null)
                {
                    decimal basePrice = item.OriginalPrice > 0 ? item.OriginalPrice : item.UnitPrice;
                    var promoResult = PromotionHelper.CalculateItemPrice(db, item.ProductId, basePrice, item.Quantity);
                    item.OriginalPrice = basePrice;
                    item.UnitPrice = promoResult.FinalPrice;
                    item.PromotionNote = promoResult.PromoMessage;
                    item.AppliedPromoId = promoResult.AppliedPromotion?.MaKhuyenMai;
                }
            }
            SaveCartToSession(cart);

            var viewModel = new CartViewModel
            {
                Items = cart
            };

            // Order-level promotion calculation (Định mức tổng tiền - Phần 6)
            decimal subtotal = viewModel.ItemsSubtotal;
            if (subtotal > 0)
            {
                var orderPromos = PromotionHelper.GetActiveOrderTotalPromotions(db);
                if (orderPromos.Any())
                {
                    // Find matching promos where subtotal >= SoLuongToiThieu
                    var matchingPromo = orderPromos
                        .Where(p => subtotal >= p.SoLuongToiThieu)
                        .OrderByDescending(p => p.SoLuongToiThieu)
                        .FirstOrDefault();

                    if (matchingPromo != null)
                    {
                        decimal discount = matchingPromo.PhanTramGiam > 0 
                            ? (subtotal * matchingPromo.PhanTramGiam / 100m) 
                            : matchingPromo.SoTienGiam;
                        viewModel.AppliedOrderPromo = matchingPromo;
                        viewModel.OrderDiscountAmount = discount;
                        viewModel.OrderPromoMessage = matchingPromo.PhanTramGiam > 0
                            ? $"Đơn hàng đạt từ {matchingPromo.SoLuongToiThieu:N0} đ: Giảm {matchingPromo.PhanTramGiam}% (-{discount:N0} đ)"
                            : $"Đơn hàng đạt từ {matchingPromo.SoLuongToiThieu:N0} đ: Giảm ngay {matchingPromo.SoTienGiam:N0} đ";
                    }

                    // Also check for next tier encouragement hint
                    var nextTierPromo = orderPromos
                        .Where(p => subtotal < p.SoLuongToiThieu)
                        .OrderBy(p => p.SoLuongToiThieu)
                        .FirstOrDefault();

                    if (nextTierPromo != null)
                    {
                        decimal missingAmount = nextTierPromo.SoLuongToiThieu - subtotal;
                        string discountOffer = nextTierPromo.PhanTramGiam > 0 
                            ? $"{nextTierPromo.PhanTramGiam}%" 
                            : $"{nextTierPromo.SoTienGiam:N0} đ";
                        viewModel.OrderPromoHint = $"Đơn hàng của bạn hiện tại là {subtotal:N0} đ. Mua thêm {missingAmount:N0} đ để được giảm ngay {discountOffer} trên tổng đơn hàng!";
                    }
                }
            }
            return View(viewModel);
        }

        // POST: Cart/AddToCart
        [HttpPost]
        public ActionResult AddToCart(int? productId = null, int? id = null, int quantity = 1, string actionType = "add", int? conversionId = null, string unit = null, int? variantId = null, string variantName = null)
        {
            int targetId = productId ?? id ?? 0;

            // PHẦN 1: Bắt buộc đăng nhập trước khi thêm vào giỏ hàng hoặc mua ngay
            if (!IsLoggedIn())
            {
                string returnUrl = Request.UrlReferrer != null ? Request.UrlReferrer.PathAndQuery : null;
                if (string.IsNullOrEmpty(returnUrl))
                {
                    returnUrl = targetId > 0 ? Url.Action("Detail", "Product", new { id = targetId }) : Url.Action("Index", "Home");
                }
                string loginUrl = Url.Action("Login", "Account", new { returnUrl = returnUrl });

                if (Request.IsAjaxRequest())
                {
                    return Json(new
                    {
                        success = false,
                        requireLogin = true,
                        redirectUrl = loginUrl,
                        message = "Vui lòng đăng nhập để tiếp tục mua hàng."
                    });
                }

                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tiếp tục mua hàng.";
                return Redirect(loginUrl);
            }

            if (targetId <= 0)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "Mã sản phẩm không hợp lệ." });
                }
                TempData["ErrorMessage"] = "Mã sản phẩm không hợp lệ.";
                return RedirectToAction("Index", "Product");
            }

            var product = db.SanPhams.Find(targetId);
            if (product == null || !product.TrangThai)
            {
                string msg = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = msg });
                }
                TempData["ErrorMessage"] = msg;
                return RedirectToAction("Index", "Product");
            }

            var now = DateTime.Now;

            // Calculate active base price
            var activePriceObj = product.GiaBans
                .Where(g => g.TrangThai && g.TuNgay <= now && (g.DenNgay == null || g.DenNgay >= now))
                .OrderByDescending(g => g.TuNgay)
                .FirstOrDefault();

            decimal originalPrice = activePriceObj != null ? activePriceObj.Gia : 0;

            // Check if variant is chosen (Part 1)
            int itemStock = product.SoLuongTon;
            if (variantId.HasValue && variantId.Value > 0)
            {
                var bt = db.BienTheSanPhams.FirstOrDefault(v => v.MaBienThe == variantId.Value && v.MaSanPham == targetId && v.TrangThai);
                if (bt != null)
                {
                    originalPrice = bt.GiaBan;
                    variantName = bt.TenBienThe;
                    itemStock = bt.SoLuongTon;
                }
            }

            // Check if retail unit conversion is selected
            decimal conversionRatio = 1;
            string selectedUnit = product.DonViTinh;

            if (conversionId.HasValue && conversionId.Value > 0)
            {
                var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaQuyDoi == conversionId.Value && q.MaSanPham == targetId && q.TrangThai);
                if (qd != null)
                {
                    selectedUnit = qd.TenDonViQuyDoi;
                    originalPrice = qd.GiaBanQuyDoi;
                    conversionRatio = qd.HeSoQuyDoi > 0 ? qd.HeSoQuyDoi : 1;
                }
            }
            else if (!string.IsNullOrEmpty(unit) && unit != product.DonViTinh)
            {
                var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == targetId && q.TenDonViQuyDoi == unit && q.TrangThai);
                if (qd != null)
                {
                    conversionId = qd.MaQuyDoi;
                    selectedUnit = qd.TenDonViQuyDoi;
                    originalPrice = qd.GiaBanQuyDoi;
                    conversionRatio = qd.HeSoQuyDoi > 0 ? qd.HeSoQuyDoi : 1;
                }
            }

            // Auto-adjust default quantity 1 to minimum required purchase unit if adding for the first time
            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var cart = GetCartFromSession();
            var existingItem = cart.FirstOrDefault(i => i.ProductId == targetId && i.VariantId == variantId && i.Unit == selectedUnit);
            int currentQtyInCart = existingItem != null ? existingItem.Quantity : 0;

            if (currentQtyInCart == 0 && quantity == 1)
            {
                if (product.ApDungGioiHan && product.SoLuongToiThieu.HasValue && product.SoLuongToiThieu.Value > 1)
                {
                    quantity = product.SoLuongToiThieu.Value;
                }
                int recommendedMin = RetailPolicyHelper.GetRecommendedMinimum(product.DanhMuc?.TenDanhMuc, product.TenSanPham, selectedUnit);
                if (recommendedMin > quantity)
                {
                    quantity = recommendedMin;
                }
            }

            int newTotalQty = currentQtyInCart + quantity;

            // Validate wholesale only and custom quantity limits
            if (!product.ChoPhepBanLe)
            {
                string msg = $"Sản phẩm '{product.TenSanPham}' hiện chỉ áp dụng cho đơn hàng sỉ / công trình lớn. Quý khách vui lòng liên hệ hotline hoặc gửi yêu cầu báo giá sỉ.";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = msg, isWholesaleOnly = true });
                }
                TempData["ErrorMessage"] = msg;
                return RedirectToAction("Detail", "Product", new { id = targetId });
            }

            if (product.ApDungGioiHan)
            {
                if (product.SoLuongToiThieu.HasValue && newTotalQty < product.SoLuongToiThieu.Value)
                {
                    string minMsg = $"Sản phẩm '{product.TenSanPham}' yêu cầu số lượng đặt mua tối thiểu là {product.SoLuongToiThieu.Value} {product.DonViTinh}.";
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = minMsg, minQuantity = product.SoLuongToiThieu.Value });
                    }
                    TempData["ErrorMessage"] = minMsg;
                    return RedirectToAction("Detail", "Product", new { id = targetId });
                }
                if (product.SoLuongToiDa.HasValue && newTotalQty > product.SoLuongToiDa.Value)
                {
                    string maxMsg = $"Sản phẩm '{product.TenSanPham}' giới hạn số lượng đặt mua tối đa là {product.SoLuongToiDa.Value} {product.DonViTinh} trên mỗi đơn hàng.";
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = maxMsg, maxQuantity = product.SoLuongToiDa.Value });
                    }
                    TempData["ErrorMessage"] = maxMsg;
                    return RedirectToAction("Detail", "Product", new { id = targetId });
                }
            }

            // Validate retail threshold policy (Part 4)
            var retailCheck = RetailPolicyHelper.ValidateRetailItem(product.DanhMuc?.TenDanhMuc, product.TenSanPham, selectedUnit, quantity);
            if (!retailCheck.IsValid)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = retailCheck.Message, minQuantity = retailCheck.MinQuantity });
                }
                TempData["ErrorMessage"] = retailCheck.Message;
                return RedirectToAction("Detail", "Product", new { id = targetId });
            }

            // Calculate active promotion & discount based on new total quantity!
            var promoResult = PromotionHelper.CalculateItemPrice(db, targetId, originalPrice, newTotalQty);
            decimal promoPrice = promoResult.FinalPrice;
            string promoNote = promoResult.PromoMessage;
            int? promoId = promoResult.AppliedPromotion?.MaKhuyenMai;

            // Stock Check based on base units / variant stock
            decimal currentRequiredBase = (conversionRatio > 0 && conversionId.HasValue) ? Math.Ceiling((decimal)newTotalQty / conversionRatio) : newTotalQty;
            if (currentRequiredBase > itemStock)
            {
                string variantDesc = !string.IsNullOrEmpty(variantName) ? $" (Quy cách: {variantName})" : "";
                string stockMsg = $"Số lượng đặt ({newTotalQty} {selectedUnit}) vượt quá số lượng tồn kho khả dụng ({itemStock} {selectedUnit}){variantDesc}.";
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = stockMsg });
                }
                TempData["ErrorMessage"] = stockMsg;
                return RedirectToAction("Detail", "Product", new { id = targetId });
            }

            if (existingItem != null)
            {
                existingItem.Quantity = newTotalQty;
                existingItem.OriginalPrice = originalPrice;
                existingItem.UnitPrice = promoPrice;
                existingItem.PromotionNote = promoNote;
                existingItem.AppliedPromoId = promoId;
                existingItem.Stock = itemStock;
                existingItem.VariantId = variantId;
                existingItem.VariantName = variantName;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.MaSanPham,
                    ProductName = product.TenSanPham,
                    Unit = selectedUnit,
                    BaseUnit = product.DonViTinh,
                    ConversionId = conversionId,
                    ConversionRatio = conversionRatio,
                    VariantId = variantId,
                    VariantName = variantName,
                    CategoryName = product.DanhMuc != null ? product.DanhMuc.TenDanhMuc : "",
                    Image = product.HinhAnh,
                    Stock = itemStock,
                    OriginalPrice = originalPrice,
                    UnitPrice = promoPrice,
                    PromotionNote = promoNote,
                    AppliedPromoId = promoId,
                    Quantity = quantity
                });
            }

            SaveCartToSession(cart);
            int totalCartCount = cart.Sum(i => i.Quantity);
            string successMsg = $"Đã thêm {quantity} {selectedUnit} {product.TenSanPham} vào giỏ hàng!" + 
                (!string.IsNullOrEmpty(promoNote) ? $" ({promoNote})" : "");

            if (Request.IsAjaxRequest())
            {
                return Json(new
                {
                    success = true,
                    cartCount = totalCartCount,
                    message = successMsg,
                    unitPrice = promoPrice,
                    promoNote = promoNote
                });
            }

            TempData["SuccessMessage"] = successMsg;

            if (actionType == "buyNow")
            {
                return RedirectToAction("Index", "Checkout");
            }

            return RedirectToAction("Index");
        }

        // POST: Cart/UpdateQuantity
        [HttpPost]
        public ActionResult UpdateQuantity(int productId, int quantity, string unit = null, int? variantId = null)
        {
            if (!IsLoggedIn())
            {
                string loginUrl = Url.Action("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, requireLogin = true, redirectUrl = loginUrl, message = "Vui lòng đăng nhập để tiếp tục." });
                }
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tiếp tục.";
                return Redirect(loginUrl);
            }

            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var cart = GetCartFromSession();
            var item = cart.FirstOrDefault(i => i.ProductId == productId &&
                (string.IsNullOrEmpty(unit) || i.Unit == unit) &&
                (!variantId.HasValue || i.VariantId == variantId));

            decimal itemSubtotal = 0;
            string warnMsg = null;
            string promoMsg = null;

            if (item != null)
            {
                var product = db.SanPhams.Find(productId);
                int maxStock = product != null ? product.SoLuongTon : item.Stock;

                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    if (product != null && product.ApDungGioiHan)
                    {
                        if (product.SoLuongToiThieu.HasValue && quantity < product.SoLuongToiThieu.Value)
                        {
                            string minMsg = $"Sản phẩm '{product.TenSanPham}' yêu cầu số lượng đặt mua tối thiểu là {product.SoLuongToiThieu.Value} {product.DonViTinh}.";
                            if (Request.IsAjaxRequest())
                            {
                                return Json(new { success = false, message = minMsg, minQuantity = product.SoLuongToiThieu.Value, currentQuantity = item.Quantity });
                            }
                            TempData["ErrorMessage"] = minMsg;
                            return RedirectToAction("Index");
                        }
                        if (product.SoLuongToiDa.HasValue && quantity > product.SoLuongToiDa.Value)
                        {
                            string maxMsg = $"Sản phẩm '{product.TenSanPham}' giới hạn số lượng đặt mua tối đa là {product.SoLuongToiDa.Value} {product.DonViTinh}.";
                            if (Request.IsAjaxRequest())
                            {
                                return Json(new { success = false, message = maxMsg, maxQuantity = product.SoLuongToiDa.Value, currentQuantity = item.Quantity });
                            }
                            TempData["ErrorMessage"] = maxMsg;
                            return RedirectToAction("Index");
                        }
                    }

                    var retailCheck = RetailPolicyHelper.ValidateRetailItem(item.CategoryName, item.ProductName, item.Unit, quantity);
                    if (!retailCheck.IsValid)
                    {
                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = false, message = retailCheck.Message, minQuantity = retailCheck.MinQuantity, currentQuantity = item.Quantity });
                        }
                        TempData["ErrorMessage"] = retailCheck.Message;
                        return RedirectToAction("Index");
                    }

                    if (quantity > maxStock)
                    {
                        warnMsg = $"Số lượng {quantity} vượt tồn kho hiện hữu ({maxStock}).";
                    }

                    item.Quantity = quantity;

                    // Automatically recalculate promotion discount based on new quantity!
                    if (product != null)
                    {
                        decimal basePrice = item.OriginalPrice > 0 ? item.OriginalPrice : item.UnitPrice;
                        var promoResult = PromotionHelper.CalculateItemPrice(db, item.ProductId, basePrice, quantity);

                        item.OriginalPrice = basePrice;
                        item.UnitPrice = promoResult.FinalPrice;
                        item.PromotionNote = promoResult.PromoMessage;
                        item.AppliedPromoId = promoResult.AppliedPromotion?.MaKhuyenMai;

                        if (promoResult.IsDiscounted && promoResult.AppliedPromotion != null &&
                            (promoResult.AppliedPromotion.IsQuantityDiscount || promoResult.AppliedPromotion.SoLuongToiThieu > 1))
                        {
                            promoMsg = $"Đã tự động áp dụng: {promoResult.PromoMessage}!";
                        }
                    }
                }

                itemSubtotal = item != null ? item.Subtotal : 0;
                SaveCartToSession(cart);
            }

            int totalCartCount = cart.Sum(i => i.Quantity);
            decimal grandTotal = cart.Sum(i => i.Subtotal);

            if (Request.IsAjaxRequest())
            {
                return Json(new
                {
                    success = true,
                    cartCount = totalCartCount,
                    itemSubtotal = itemSubtotal,
                    itemPrice = item != null ? item.UnitPrice : 0,
                    promoNote = item?.PromotionNote,
                    cartTotal = grandTotal,
                    message = warnMsg ?? promoMsg
                });
            }

            return RedirectToAction("Index");
        }

        // GET/POST: Cart/Remove
        public ActionResult Remove(int id, string unit = null)
        {
            if (!IsLoggedIn())
            {
                string loginUrl = Url.Action("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, requireLogin = true, redirectUrl = loginUrl, message = "Vui lòng đăng nhập để tiếp tục." });
                }
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tiếp tục.";
                return Redirect(loginUrl);
            }

            var cart = GetCartFromSession();
            var item = !string.IsNullOrEmpty(unit)
                ? cart.FirstOrDefault(i => i.ProductId == id && i.Unit == unit)
                : cart.FirstOrDefault(i => i.ProductId == id);

            if (item != null)
            {
                cart.Remove(item);
                SaveCartToSession(cart);
                TempData["InfoMessage"] = $"Đã xóa {item.ProductName} ({item.Unit}) khỏi giỏ hàng.";
            }

            if (Request.IsAjaxRequest())
            {
                int totalCartCount = cart.Sum(i => i.Quantity);
                decimal grandTotal = cart.Sum(i => i.Subtotal);
                return Json(new { success = true, cartCount = totalCartCount, cartTotal = grandTotal });
            }

            return RedirectToAction("Index");
        }

        // POST: Cart/Clear
        [HttpPost]
        public ActionResult Clear()
        {
            if (!IsLoggedIn())
            {
                string loginUrl = Url.Action("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, requireLogin = true, redirectUrl = loginUrl, message = "Vui lòng đăng nhập để tiếp tục." });
                }
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tiếp tục.";
                return Redirect(loginUrl);
            }

            var cart = GetCartFromSession();
            cart.Clear();
            SaveCartToSession(cart);
            TempData["SuccessMessage"] = "Đã làm rỗng giỏ hàng.";

            if (Request.IsAjaxRequest())
            {
                return Json(new { success = true, cartCount = 0, cartTotal = 0 });
            }

            return RedirectToAction("Index");
        }

        // GET: Cart/GetCartCount (JSON API for Cart Badge - OutputCache disabled to prevent stale back-button cache)
        [HttpGet]
        [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
        public JsonResult GetCartCount()
        {
            var cart = GetCartFromSession();
            int count = cart != null ? cart.Sum(i => i.Quantity) : 0;
            return Json(new { count = count, cartCount = count }, JsonRequestBehavior.AllowGet);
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
