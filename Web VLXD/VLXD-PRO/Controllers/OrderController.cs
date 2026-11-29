using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers
{
    public class OrderController : Controller
    {
        private VLXDContext db = new VLXDContext();

        private KhachHang GetCurrentKhachHang()
        {
            return TabSessionManager.GetCurrentKhachHang(HttpContext) ?? Session["KhachHang"] as KhachHang;
        }

        private TaiKhoan GetCurrentTaiKhoan()
        {
            return TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? Session["TaiKhoan"] as TaiKhoan;
        }

        private bool IsStaffOrAdmin(TaiKhoan tk)
        {
            if (tk == null) return false;
            return RoleConstants.IsAdmin(tk.VaiTro) || RoleConstants.IsSales(tk.VaiTro) || RoleConstants.IsShipper(tk.VaiTro);
        }

        // GET: Order (Lookup / List)
        public ActionResult Index(string searchKeyword)
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();

            // PHẦN 3: Bắt buộc đăng nhập khi tra cứu đơn hàng
            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tra cứu lịch sử đơn hàng của bạn.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Tracking", "Order") });
            }

            var viewModel = new OrderLookupViewModel
            {
                SearchKeyword = searchKeyword
            };

            var query = db.DonHangs.AsQueryable();

            // PHẦN 4: Phân tách tuyệt đối lịch sử mua hàng theo tài khoản
            int customerId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang ?? 0;
            bool isStaff = IsStaffOrAdmin(currentTk);

            if (!isStaff)
            {
                // Khách hàng thông thường: BẮT BUỘC chỉ xem đơn hàng của chính tài khoản mình
                if (customerId > 0)
                {
                    query = query.Where(o => o.MaKhachHang == customerId);
                }
                else
                {
                    query = query.Where(o => false);
                }
            }

            // Xử lý tìm kiếm trong phạm vi cho phép
            if (!string.IsNullOrWhiteSpace(searchKeyword))
            {
                viewModel.HasSearched = true;
                string keyword = searchKeyword.Trim();

                if (int.TryParse(keyword, out int orderId))
                {
                    query = query.Where(o => o.MaDonHang == orderId);
                }
                else
                {
                    query = query.Where(o => o.SoDienThoaiNhan.Contains(keyword) || o.NguoiNhan.Contains(keyword));
                }
            }
            else
            {
                // Khách hàng đã đăng nhập: Tự động hiển thị danh sách đơn hàng của chính mình
                viewModel.HasSearched = true;
            }

            var orders = query.OrderByDescending(o => o.NgayDat).ToList();

            foreach (var o in orders)
            {
                var tt = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == o.MaDonHang);
                var gh = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == o.MaDonHang);
                int itemCount = db.ChiTietDonHangs.Where(c => c.MaDonHang == o.MaDonHang).Sum(c => (int?)c.SoLuong) ?? 0;

                viewModel.Orders.Add(new OrderListItemViewModel
                {
                    MaDonHang = o.MaDonHang,
                    NgayDat = o.NgayDat,
                    NguoiNhan = o.NguoiNhan,
                    SoDienThoaiNhan = o.SoDienThoaiNhan,
                    DiaChiGiao = o.DiaChiGiao,
                    TongTien = o.TongTien,
                    TrangThai = o.TrangThai,
                    SoLuongSanPham = itemCount,
                    PhuongThucThanhToan = tt?.PhuongThuc ?? "Chưa rõ",
                    TrangThaiThanhToan = tt?.TrangThai ?? "Chưa thanh toán",
                    TrangThaiGiaoHang = gh?.TrangThai ?? "Chưa giao"
                });
            }

            return View(viewModel);
        }

        // GET: Order/History (Customer history)
        public ActionResult History()
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();
            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tra cứu lịch sử đơn hàng của bạn.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("History", "Order") });
            }

            return RedirectToAction("Index");
        }

        // GET: Order/Tracking/5 or Order/Tracking?orderId=5
        public ActionResult Tracking(int? id, int? orderId)
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();

            int targetId = id ?? orderId ?? 0;

            // PHẦN 3: Bắt buộc đăng nhập khi tra cứu đơn hàng
            if (currentKh == null && currentTk == null)
            {
                string returnUrl = targetId > 0 
                    ? Url.Action("Tracking", "Order", new { id = targetId }) 
                    : Url.Action("Tracking", "Order");
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để tra cứu lịch sử đơn hàng của bạn.";
                return RedirectToAction("Login", "Account", new { returnUrl = returnUrl });
            }

            if (targetId <= 0)
            {
                return RedirectToAction("Index");
            }

            var donHang = db.DonHangs
                .Include(o => o.ChiTietDonHangs.Select(c => c.SanPham))
                .FirstOrDefault(o => o.MaDonHang == targetId);

            if (donHang == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng #" + targetId + " trong hệ thống.";
                return RedirectToAction("Index");
            }

            // PHẦN 4: Phân tách tuyệt đối & kiểm tra quyền sở hữu đơn hàng (IDOR Protection)
            int customerId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang ?? 0;
            bool isStaff = IsStaffOrAdmin(currentTk);

            if (!isStaff)
            {
                if (customerId <= 0 || donHang.MaKhachHang != customerId)
                {
                    TempData["ErrorMessage"] = "Bạn không có quyền xem đơn hàng này.";
                    return RedirectToAction("Index");
                }
            }

            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == targetId);
            var giaoHang = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == targetId);

            var viewModel = new OrderTrackingViewModel
            {
                DonHang = donHang,
                ChiTietDonHangs = donHang.ChiTietDonHangs.ToList(),
                ThanhToan = thanhToan,
                GiaoHang = giaoHang,
                TimelineSteps = BuildTimelineSteps(donHang.TrangThai, donHang.NgayDat, giaoHang)
            };

            return View(viewModel);
        }

        // GET: Order/Detail/5 (Alias for Tracking)
        public ActionResult Detail(int? id)
        {
            return Tracking(id, null);
        }

        // GET: Order/GetDetailJson/5 (For AJAX Modal)
        public ActionResult GetDetailJson(int id)
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();

            if (currentKh == null && currentTk == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập để xem thông tin đơn hàng." }, JsonRequestBehavior.AllowGet);
            }

            var donHang = db.DonHangs.Find(id);
            if (donHang == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng" }, JsonRequestBehavior.AllowGet);
            }

            int customerId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang ?? 0;
            bool isStaff = IsStaffOrAdmin(currentTk);

            if (!isStaff && (customerId <= 0 || donHang.MaKhachHang != customerId))
            {
                return Json(new { success = false, message = "Bạn không có quyền xem đơn hàng này." }, JsonRequestBehavior.AllowGet);
            }

            var details = db.ChiTietDonHangs
                .Where(c => c.MaDonHang == id)
                .Select(c => new
                {
                    TenSanPham = c.SanPham.TenSanPham,
                    DonViTinh = c.SanPham.DonViTinh,
                    HinhAnh = c.SanPham.HinhAnh,
                    SoLuong = c.SoLuong,
                    DonGia = c.DonGia,
                    ThanhTien = c.SoLuong * c.DonGia
                })
                .ToList();

            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
            var giaoHang = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == id);

            return Json(new
            {
                success = true,
                maDonHang = donHang.MaDonHang,
                ngayDat = donHang.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                nguoiNhan = donHang.NguoiNhan,
                soDienThoai = donHang.SoDienThoaiNhan,
                diaChi = donHang.DiaChiGiao,
                tongTien = donHang.TongTien,
                trangThai = donHang.TrangThai,
                ghiChu = donHang.GhiChu,
                phuongThucThanhToan = thanhToan?.PhuongThuc ?? "Tiền mặt",
                trangThaiThanhToan = thanhToan?.TrangThai ?? "Chưa thanh toán",
                trangThaiGiaoHang = giaoHang?.TrangThai ?? "Chờ giao",
                items = details
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: Order/BulkOrder?productId=1&conversionId=...&quantity=...&unit=...
        [HttpGet]
        public ActionResult BulkOrder(int productId, int? conversionId = null, int? quantity = null, string unit = null)
        {
            var product = db.SanPhams.Find(productId);
            if (product == null || !product.TrangThai)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.";
                return RedirectToAction("Index", "Product");
            }

            var now = DateTime.Now;
            var activePriceObj = product.GiaBans
                .Where(g => g.TrangThai && g.TuNgay <= now && (g.DenNgay == null || g.DenNgay >= now))
                .OrderByDescending(g => g.TuNgay)
                .FirstOrDefault();

            decimal basePrice = activePriceObj != null ? activePriceObj.Gia : (product.GiaBans.OrderByDescending(g => g.TuNgay).FirstOrDefault()?.Gia ?? 0);
            decimal unitPrice = basePrice;
            string selectedUnit = product.DonViTinh;

            if (conversionId.HasValue && conversionId.Value > 0)
            {
                var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaQuyDoi == conversionId.Value && q.MaSanPham == productId && q.TrangThai);
                if (qd != null)
                {
                    selectedUnit = qd.TenDonViQuyDoi;
                    unitPrice = qd.GiaBanQuyDoi;
                }
            }
            else if (!string.IsNullOrWhiteSpace(unit))
            {
                var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == productId && q.TenDonViQuyDoi == unit && q.TrangThai);
                if (qd != null)
                {
                    conversionId = qd.MaQuyDoi;
                    selectedUnit = qd.TenDonViQuyDoi;
                    unitPrice = qd.GiaBanQuyDoi;
                }
                else
                {
                    selectedUnit = unit.Trim();
                }
            }

            var availableUnits = new List<string> { product.DonViTinh };
            var qdList = db.QuyDoiDonVis.Where(q => q.MaSanPham == productId && q.TrangThai).ToList();
            foreach (var q in qdList)
            {
                if (!availableUnits.Contains(q.TenDonViQuyDoi))
                {
                    availableUnits.Add(q.TenDonViQuyDoi);
                }
            }
            ViewBag.AvailableUnits = availableUnits;
            ViewBag.UnitConversions = qdList;

            int reqQty = quantity.HasValue && quantity.Value > 0 ? quantity.Value : Math.Max(100, (product.SoLuongTon > 0 ? product.SoLuongTon + 50 : 100));

            // Tự động điền thông tin mới nhất từ hồ sơ / đơn hàng gần nhất nếu đã đăng nhập
            var autofill = Services.CustomerAutofillService.Resolve(db, HttpContext);
            ViewBag.IsAutofilled = autofill.HasSavedInfo;

            var model = new BulkOrderViewModel
            {
                ProductId = product.MaSanPham,
                ProductName = product.TenSanPham,
                ProductImage = product.HinhAnh,
                CategoryName = product.DanhMuc != null ? product.DanhMuc.TenDanhMuc : "",
                CurrentStock = product.SoLuongTon,
                BaseUnit = product.DonViTinh,
                ConversionId = conversionId,
                SelectedUnit = selectedUnit,
                UnitPrice = unitPrice,
                Quantity = reqQty,
                CustomerName = autofill.HoTen ?? "",
                CustomerPhone = autofill.SoDienThoai ?? "",
                DeliveryAddress = autofill.DiaChi ?? "",
                DeliveryZone = "Nội thành",
                ExpectedDeliveryDate = DateTime.Today.AddDays(3).ToString("dd/MM/yyyy"),
                Notes = ""
            };

            // Calculate estimated total & shipping
            decimal subTotal = model.Quantity * model.UnitPrice;
            decimal shippingFee = (model.DeliveryZone == "Ngoại thành")
                ? (subTotal >= 15000000 ? 150000 : 350000)
                : (subTotal >= 10000000 ? 0 : 150000);

            model.EstimatedTotal = subTotal;
            model.EstimatedShippingFee = shippingFee;
            model.EstimatedGrandTotal = subTotal + shippingFee;

            return View(model);
        }

        // POST: Order/CreateBulkOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateBulkOrder(BulkOrderViewModel model)
        {
            if (model.ProductId <= 0)
            {
                ModelState.AddModelError("ProductId", "Vui lòng chọn sản phẩm hợp lệ.");
            }

            var product = db.SanPhams.Find(model.ProductId);
            if (product == null || !product.TrangThai)
            {
                ModelState.AddModelError("", "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.");
            }

            if (model.Quantity <= 0)
            {
                ModelState.AddModelError("Quantity", "Số lượng đặt phải lớn hơn 0.");
            }

            if (string.IsNullOrWhiteSpace(model.CustomerName))
            {
                ModelState.AddModelError("CustomerName", "Vui lòng nhập họ tên người nhận hoặc đại diện công trình.");
            }

            if (string.IsNullOrWhiteSpace(model.CustomerPhone) || !System.Text.RegularExpressions.Regex.IsMatch(model.CustomerPhone.Trim(), @"^[0-9]{10}$"))
            {
                ModelState.AddModelError("CustomerPhone", "Số điện thoại phải gồm đúng 10 chữ số (chỉ bao gồm số từ 0-9).");
            }

            if (string.IsNullOrWhiteSpace(model.DeliveryAddress))
            {
                ModelState.AddModelError("DeliveryAddress", "Vui lòng nhập địa chỉ giao hàng / công trình.");
            }

            if (!ModelState.IsValid)
            {
                if (Request.IsAjaxRequest())
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    return Json(new { success = false, message = string.Join("<br/>", errors) });
                }
                TempData["ErrorMessage"] = "Thông tin đặt hàng chưa đầy đủ. Vui lòng kiểm tra lại.";
                return View("BulkOrder", model);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. Resolve or Create KhachHang
                    var currentKh = Security.TabSessionManager.GetCurrentKhachHang(HttpContext) ?? Session["KhachHang"] as KhachHang;
                    int customerId = 0;

                    if (currentKh != null)
                    {
                        customerId = currentKh.MaKhachHang;
                    }
                    else
                    {
                        string phone = model.CustomerPhone.Trim();
                        var existingKh = db.KhachHangs.FirstOrDefault(k => k.SoDienThoai == phone);
                        if (existingKh != null)
                        {
                            customerId = existingKh.MaKhachHang;
                        }
                        else
                        {
                            var newKh = new KhachHang
                            {
                                HoTen = model.CustomerName.Trim(),
                                SoDienThoai = phone,
                                Email = phone + "@vlxdpro.vn",
                                DiaChi = model.DeliveryAddress.Trim(),
                                MatKhau = Security.PasswordHasher.HashPassword("123456"),
                                NgayTao = DateTime.Now,
                                TrangThai = true
                            };
                            db.KhachHangs.Add(newKh);
                            db.SaveChanges();
                            customerId = newKh.MaKhachHang;
                        }
                    }

                    // 2. Resolve Price & Unit
                    var now = DateTime.Now;
                    decimal unitPrice = 0;
                    string unit = !string.IsNullOrWhiteSpace(model.SelectedUnit) ? model.SelectedUnit.Trim() : product.DonViTinh;

                    if (model.ConversionId.HasValue && model.ConversionId.Value > 0)
                    {
                        var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaQuyDoi == model.ConversionId.Value && q.MaSanPham == product.MaSanPham && q.TrangThai);
                        if (qd != null)
                        {
                            unit = qd.TenDonViQuyDoi;
                            unitPrice = qd.GiaBanQuyDoi;
                        }
                    }
                    else if (!string.IsNullOrEmpty(model.SelectedUnit) && model.SelectedUnit != product.DonViTinh)
                    {
                        var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == product.MaSanPham && q.TenDonViQuyDoi == model.SelectedUnit && q.TrangThai);
                        if (qd != null)
                        {
                            unit = qd.TenDonViQuyDoi;
                            unitPrice = qd.GiaBanQuyDoi;
                        }
                    }

                    if (unitPrice <= 0)
                    {
                        var activePrice = product.GiaBans
                            .Where(g => g.TrangThai && g.TuNgay <= now && (g.DenNgay == null || g.DenNgay >= now))
                            .OrderByDescending(g => g.TuNgay)
                            .FirstOrDefault();
                        unitPrice = activePrice != null ? activePrice.Gia : (product.GiaBans.OrderByDescending(g => g.TuNgay).FirstOrDefault()?.Gia ?? 0);
                    }

                    // 3. Calculate Shipping Fee & Totals
                    decimal subTotal = model.Quantity * unitPrice;
                    string zone = string.IsNullOrWhiteSpace(model.DeliveryZone) ? "Nội thành" : model.DeliveryZone.Trim();
                    decimal shippingFee = (zone == "Ngoại thành")
                        ? (subTotal >= 15000000 ? 150000 : 350000)
                        : (subTotal >= 10000000 ? 0 : 150000);
                    decimal grandTotal = subTotal + shippingFee;

                    // 4. Create DonHang
                    // STRICT INVENTORY RULE: DaTruKho = false (No inventory deduction!)
                    string noteContent = $"[ĐẶT HÀNG SỐ LƯỢNG LỚN - VƯỢT TỒN KHO] Yêu cầu: {model.Quantity} {unit}. Tồn kho tại lúc đặt: {product.SoLuongTon} {product.DonViTinh}. Tiến độ: {model.ExpectedDeliveryDate}. Ghi chú: {model.Notes}";
                    if (noteContent.Length > 500) noteContent = noteContent.Substring(0, 500);

                    var donHang = new DonHang
                    {
                        MaKhachHang = customerId,
                        NgayDat = DateTime.Now,
                        NguoiNhan = model.CustomerName.Trim(),
                        SoDienThoaiNhan = model.CustomerPhone.Trim(),
                        DiaChiGiao = model.DeliveryAddress.Trim(),
                        KhuVucGiaoHang = zone,
                        PhiVanChuyen = shippingFee,
                        TongTien = grandTotal,
                        TrangThai = "Chờ Admin đặt thêm hàng",
                        DaTruKho = false,
                        GhiChu = noteContent
                    };
                    db.DonHangs.Add(donHang);
                    db.SaveChanges(); // get MaDonHang

                    // 5. Create ChiTietDonHang
                    var chiTiet = new ChiTietDonHang
                    {
                        MaDonHang = donHang.MaDonHang,
                        MaSanPham = product.MaSanPham,
                        SoLuong = model.Quantity,
                        DonGia = unitPrice,
                        DonViTinh = unit
                    };
                    db.ChiTietDonHangs.Add(chiTiet);

                    // 6. Create ThanhToan Record
                    var thanhToan = new ThanhToan
                    {
                        MaDonHang = donHang.MaDonHang,
                        PhuongThuc = "Thanh toán công trình / Đặt cọc",
                        SoTien = grandTotal,
                        TrangThai = "Chờ xác nhận",
                        NgayThanhToan = DateTime.Now
                    };
                    db.ThanhToans.Add(thanhToan);

                    db.SaveChanges();
                    transaction.Commit();

                    string successMsg = $"Đơn hàng đặt số lượng lớn #{donHang.MaDonHang} đã được tạo thành công! Quản trị viên đang liên hệ nhà máy/nhà cung cấp để chuẩn bị nguồn hàng cho công trình của bạn.";
                    TempData["SuccessMessage"] = successMsg;

                    if (Request.IsAjaxRequest())
                    {
                        return Json(new
                        {
                            success = true,
                            orderId = donHang.MaDonHang,
                            message = successMsg,
                            redirectUrl = Url.Action("Tracking", "Order", new { id = donHang.MaDonHang })
                        });
                    }

                    return RedirectToAction("Tracking", "Order", new { id = donHang.MaDonHang });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = "Lỗi khi tạo đơn hàng: " + ex.Message });
                    }
                    TempData["ErrorMessage"] = "Lỗi khi tạo đơn hàng: " + ex.Message;
                    return View("BulkOrder", model);
                }
            }
        }

        // POST: Order/Cancel/5 (Supports post-confirmation cancellation before "Đang giao" with DaTruKho check & refund tracking)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id, string lyDoHuy = null)
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();

            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để thao tác đơn hàng.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Tracking", "Order", new { id = id }) });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs
                        .Include(o => o.ChiTietDonHangs)
                        .FirstOrDefault(o => o.MaDonHang == id);

                    if (donHang == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy đơn hàng #" + id;
                        return RedirectToAction("Index");
                    }

                    int customerId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang ?? 0;
                    bool isStaff = IsStaffOrAdmin(currentTk);

                    if (!isStaff && (customerId <= 0 || donHang.MaKhachHang != customerId))
                    {
                        TempData["ErrorMessage"] = "Bạn không có quyền thao tác trên đơn hàng này.";
                        return RedirectToAction("Index");
                    }

                    var giaoHang = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == id);

                    if (!OrderStatusRules.CanCustomerModifyOrCancel(donHang.TrangThai, giaoHang?.TrangThai))
                    {
                        TempData["ErrorMessage"] = "Đơn hàng #" + id + " đang ở trạng thái '" + donHang.TrangThai + "' (đã bước vào khâu vận chuyển/hoàn tất) nên không thể hủy trực tuyến. Vui lòng liên hệ hotline hoặc từ chối/yêu cầu hoàn trả khi nhận hàng.";
                        return RedirectToAction("Tracking", new { id = id });
                    }

                    // 1. Inspect DaTruKho: Restore inventory stock ONLY IF already deducted!
                    bool wasDeducted = donHang.DaTruKho;
                    bool restored = LogisticsHelper.RestoreInventoryForOrder(db, id);

                    // 2. Update order cancellation metadata
                    string actor = isStaff
                        ? (currentTk?.TenDangNhap ?? "Nhân viên")
                        : (currentKh?.HoTen ?? "Khách hàng");
                    string reasonText = string.IsNullOrWhiteSpace(lyDoHuy)
                        ? "Khách hàng hủy đơn trước khi bắt đầu giao hàng"
                        : lyDoHuy.Trim();

                    donHang.TrangThai = "Đã hủy";
                    donHang.LyDoHuy = reasonText;
                    donHang.NgayHuy = DateTime.Now;
                    donHang.NguoiHuy = actor;

                    if (giaoHang != null)
                    {
                        giaoHang.TrangThai = "Đã hủy";
                        giaoHang.MaNhanVienGiao = null;
                        giaoHang.MaPhuongTien = null;
                        giaoHang.ThoiGianNhanDon = null;
                        giaoHang.GhiChu = (string.IsNullOrEmpty(giaoHang.GhiChu) ? "" : giaoHang.GhiChu + " | ") +
                                          $"[Hủy trước khi giao - {DateTime.Now:dd/MM/yyyy HH:mm} bởi {actor}]: {reasonText}";
                    }

                    // 3. Payment & refund tracking
                    var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
                    decimal paidAmount = Math.Max(donHang.DaThanhToan ?? 0m,
                        thanhToan != null && thanhToan.TrangThai == "Đã thanh toán" ? thanhToan.SoTien : 0m);

                    if (paidAmount > 0)
                    {
                        donHang.SoTienHoan = paidAmount;
                        if (thanhToan != null)
                        {
                            thanhToan.TrangThai = "Chờ hoàn tiền";
                        }
                    }
                    else if (thanhToan != null)
                    {
                        thanhToan.TrangThai = "Đã hủy";
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string stockNote = (wasDeducted && restored)
                        ? " Tồn kho đã xuất trước đó đã được hoàn nhập lại."
                        : " Đơn chưa xuất kho nên tồn kho không bị ảnh hưởng.";
                    string refundNote = paidAmount > 0
                        ? $" Số tiền {paidAmount:N0} đ đã được ghi nhận vào hàng đợi hoàn tiền cho khách hàng."
                        : "";

                    TempData["SuccessMessage"] = $"Đã hủy thành công đơn hàng #{id}.{stockNote}{refundNote}";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi khi hủy đơn hàng: " + ex.Message;
                }
            }

            return RedirectToAction("Tracking", new { id = id });
        }

        // POST: Order/AdjustOrderQuantity (Post-confirmation item quantity adjustment before "Đang giao")
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdjustOrderQuantity(int maDonHang, int[] maSanPhams, int[] maBienThes, int[] soLuongs, string lyDoDieuChinh = null)
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();

            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để điều chỉnh đơn hàng.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Tracking", "Order", new { id = maDonHang }) });
            }

            if (maSanPhams == null || soLuongs == null || maSanPhams.Length == 0 || maSanPhams.Length != soLuongs.Length)
            {
                TempData["ErrorMessage"] = "Dữ liệu cập nhật số lượng sản phẩm không hợp lệ.";
                return RedirectToAction("Tracking", new { id = maDonHang });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs
                        .Include(o => o.ChiTietDonHangs)
                        .FirstOrDefault(o => o.MaDonHang == maDonHang);

                    if (donHang == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy đơn hàng #" + maDonHang;
                        return RedirectToAction("Index");
                    }

                    int customerId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang ?? 0;
                    bool isStaff = IsStaffOrAdmin(currentTk);

                    if (!isStaff && (customerId <= 0 || donHang.MaKhachHang != customerId))
                    {
                        TempData["ErrorMessage"] = "Bạn không có quyền điều chỉnh đơn hàng này.";
                        return RedirectToAction("Index");
                    }

                    var giaoHang = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == maDonHang);
                    if (!OrderStatusRules.CanCustomerModifyOrCancel(donHang.TrangThai, giaoHang?.TrangThai))
                    {
                        TempData["ErrorMessage"] = $"Đơn hàng #{maDonHang} đang ở trạng thái '{donHang.TrangThai}' nên không thể điều chỉnh số lượng.";
                        return RedirectToAction("Tracking", new { id = maDonHang });
                    }

                    int remainingQtySum = soLuongs.Where(q => q > 0).Sum();
                    if (remainingQtySum <= 0)
                    {
                        TempData["ErrorMessage"] = "Đơn hàng phải giữ lại ít nhất 1 sản phẩm. Nếu muốn hủy toàn bộ, vui lòng chọn chức năng 'Hủy đơn hàng'.";
                        return RedirectToAction("Tracking", new { id = maDonHang });
                    }

                    bool anyShortage = false;
                    decimal newItemsSubtotal = 0m;
                    bool stockChanged = false;
                    DateTime today = DateTime.Today;

                    for (int i = 0; i < maSanPhams.Length; i++)
                    {
                        int spId = maSanPhams[i];
                        int? btId = (maBienThes != null && i < maBienThes.Length && maBienThes[i] > 0) ? (int?)maBienThes[i] : null;
                        int newQty = Math.Max(0, soLuongs[i]);

                        var detail = donHang.ChiTietDonHangs.FirstOrDefault(c => c.MaSanPham == spId && c.MaBienThe == btId)
                                     ?? donHang.ChiTietDonHangs.FirstOrDefault(c => c.MaSanPham == spId);
                        if (detail == null) continue;

                        int oldQty = detail.SoLuong;
                        int delta = newQty - oldQty;

                        var sp = db.SanPhams.Find(detail.MaSanPham);
                        if (delta != 0 && sp != null)
                        {
                            int absDeltaBase = Math.Abs(delta);
                            if (!string.IsNullOrEmpty(detail.DonViTinh) && detail.DonViTinh != sp.DonViTinh)
                            {
                                var qd = db.QuyDoiDonVis.FirstOrDefault(q => q.MaSanPham == sp.MaSanPham && q.TenDonViQuyDoi == detail.DonViTinh && q.TrangThai);
                                if (qd != null && qd.HeSoQuyDoi > 0)
                                {
                                    absDeltaBase = (int)Math.Max(1, Math.Ceiling((decimal)Math.Abs(delta) / qd.HeSoQuyDoi));
                                }
                            }

                            if (donHang.DaTruKho)
                            {
                                if (delta > 0)
                                {
                                    if (sp.SoLuongTon < absDeltaBase)
                                    {
                                        throw new InvalidOperationException($"Sản phẩm '{sp.TenSanPham}' chỉ còn {sp.SoLuongTon} {sp.DonViTinh} trong kho.");
                                    }
                                    sp.SoLuongTon -= absDeltaBase;
                                }
                                else
                                {
                                    sp.SoLuongTon += absDeltaBase;
                                }

                                if (detail.MaBienThe.HasValue && detail.MaBienThe.Value > 0)
                                {
                                    var bt = db.BienTheSanPhams.Find(detail.MaBienThe.Value);
                                    if (bt != null)
                                    {
                                        bt.SoLuongTon = Math.Max(0, bt.SoLuongTon - delta);
                                    }
                                }

                                stockChanged = true;

                                try
                                {
                                    var bd = db.BienDongTonKhos.FirstOrDefault(b => b.Ngay == today && b.MaSanPham == sp.MaSanPham && b.MaBienThe == detail.MaBienThe);
                                    if (bd != null)
                                    {
                                        if (delta > 0) bd.XuatTrongNgay += absDeltaBase;
                                        else bd.NhapTrongNgay += absDeltaBase;
                                        bd.BienDong = bd.NhapTrongNgay - bd.XuatTrongNgay;
                                        bd.TonCuoiNgay = sp.SoLuongTon;
                                    }
                                }
                                catch { }
                            }
                            else if (delta > 0 && sp.SoLuongTon < newQty)
                            {
                                anyShortage = true;
                            }
                        }

                        if (newQty == 0)
                        {
                            db.ChiTietDonHangs.Remove(detail);
                        }
                        else
                        {
                            detail.SoLuong = newQty;
                            newItemsSubtotal += detail.SoLuong * detail.DonGia;
                        }
                    }

                    decimal oldTotal = donHang.TongTien;
                    decimal newTotal = newItemsSubtotal + (donHang.PhiVanChuyen ?? 0m);
                    donHang.TongTien = newTotal;

                    string reasonLog = string.IsNullOrWhiteSpace(lyDoDieuChinh)
                        ? "Điều chỉnh số lượng vật liệu trước khi vận chuyển"
                        : lyDoDieuChinh.Trim();
                    donHang.LyDoDieuChinh = $"{reasonLog} ({DateTime.Now:dd/MM/yyyy HH:mm}: {oldTotal:N0}đ -> {newTotal:N0}đ)";

                    if (!donHang.DaTruKho && anyShortage && donHang.TrangThai != "Chờ xác nhận")
                    {
                        donHang.TrangThai = "Chờ Admin đặt thêm hàng";
                    }

                    var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == maDonHang);
                    decimal paidAmount = Math.Max(donHang.DaThanhToan ?? 0m,
                        thanhToan != null && thanhToan.TrangThai == "Đã thanh toán" ? thanhToan.SoTien : 0m);

                    if (paidAmount > newTotal)
                    {
                        donHang.SoTienHoan = paidAmount - newTotal;
                        if (thanhToan != null)
                        {
                            thanhToan.TrangThai = "Chờ hoàn tiền (Chênh lệch)";
                        }
                    }
                    else if (thanhToan != null && thanhToan.TrangThai != "Đã thanh toán")
                    {
                        thanhToan.SoTien = newTotal;
                    }

                    if (giaoHang != null)
                    {
                        giaoHang.GhiChu = (string.IsNullOrEmpty(giaoHang.GhiChu) ? "" : giaoHang.GhiChu + " | ") +
                                          $"[Điều chỉnh đơn #{maDonHang}]: {reasonLog}";
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    if (stockChanged)
                    {
                        CacheService.InvalidateCatalogCaches();
                    }

                    string refundInfo = (paidAmount > newTotal)
                        ? $" Chênh lệch {(paidAmount - newTotal):N0} đ đã được chuyển vào hàng đợi hoàn tiền."
                        : "";
                    TempData["SuccessMessage"] = $"Đã cập nhật số lượng đơn hàng #{maDonHang}. Tổng tiền mới: {newTotal:N0} đ.{refundInfo}";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Không thể điều chỉnh số lượng đơn hàng: " + ex.Message;
                }
            }

            return RedirectToAction("Tracking", new { id = maDonHang });
        }

        // POST: Order/RequestReturn (Part 5: Customer Return & Refund)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RequestReturn(int maDonHang, string loaiYeuCau, string lyDo, string phuongAn, string ghiChu, int[] maSanPhams = null, int[] maBienThes = null, int[] soLuongs = null)
        {
            var currentKh = GetCurrentKhachHang();
            var currentTk = GetCurrentTaiKhoan();

            if (currentKh == null && currentTk == null)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để gửi yêu cầu đổi trả.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Tracking", "Order", new { id = maDonHang }) });
            }

            var donHang = db.DonHangs.Include(o => o.ChiTietDonHangs).FirstOrDefault(o => o.MaDonHang == maDonHang);
            if (donHang == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng #" + maDonHang;
                return RedirectToAction("Index");
            }

            int customerId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang ?? 0;
            bool isStaff = IsStaffOrAdmin(currentTk);

            if (!isStaff && (customerId <= 0 || donHang.MaKhachHang != customerId))
            {
                TempData["ErrorMessage"] = "Bạn không có quyền gửi yêu cầu đổi trả cho đơn hàng này.";
                return RedirectToAction("Index");
            }

            // Permitted when delivered or arrived at customer
            if (donHang.TrangThai != "Đã giao" && donHang.TrangThai != "Đã tới nơi" && donHang.TrangThai != "Đã đối soát xong" && donHang.TrangThai != "Hoàn thành")
            {
                TempData["ErrorMessage"] = "Chỉ các đơn hàng ở trạng thái 'Đã tới nơi' hoặc 'Đã giao' mới được quyền gửi yêu cầu đổi trả.";
                return RedirectToAction("Tracking", new { id = maDonHang });
            }

            if (string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn hoặc nhập lý do yêu cầu đổi trả sản phẩm.";
                return RedirectToAction("Tracking", new { id = maDonHang });
            }

            // Check if return request already exists
            var existingReturn = db.DoiTras.FirstOrDefault(d => d.MaDonHang == maDonHang && d.TrangThai != "Từ chối" && d.TrangThai != "Hoàn tất");
            if (existingReturn != null)
            {
                TempData["WarningMessage"] = "Đơn hàng #" + maDonHang + " đã có yêu cầu đổi trả đang xử lý (Trạng thái: " + existingReturn.TrangThai + ").";
                return RedirectToAction("Tracking", new { id = maDonHang });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var doiTra = new DoiTra
                    {
                        MaDonHang = maDonHang,
                        MaKhachHang = donHang.MaKhachHang,
                        NgayYeuCau = DateTime.Now,
                        LoaiYeuCau = string.IsNullOrWhiteSpace(loaiYeuCau) ? "Đổi hàng" : loaiYeuCau.Trim(),
                        LyDo = lyDo.Trim(),
                        PhuongAn = string.IsNullOrWhiteSpace(phuongAn) ? "Đổi đúng sản phẩm đã đặt" : phuongAn.Trim(),
                        GhiChu = ghiChu?.Trim(),
                        TrangThai = "Chờ xử lý"
                    };

                    db.DoiTras.Add(doiTra);
                    db.SaveChanges(); // get MaDoiTra

                    bool hasItems = false;
                    if (maSanPhams != null && soLuongs != null && maSanPhams.Length == soLuongs.Length)
                    {
                        for (int i = 0; i < maSanPhams.Length; i++)
                        {
                            int spId = maSanPhams[i];
                            int qty = soLuongs[i];
                            int? btId = (maBienThes != null && i < maBienThes.Length && maBienThes[i] > 0) ? maBienThes[i] : (int?)null;

                            var orderItem = donHang.ChiTietDonHangs.FirstOrDefault(c => c.MaSanPham == spId && c.MaBienThe == btId);
                            if (orderItem == null) orderItem = donHang.ChiTietDonHangs.FirstOrDefault(c => c.MaSanPham == spId);

                            if (orderItem != null && qty > 0)
                            {
                                int validQty = Math.Min(qty, orderItem.SoLuong);
                                var ctdt = new ChiTietDoiTra
                                {
                                    MaDoiTra = doiTra.MaDoiTra,
                                    MaSanPham = spId,
                                    MaBienThe = btId,
                                    SoLuong = validQty
                                };
                                db.ChiTietDoiTras.Add(ctdt);
                                hasItems = true;
                            }
                        }
                    }

                    if (!hasItems)
                    {
                        // Add all items from order by default
                        foreach (var item in donHang.ChiTietDonHangs)
                        {
                            var ctdt = new ChiTietDoiTra
                            {
                                MaDoiTra = doiTra.MaDoiTra,
                                MaSanPham = item.MaSanPham,
                                MaBienThe = item.MaBienThe,
                                SoLuong = item.SoLuong
                            };
                            db.ChiTietDoiTras.Add(ctdt);
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Yêu cầu {doiTra.LoaiYeuCau.ToLower()} cho đơn hàng #{maDonHang} đã được gửi thành công! Cửa hàng VLXD-PRO sẽ liên hệ lại với bạn sớm nhất để hỗ trợ.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi khi gửi yêu cầu đổi trả: " + ex.Message;
                }
            }

            return RedirectToAction("Tracking", new { id = maDonHang });
        }

        private List<TrackingStepViewModel> BuildTimelineSteps(string currentStatus, DateTime ngayDat, GiaoHang giaoHang)
        {
            var steps = new List<TrackingStepViewModel>
            {
                new TrackingStepViewModel
                {
                    StepIndex = 1,
                    Title = "Chờ xác nhận",
                    Description = "Đơn hàng đã được ghi nhận trên hệ thống và chờ nhân viên duyệt.",
                    IconClass = "fa-clipboard-check",
                    Date = ngayDat
                },
                new TrackingStepViewModel
                {
                    StepIndex = 2,
                    Title = "Đã xác nhận & Soạn hàng",
                    Description = "Cửa hàng đã xác nhận đơn hàng, kho đang chuẩn bị vật liệu xây dựng.",
                    IconClass = "fa-box-open",
                    Date = giaoHang?.ThoiGianBanGiaoKho ?? ngayDat.AddMinutes(15)
                },
                new TrackingStepViewModel
                {
                    StepIndex = 3,
                    Title = "Đã bàn giao vận chuyển",
                    Description = "Kho đã bàn giao vật liệu, tài xế đang điều phối phương tiện nhận hàng.",
                    IconClass = "fa-truck-ramp-box",
                    Date = giaoHang?.ThoiGianLayHang ?? giaoHang?.ThoiGianBanGiaoKho
                },
                new TrackingStepViewModel
                {
                    StepIndex = 4,
                    Title = "Đang giao & Tới nơi",
                    Description = "Phương tiện đang vận chuyển vật liệu đến tận chân công trình của bạn.",
                    IconClass = "fa-truck-fast",
                    Date = giaoHang?.ThoiGianToiNoi ?? giaoHang?.ThoiGianBatDauGiao ?? ngayDat.AddHours(2)
                },
                new TrackingStepViewModel
                {
                    StepIndex = 5,
                    Title = "Đã giao hàng thành công",
                    Description = "Vật liệu đã bàn giao tại công trình, hoàn tất nghiệm thu và đối soát.",
                    IconClass = "fa-circle-check",
                    Date = giaoHang?.ThoiGianThuTien ?? giaoHang?.NgayGiao ?? ngayDat.AddHours(4)
                }
            };

            if (currentStatus == "Đã hủy" || currentStatus == "Giao thất bại")
            {
                foreach (var step in steps)
                {
                    step.IsCompleted = false;
                    step.IsCurrent = false;
                }
                return steps;
            }

            if (currentStatus == "Chờ giao lại")
            {
                steps[3].Title = "Sự cố giao hàng - Chờ giao lại";
                steps[3].Description = string.IsNullOrWhiteSpace(giaoHang?.LyDoThatBai)
                    ? "Chuyến giao hàng tạm hoãn và đang hẹn lịch giao lại."
                    : ("Lý do tạm hoãn: " + giaoHang.LyDoThatBai);
                steps[3].IconClass = "fa-rotate-right";
            }

            if (currentStatus == "Chờ Admin đặt thêm hàng")
            {
                steps[0].Title = "Chờ Admin đặt thêm hàng";
                steps[0].Description = "Đơn số lượng lớn vượt tồn kho, đang chờ Admin liên hệ nhà sản xuất bổ sung nguồn hàng.";
                steps[0].IconClass = "fa-boxes-packing";
            }

            int currentStepIndex = 1;
            switch (currentStatus)
            {
                case "Chờ Admin đặt thêm hàng":
                case "Chờ xác nhận":
                    currentStepIndex = 1;
                    break;
                case "Đã xác nhận":
                case "Đang soạn hàng":
                    currentStepIndex = 2;
                    break;
                case "Đã bàn giao vận chuyển":
                case "Shipper đã nhận hàng":
                case "Chờ nhận đơn":
                    currentStepIndex = 3;
                    break;
                case "Đang giao":
                case "Đang giao hàng":
                case "Chờ giao lại":
                case "Đã tới nơi":
                    currentStepIndex = 4;
                    break;
                case "Đã giao":
                case "Đã đối soát xong":
                case "Hoàn thành":
                    currentStepIndex = 5;
                    break;
            }

            foreach (var step in steps)
            {
                if (step.StepIndex < currentStepIndex)
                {
                    step.IsCompleted = true;
                    step.IsCurrent = false;
                }
                else if (step.StepIndex == currentStepIndex)
                {
                    step.IsCompleted = true;
                    step.IsCurrent = true;
                }
                else
                {
                    step.IsCompleted = false;
                    step.IsCurrent = false;
                    step.Date = null;
                }
            }

            return steps;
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
