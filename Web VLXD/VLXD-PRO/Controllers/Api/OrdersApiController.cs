using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using VLXD_PRO.Models;

namespace VLXD_PRO.Controllers.Api
{
    [RoutePrefix("api/orders")]
    public class OrdersApiController : ApiController
    {
        private VLXDContext db = new VLXDContext();

        public class CreateOrderItemApiRequest
        {
            public int ProductId { get; set; }
            public int? VariantId { get; set; }
            public string VariantName { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public string Unit { get; set; }
        }

        public class CreateOrderApiRequest
        {
            public int? CustomerId { get; set; }
            public string ReceiverName { get; set; }
            public string ReceiverPhone { get; set; }
            public string DeliveryAddress { get; set; }
            public string Area { get; set; } // "Nội thành" hoặc "Ngoại thành"
            public decimal? ShippingFee { get; set; }
            public string PaymentMethod { get; set; } // "Tiền mặt" hoặc "Chuyển khoản"
            public bool ChooseDeposit { get; set; }
            public string Note { get; set; }
            public List<CreateOrderItemApiRequest> Items { get; set; } = new List<CreateOrderItemApiRequest>();
        }

        // POST: api/orders
        [HttpPost]
        [Route("")]
        public IHttpActionResult CreateOrder([FromBody] CreateOrderApiRequest req)
        {
            if (req == null || req.Items == null || !req.Items.Any())
            {
                return BadRequest("Giỏ hàng rỗng hoặc dữ liệu đơn hàng không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(req.ReceiverName) || string.IsNullOrWhiteSpace(req.ReceiverPhone) || string.IsNullOrWhiteSpace(req.DeliveryAddress))
            {
                return BadRequest("Vui lòng điền đầy đủ thông tin người nhận, số điện thoại và địa chỉ giao hàng.");
            }

            // Check stock validation
            foreach (var item in req.Items)
            {
                var sp = db.SanPhams.Find(item.ProductId);
                if (sp == null || !sp.TrangThai)
                {
                    return BadRequest($"Sản phẩm mã #{item.ProductId} không tồn tại hoặc đã ngừng kinh doanh.");
                }
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. Resolve Customer ID
                    int customerId = 1;
                    if (req.CustomerId.HasValue && req.CustomerId.Value > 0)
                    {
                        var kh = db.KhachHangs.Find(req.CustomerId.Value);
                        if (kh != null) customerId = kh.MaKhachHang;
                    }
                    else
                    {
                        var existingKh = db.KhachHangs.FirstOrDefault(k => k.SoDienThoai == req.ReceiverPhone);
                        if (existingKh != null)
                        {
                            customerId = existingKh.MaKhachHang;
                        }
                        else
                        {
                            var newKh = new KhachHang
                            {
                                HoTen = req.ReceiverName,
                                SoDienThoai = req.ReceiverPhone,
                                DiaChi = req.DeliveryAddress,
                                MatKhau = Security.PasswordHasher.HashPassword("123456"),
                                NgayTao = DateTime.Now,
                                TrangThai = true
                            };
                            db.KhachHangs.Add(newKh);
                            db.SaveChanges();
                            customerId = newKh.MaKhachHang;
                        }
                    }

                    // 2. Calculate Subtotal & Shipping Fee
                    decimal subtotal = req.Items.Sum(i => i.UnitPrice * i.Quantity);
                    string area = string.IsNullOrWhiteSpace(req.Area) ? "Nội thành" : req.Area.Trim();
                    decimal shippingFee = 0;

                    if (area.Equals("Nội thành", StringComparison.OrdinalIgnoreCase))
                    {
                        shippingFee = subtotal >= 10000000 ? 0 : 150000;
                    }
                    else
                    {
                        shippingFee = subtotal >= 15000000 ? 150000 : 350000;
                    }

                    if (req.ShippingFee.HasValue && req.ShippingFee.Value >= 0)
                    {
                        shippingFee = req.ShippingFee.Value;
                    }

                    // Order-level promotion check
                    decimal orderDiscount = 0;
                    try
                    {
                        var orderPromos = PromotionHelper.GetActiveOrderTotalPromotions(db);
                        var matchedPromo = orderPromos.Where(p => subtotal >= p.SoLuongToiThieu).OrderByDescending(p => p.SoLuongToiThieu).FirstOrDefault();
                        if (matchedPromo != null)
                        {
                            orderDiscount = matchedPromo.PhanTramGiam > 0 ? (subtotal * matchedPromo.PhanTramGiam / 100m) : matchedPromo.SoTienGiam;
                        }
                    }
                    catch { }

                    decimal grandTotal = Math.Max(0, subtotal - orderDiscount) + shippingFee;
                    decimal depositAmount = grandTotal;
                    if (grandTotal >= 5000000 && req.ChooseDeposit)
                    {
                        depositAmount = Math.Round(grandTotal * 0.3m, 0);
                    }

                    // 3. Create DonHang
                    var donHang = new DonHang
                    {
                        MaKhachHang = customerId,
                        NgayDat = DateTime.Now,
                        NguoiNhan = req.ReceiverName.Trim(),
                        SoDienThoaiNhan = req.ReceiverPhone.Trim(),
                        DiaChiGiao = req.DeliveryAddress.Trim(),
                        KhuVucGiaoHang = area,
                        PhiVanChuyen = shippingFee,
                        TongTien = grandTotal,
                        SoTienDatCoc = depositAmount,
                        DaThanhToan = 0,
                        DaTruKho = false,
                        TrangThai = "Chờ xác nhận",
                        GhiChu = (req.Note ?? "") + " (Đặt qua Mobile App)"
                    };
                    db.DonHangs.Add(donHang);
                    db.SaveChanges();

                    // 4. Create ChiTietDonHang
                    foreach (var item in req.Items)
                    {
                        var ctdh = new ChiTietDonHang
                        {
                            MaDonHang = donHang.MaDonHang,
                            MaSanPham = item.ProductId,
                            MaBienThe = item.VariantId,
                            TenBienThe = item.VariantName,
                            SoLuong = item.Quantity,
                            DonGia = item.UnitPrice,
                            DonViTinh = !string.IsNullOrEmpty(item.Unit) ? item.Unit : "Bộ"
                        };
                        db.ChiTietDonHangs.Add(ctdh);
                    }

                    // 5. Create ThanhToan
                    string paymentMethod = string.IsNullOrWhiteSpace(req.PaymentMethod) ? "Tiền mặt" : req.PaymentMethod;
                    string paymentStatus = (paymentMethod == "Tiền mặt") ? "Chưa thanh toán" : "Chờ xác nhận chuyển khoản";

                    var thanhToan = new ThanhToan
                    {
                        MaDonHang = donHang.MaDonHang,
                        PhuongThuc = paymentMethod,
                        SoTien = depositAmount,
                        NgayThanhToan = DateTime.Now,
                        TrangThai = paymentStatus
                    };
                    db.ThanhToans.Add(thanhToan);

                    // 6. Create GiaoHang
                    var giaoHang = new GiaoHang
                    {
                        MaDonHang = donHang.MaDonHang,
                        TrangThai = "Chờ xác nhận",
                        GhiChu = $"Giao từ Mobile App ({area}). Phí vận chuyển: {(shippingFee > 0 ? shippingFee.ToString("N0") + " đ" : "Miễn phí")}."
                    };
                    db.GiaoHangs.Add(giaoHang);

                    db.SaveChanges();
                    transaction.Commit();

                    return Ok(new
                    {
                        success = true,
                        message = "Đặt hàng thành công!",
                        orderId = donHang.MaDonHang,
                        orderCode = "DH-" + donHang.MaDonHang,
                        tongTien = grandTotal,
                        soTienDatCoc = depositAmount,
                        trangThai = donHang.TrangThai,
                        ngayDat = donHang.NgayDat
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return InternalServerError(ex);
                }
            }
        }

        // GET: api/orders?customerId=1 or api/orders?phone=0901234567&status=...&fromDate=...&toDate=...
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetOrders(int? customerId = null, string phone = null, string status = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = db.DonHangs.AsQueryable();

            if (customerId.HasValue && customerId.Value > 0)
            {
                query = query.Where(o => o.MaKhachHang == customerId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(phone))
            {
                query = query.Where(o => o.SoDienThoaiNhan == phone || o.KhachHang.SoDienThoai == phone);
            }
            else
            {
                return BadRequest("Vui lòng cung cấp customerId hoặc số điện thoại.");
            }

            // Filter by status if specified
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("Tất cả", StringComparison.OrdinalIgnoreCase))
            {
                if (status.Equals("Đã hoàn thành", StringComparison.OrdinalIgnoreCase) || status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(o => o.TrangThai == "Đã giao" || o.TrangThai == "Đã đối soát xong" || o.TrangThai == "Hoàn tất");
                }
                else
                {
                    query = query.Where(o => o.TrangThai == status);
                }
            }

            // Filter by date range if specified
            if (fromDate.HasValue)
            {
                var start = fromDate.Value.Date;
                query = query.Where(o => o.NgayDat >= start);
            }

            if (toDate.HasValue)
            {
                var end = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(o => o.NgayDat <= end);
            }

            var orders = query.OrderByDescending(o => o.NgayDat).ToList().Select(o =>
            {
                var tt = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == o.MaDonHang);
                var gh = db.GiaoHangs.FirstOrDefault(g => g.MaDonHang == o.MaDonHang);
                var orderItems = db.ChiTietDonHangs
                    .Include(c => c.SanPham)
                    .Where(c => c.MaDonHang == o.MaDonHang)
                    .Select(c => new
                    {
                        maSanPham = c.MaSanPham,
                        tenSanPham = c.SanPham != null ? c.SanPham.TenSanPham : "Vật liệu",
                        soLuong = c.SoLuong,
                        donGia = c.DonGia,
                        donViTinh = c.DonViTinh
                    }).ToList();

                int totalItems = orderItems.Sum(c => c.soLuong);

                return new
                {
                    maDonHang = o.MaDonHang,
                    orderCode = "DH-" + o.MaDonHang,
                    ngayDat = o.NgayDat,
                    nguoiNhan = o.NguoiNhan,
                    soDienThoaiNhan = o.SoDienThoaiNhan,
                    diaChiGiao = o.DiaChiGiao,
                    khuVucGiaoHang = o.KhuVucGiaoHang,
                    phiVanChuyen = o.PhiVanChuyen,
                    tongTien = o.TongTien,
                    soTienDatCoc = o.SoTienDatCoc,
                    trangThai = o.TrangThai,
                    soLuongSanPham = totalItems,
                    items = orderItems,
                    phuongThucThanhToan = tt != null ? tt.PhuongThuc : "Tiền mặt",
                    trangThaiThanhToan = tt != null ? tt.TrangThai : "Chưa thanh toán",
                    trangThaiGiaoHang = gh != null ? gh.TrangThai : "Chờ xác nhận",
                    loaiXe = gh != null && gh.PhuongTien != null ? gh.PhuongTien.LoaiXe : null
                };
            }).ToList();

            return Ok(orders);
        }

        // GET: api/orders/5
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetOrderDetail(int id)
        {
            var o = db.DonHangs.Include(d => d.ChiTietDonHangs).FirstOrDefault(d => d.MaDonHang == id);
            if (o == null)
            {
                return NotFound();
            }

            var tt = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == o.MaDonHang);
            var gh = db.GiaoHangs.Include(g => g.NhanVienGiao).Include(g => g.PhuongTien).FirstOrDefault(g => g.MaDonHang == o.MaDonHang);

            var items = o.ChiTietDonHangs.Select(c => new
            {
                maChiTiet = c.MaChiTietDonHang,
                maSanPham = c.MaSanPham,
                tenSanPham = c.SanPham != null ? c.SanPham.TenSanPham : "Vật liệu",
                hinhAnh = c.SanPham != null ? c.SanPham.HinhAnh : "",
                maBienThe = c.MaBienThe,
                tenBienThe = c.TenBienThe,
                soLuong = c.SoLuong,
                donGia = c.DonGia,
                donViTinh = c.DonViTinh,
                thanhTien = c.SoLuong * c.DonGia
            }).ToList();

            return Ok(new
            {
                maDonHang = o.MaDonHang,
                orderCode = "DH-" + o.MaDonHang,
                ngayDat = o.NgayDat,
                nguoiNhan = o.NguoiNhan,
                soDienThoaiNhan = o.SoDienThoaiNhan,
                diaChiGiao = o.DiaChiGiao,
                khuVucGiaoHang = o.KhuVucGiaoHang,
                phiVanChuyen = o.PhiVanChuyen,
                tongTien = o.TongTien,
                soTienDatCoc = o.SoTienDatCoc,
                trangThai = o.TrangThai,
                ghiChu = o.GhiChu,
                items = items,
                thanhToan = new
                {
                    phuongThuc = tt != null ? tt.PhuongThuc : "Tiền mặt",
                    trangThai = tt != null ? tt.TrangThai : "Chưa thanh toán",
                    soTien = tt != null ? tt.SoTien : o.TongTien,
                    ngayThanhToan = tt != null ? tt.NgayThanhToan : (DateTime?)null
                },
                giaoHang = new
                {
                    trangThai = gh != null ? gh.TrangThai : "Chờ xác nhận",
                    thoiGianNhanDon = gh != null ? gh.ThoiGianNhanDon : null,
                    thoiGianLayHang = gh != null ? gh.ThoiGianLayHang : null,
                    thoiGianBatDauGiao = gh != null ? gh.ThoiGianBatDauGiao : null,
                    thoiGianGiaoThucTe = gh != null ? (gh.NgayGiao ?? gh.ThoiGianToiNoi) : null,
                    hinhAnhXacNhan = gh != null ? gh.HinhAnhXacNhan : null,
                    tenTaiXe = gh != null && gh.NhanVienGiao != null ? gh.NhanVienGiao.HoTen : null,
                    sdtTaiXe = gh != null && gh.NhanVienGiao != null ? gh.NhanVienGiao.SoDienThoai : null,
                    loaiXe = gh != null && gh.PhuongTien != null ? gh.PhuongTien.LoaiXe : null,
                    bienSoXe = gh != null && gh.PhuongTien != null ? gh.PhuongTien.BienSo : null
                }
            });
        }

        // GET: api/orders/payment-config
        [HttpGet]
        [Route("payment-config")]
        public IHttpActionResult GetPaymentConfig()
        {
            var cfg = db.CauHinhThanhToans.FirstOrDefault();
            string bankName = cfg != null && !string.IsNullOrEmpty(cfg.TenNganHang) ? cfg.TenNganHang : "MBBank (Ngân Hàng Quân Đội)";
            string bankAcc = cfg != null && !string.IsNullOrEmpty(cfg.SoTaiKhoan) ? cfg.SoTaiKhoan : "0908123456";
            string bankOwner = cfg != null && !string.IsNullOrEmpty(cfg.ChuTaiKhoan) ? cfg.ChuTaiKhoan : "CONG TY TNHH VLXD PRO";
            string qrImg = (cfg != null && !string.IsNullOrEmpty(cfg.HinhAnhQR)) ? cfg.HinhAnhQR : "";
            string memoFormat = cfg != null && !string.IsNullOrEmpty(cfg.CuPhapNoiDung) ? cfg.CuPhapNoiDung : "VLXD DH[MADONHANG]";
            string note = cfg != null && !string.IsNullOrEmpty(cfg.GhiChuHuongDan) ? cfg.GhiChuHuongDan : "Vui lòng ghi đúng nội dung chuyển khoản để hệ thống tự động xác nhận.";

            return Ok(new
            {
                tenNganHang = bankName,
                soTaiKhoan = bankAcc,
                chuTaiKhoan = bankOwner,
                hinhAnhQR = qrImg,
                cuPhapNoiDung = memoFormat,
                ghiChuHuongDan = note,
                bankCode = "MB",
                ngayCapNhat = cfg != null ? cfg.NgayCapNhat : DateTime.Now
            });
        }

        // GET: api/orders/5/payment-status
        [HttpGet]
        [Route("{id:int}/payment-status")]
        public IHttpActionResult GetPaymentStatus(int id)
        {
            var o = db.DonHangs.Find(id);
            if (o == null) return NotFound();

            var tt = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
            string paymentStatus = tt != null ? tt.TrangThai : "Chưa thanh toán";
            bool isPaid = paymentStatus.Equals("Đã thanh toán", StringComparison.OrdinalIgnoreCase)
                       || o.TrangThai.Equals("Đã giao hàng", StringComparison.OrdinalIgnoreCase);

            return Ok(new
            {
                maDonHang = o.MaDonHang,
                orderCode = "DH-" + o.MaDonHang,
                tongTien = o.TongTien,
                phuongThuc = tt != null ? tt.PhuongThuc : "Tiền mặt",
                trangThaiThanhToan = paymentStatus,
                daThanhToan = isPaid,
                ngayThanhToan = tt != null ? (DateTime?)tt.NgayThanhToan : null
            });
        }

        // POST: api/orders/5/confirm-paid
        [HttpPost]
        [Route("{id:int}/confirm-paid")]
        public IHttpActionResult CustomerConfirmPaid(int id)
        {
            var o = db.DonHangs.Find(id);
            if (o == null) return NotFound();

            var tt = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == id);
            if (tt == null)
            {
                tt = new ThanhToan
                {
                    MaDonHang = id,
                    PhuongThuc = "Chuyển khoản",
                    SoTien = o.TongTien,
                    TrangThai = "Chờ xác nhận chuyển khoản",
                    NgayThanhToan = DateTime.Now
                };
                db.ThanhToans.Add(tt);
            }
            else
            {
                tt.TrangThai = "Chờ xác nhận chuyển khoản";
                tt.NgayThanhToan = DateTime.Now;
            }
            db.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Đã ghi nhận thông báo chuyển khoản. Hệ thống đang đối soát!",
                trangThaiThanhToan = tt.TrangThai
            });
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
