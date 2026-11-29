using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using VLXD_PRO.Models;

namespace VLXD_PRO.Controllers.Api
{
    [RoutePrefix("api/promotions")]
    public class PromotionsApiController : ApiController
    {
        private VLXDContext db = new VLXDContext();

        // GET: api/promotions
        // Lấy danh sách toàn bộ khuyến mãi đang hoạt động (gồm cả khuyến mãi theo sản phẩm và định mức đơn hàng)
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetPromotions()
        {
            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var now = DateTime.Now;
            var promos = db.KhuyenMais
                .Include(k => k.ChienDich)
                .Include(k => k.DanhMucApDung)
                .Where(k => k.TrangThai
                         && k.TuNgay <= now
                         && k.DenNgay >= now
                         && (k.ChienDich == null
                             || (k.ChienDich.TrangThai
                                 && k.ChienDich.NgayBatDau <= now
                                 && k.ChienDich.NgayKetThuc >= now)))
                .OrderByDescending(k => k.PhanTramGiam)
                .ThenByDescending(k => k.SoTienGiam)
                .ToList()
                .Select(k =>
                {
                    var productIds = db.SanPham_KhuyenMais
                        .Where(sp => sp.MaKhuyenMai == k.MaKhuyenMai)
                        .Select(sp => sp.MaSanPham)
                        .ToList();

                    return new
                    {
                        maKhuyenMai = k.MaKhuyenMai,
                        tenKhuyenMai = k.TenKhuyenMai,
                        maChienDich = k.MaChienDich,
                        tenChienDich = k.ChienDich != null ? k.ChienDich.TenChienDich : null,
                        maDanhMucApDung = k.MaDanhMucApDung,
                        tenDanhMucApDung = k.DanhMucApDung != null ? k.DanhMucApDung.TenDanhMuc : null,
                        phanTramGiam = k.PhanTramGiam,
                        soTienGiam = k.SoTienGiam,
                        loaiKhuyenMai = k.LoaiKhuyenMai,
                        soLuongToiThieu = k.SoLuongToiThieu,
                        tuNgay = k.TuNgay,
                        denNgay = k.DenNgay,
                        productIds = productIds,
                        isOrderTotalDiscount = k.IsOrderTotalDiscount,
                        isQuantityDiscount = k.IsQuantityDiscount
                    };
                }).ToList();

            return Ok(promos);
        }

        // GET: api/promotions/product/{productId}
        // Lấy danh sách khuyến mãi hợp lệ cho một sản phẩm cụ thể
        [HttpGet]
        [Route("product/{productId:int}")]
        public IHttpActionResult GetProductPromotions(int productId)
        {
            PromotionHelper.AutoDeactivateExpiredPromotions(db);

            var now = DateTime.Now;
            var promos = db.SanPham_KhuyenMais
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
                .ToList()
                .Select(k => new
                {
                    maKhuyenMai = k.MaKhuyenMai,
                    tenKhuyenMai = k.TenKhuyenMai,
                    maChienDich = k.MaChienDich,
                    tenChienDich = k.ChienDich != null ? k.ChienDich.TenChienDich : null,
                    phanTramGiam = k.PhanTramGiam,
                    soTienGiam = k.SoTienGiam,
                    loaiKhuyenMai = k.LoaiKhuyenMai,
                    soLuongToiThieu = k.SoLuongToiThieu,
                    tuNgay = k.TuNgay,
                    denNgay = k.DenNgay,
                    isQuantityDiscount = k.IsQuantityDiscount
                }).ToList();

            return Ok(promos);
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
