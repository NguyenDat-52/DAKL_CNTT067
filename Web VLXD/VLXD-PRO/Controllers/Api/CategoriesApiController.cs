using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using VLXD_PRO.Models;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers.Api
{
    [RoutePrefix("api/categories")]
    public class CategoriesApiController : ApiController
    {
        private VLXDContext db = new VLXDContext();

        // GET: api/categories
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetCategories()
        {
            var categories = CacheService.GetOrAdd($"{CacheService.PrefixCategories}all", () =>
                db.DanhMucs.AsNoTracking().Where(d => d.TrangThai).Select(d => new
                {
                    maDanhMuc = d.MaDanhMuc,
                    tenDanhMuc = d.TenDanhMuc,
                    moTa = d.MoTa,
                    soLuongSanPham = d.SanPhams.Count(s => s.TrangThai)
                }).ToList(), TimeSpan.FromMinutes(3));

            return Ok(categories);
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
