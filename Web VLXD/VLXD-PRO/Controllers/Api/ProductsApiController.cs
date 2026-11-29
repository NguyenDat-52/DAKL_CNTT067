using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using VLXD_PRO.Models;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers.Api
{
    [RoutePrefix("api/products")]
    public class ProductsApiController : ApiController
    {
        private VLXDContext db = new VLXDContext();

        // GET: api/products
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetProducts(string search = null, int? categoryId = null)
        {
            string cacheKey = $"{CacheService.PrefixProducts}list:{search ?? ""}:{categoryId ?? 0}";
            var products = CacheService.GetOrAdd(cacheKey, () =>
            {
                var query = db.SanPhams.AsNoTracking().Where(s => s.TrangThai).AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(s => s.TenSanPham.Contains(search));
                }

                if (categoryId.HasValue && categoryId.Value > 0)
                {
                    query = query.Where(s => s.MaDanhMuc == categoryId.Value);
                }

                return query.Select(p => new
                {
                    maSanPham = p.MaSanPham,
                    tenSanPham = p.TenSanPham,
                    donViTinh = p.DonViTinh,
                    soLuongTon = p.SoLuongTon,
                    hinhAnh = p.HinhAnh,
                    maDanhMuc = p.MaDanhMuc,
                    tenDanhMuc = p.DanhMuc.TenDanhMuc,
                    giaBan = p.GiaBans.Where(g => g.TrangThai).OrderByDescending(g => g.TuNgay).Select(g => (decimal?)g.Gia).FirstOrDefault() ?? 0
                }).ToList();
            }, TimeSpan.FromSeconds(60));

            return Ok(products);
        }

        // GET: api/products/categories
        [HttpGet]
        [Route("categories")]
        public IHttpActionResult GetCategories()
        {
            var categories = CacheService.GetOrAdd($"{CacheService.PrefixCategories}products_cats", () =>
                db.DanhMucs.AsNoTracking().Where(d => d.TrangThai).Select(d => new
                {
                    maDanhMuc = d.MaDanhMuc,
                    tenDanhMuc = d.TenDanhMuc,
                    moTa = d.MoTa,
                    soLuongSanPham = d.SanPhams.Count(s => s.TrangThai)
                }).ToList(), TimeSpan.FromMinutes(3));

            return Ok(categories);
        }

        // GET: api/products/5
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetProduct(int id)
        {
            var p = db.SanPhams.Include(s => s.DanhMuc).Include(s => s.GiaBans).FirstOrDefault(s => s.MaSanPham == id);
            if (p == null)
            {
                return NotFound();
            }

            var activeGia = p.GiaBans.Where(g => g.TrangThai).OrderByDescending(g => g.TuNgay).FirstOrDefault();

            // Fetch variants if any
            var variants = db.BienTheSanPhams.Where(b => b.MaSanPham == id && b.TrangThai).Select(b => new
            {
                maBienThe = b.MaBienThe,
                tenBienThe = b.TenBienThe,
                giaBan = b.GiaBan,
                soLuongTon = b.SoLuongTon
            }).ToList();

            // Fetch unit conversions if any
            var conversions = db.QuyDoiDonVis.Where(q => q.MaSanPham == id && q.TrangThai).Select(q => new
            {
                maQuyDoi = q.MaQuyDoi,
                tenDonViQuyDoi = q.TenDonViQuyDoi,
                tenDonViGoc = q.TenDonViGoc,
                heSoQuyDoi = q.HeSoQuyDoi,
                giaBanQuyDoi = q.GiaBanQuyDoi
            }).ToList();

            return Ok(new
            {
                maSanPham = p.MaSanPham,
                tenSanPham = p.TenSanPham,
                donViTinh = p.DonViTinh,
                soLuongTon = p.SoLuongTon,
                moTa = p.MoTa,
                hinhAnh = p.HinhAnh,
                trangThai = p.TrangThai,
                maDanhMuc = p.MaDanhMuc,
                tenDanhMuc = p.DanhMuc.TenDanhMuc,
                giaBan = activeGia != null ? activeGia.Gia : 0,
                bienThes = variants,
                quyDoiDonVis = conversions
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
