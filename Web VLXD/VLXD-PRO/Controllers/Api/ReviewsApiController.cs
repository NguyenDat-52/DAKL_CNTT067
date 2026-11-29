using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using VLXD_PRO.Models;

namespace VLXD_PRO.Controllers.Api
{
    [RoutePrefix("api/reviews")]
    public class ReviewsApiController : ApiController
    {
        private VLXDContext db = new VLXDContext();

        public class CreateReviewApiRequest
        {
            public int CustomerId { get; set; }
            public int ProductId { get; set; }
            public int? OrderId { get; set; }
            public int SoSao { get; set; }
            public string NoiDung { get; set; }
        }

        // GET: api/reviews/product/{productId}
        // Lấy danh sách đánh giá của một sản phẩm kèm thống kê số sao
        [HttpGet]
        [Route("product/{productId:int}")]
        public IHttpActionResult GetProductReviews(int productId)
        {
            var reviews = db.DanhGias
                .Include(d => d.KhachHang)
                .Where(d => d.MaSanPham == productId && d.TrangThai)
                .OrderByDescending(d => d.NgayDanhGia)
                .ToList();

            int total = reviews.Count;
            double avgRating = total > 0 ? Math.Round(reviews.Average(r => r.SoSao), 1) : 5.0;

            var items = reviews.Select(r => new
            {
                maDanhGia = r.MaDanhGia,
                maSanPham = r.MaSanPham,
                maKhachHang = r.MaKhachHang,
                hoTenKhachHang = r.KhachHang != null ? r.KhachHang.HoTen : "Khách hàng",
                maDonHang = r.MaDonHang,
                soSao = r.SoSao,
                noiDung = r.NoiDung,
                ngayDanhGia = r.NgayDanhGia
            }).ToList();

            return Ok(new
            {
                productId = productId,
                totalReviews = total,
                averageRating = avgRating,
                reviews = items
            });
        }

        // GET: api/reviews/can-review?productId=1&customerId=1
        // Kiểm tra điều kiện tiên quyết: Khách hàng chỉ được đánh giá khi đơn hàng đã hoàn thành (Đã giao) và chứa sản phẩm này
        [HttpGet]
        [Route("can-review")]
        public IHttpActionResult CanReview(int productId, int customerId)
        {
            if (productId <= 0 || customerId <= 0)
            {
                return BadRequest("Mã sản phẩm và mã khách hàng không hợp lệ.");
            }

            // Tìm các đơn hàng của khách hàng này có trạng thái Hoàn thành / Đã giao chứa sản phẩm
            var completedStatuses = new[] { "Đã giao", "Đã đối soát xong", "Hoàn tất" };

            var eligibleOrders = db.DonHangs
                .Where(o => o.MaKhachHang == customerId && completedStatuses.Contains(o.TrangThai))
                .Where(o => o.ChiTietDonHangs.Any(c => c.MaSanPham == productId))
                .Select(o => new
                {
                    maDonHang = o.MaDonHang,
                    orderCode = "DH-" + o.MaDonHang,
                    ngayDat = o.NgayDat,
                    trangThai = o.TrangThai
                })
                .ToList();

            if (!eligibleOrders.Any())
            {
                return Ok(new
                {
                    canReview = false,
                    message = "Bạn chỉ có thể đánh giá sản phẩm sau khi đã mua và nhận hàng thành công (Đơn hàng ở trạng thái Đã giao).",
                    eligibleOrders = eligibleOrders
                });
            }

            // Kiểm tra xem khách đã đánh giá chưa
            var existingReviews = db.DanhGias
                .Where(d => d.MaKhachHang == customerId && d.MaSanPham == productId && d.TrangThai)
                .ToList();

            var unreviewedOrders = eligibleOrders
                .Where(o => !existingReviews.Any(r => r.MaDonHang == o.maDonHang))
                .ToList();

            bool canReview = unreviewedOrders.Any() || !existingReviews.Any();

            return Ok(new
            {
                canReview = canReview,
                hasExistingReview = existingReviews.Any(),
                message = canReview ? "Đủ điều kiện đánh giá sản phẩm." : "Bạn đã gửi đánh giá cho sản phẩm này.",
                eligibleOrders = eligibleOrders,
                unreviewedOrders = unreviewedOrders
            });
        }

        // POST: api/reviews
        // Gửi đánh giá mới cho sản phẩm
        [HttpPost]
        [Route("")]
        public IHttpActionResult SubmitReview([FromBody] CreateReviewApiRequest req)
        {
            if (req == null || req.CustomerId <= 0 || req.ProductId <= 0)
            {
                return BadRequest("Dữ liệu đánh giá không hợp lệ.");
            }

            if (req.SoSao < 1 || req.SoSao > 5)
            {
                return BadRequest("Điểm đánh giá phải từ 1 đến 5 sao.");
            }

            if (string.IsNullOrWhiteSpace(req.NoiDung))
            {
                return BadRequest("Vui lòng nhập nội dung đánh giá sản phẩm.");
            }

            // Ràng buộc nghiêm ngặt: Kiểm tra đơn hàng hoàn thành chứa sản phẩm
            var completedStatuses = new[] { "Đã giao", "Đã đối soát xong", "Hoàn tất" };

            var matchingOrders = db.DonHangs
                .Where(o => o.MaKhachHang == req.CustomerId && completedStatuses.Contains(o.TrangThai))
                .Where(o => o.ChiTietDonHangs.Any(c => c.MaSanPham == req.ProductId))
                .OrderByDescending(o => o.NgayDat)
                .ToList();

            if (!matchingOrders.Any())
            {
                return BadRequest("Bạn chỉ được phép đánh giá sản phẩm khi đã có đơn hàng ở trạng thái hoàn thành (Đã giao) chứa sản phẩm này.");
            }

            int targetOrderId = matchingOrders.First().MaDonHang;
            if (req.OrderId.HasValue && req.OrderId.Value > 0)
            {
                var specificOrder = matchingOrders.FirstOrDefault(o => o.MaDonHang == req.OrderId.Value);
                if (specificOrder != null)
                {
                    targetOrderId = specificOrder.MaDonHang;
                }
            }

            // Kiểm tra xem đã có đánh giá cho đơn này chưa, nếu có thì cập nhật, nếu chưa thì tạo mới
            var existingReview = db.DanhGias.FirstOrDefault(d => d.MaKhachHang == req.CustomerId && d.MaSanPham == req.ProductId && d.MaDonHang == targetOrderId);

            if (existingReview != null)
            {
                existingReview.SoSao = req.SoSao;
                existingReview.NoiDung = req.NoiDung.Trim();
                existingReview.NgayDanhGia = DateTime.Now;
                existingReview.TrangThai = true;
                db.SaveChanges();

                return Ok(new
                {
                    success = true,
                    message = "Cập nhật đánh giá thành công!",
                    maDanhGia = existingReview.MaDanhGia
                });
            }

            var newReview = new DanhGia
            {
                MaSanPham = req.ProductId,
                MaKhachHang = req.CustomerId,
                MaDonHang = targetOrderId,
                SoSao = req.SoSao,
                NoiDung = req.NoiDung.Trim(),
                NgayDanhGia = DateTime.Now,
                TrangThai = true
            };
            db.DanhGias.Add(newReview);
            db.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Gửi đánh giá sản phẩm thành công! Cảm ơn bạn.",
                maDanhGia = newReview.MaDanhGia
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
