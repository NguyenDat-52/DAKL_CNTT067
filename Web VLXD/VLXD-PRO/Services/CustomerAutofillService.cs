using System.Data.Entity;
using System.Linq;
using System.Web;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Services
{
    public class CustomerAutofillInfo
    {
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public string DiaChi { get; set; }
        public bool HasSavedInfo =>
            !string.IsNullOrWhiteSpace(HoTen) ||
            !string.IsNullOrWhiteSpace(SoDienThoai) ||
            !string.IsNullOrWhiteSpace(DiaChi);
    }

    public static class CustomerAutofillService
    {
        /// <summary>
        /// Lấy thông tin mới nhất từ DB để tự động điền vào form Thanh toán / Đặt hàng số lượng lớn.
        /// Ưu tiên bản ghi KhachHang mới nhất (tránh stale session), sau đó fallback sang đơn hàng gần nhất hoặc NhanVien.
        /// </summary>
        public static CustomerAutofillInfo Resolve(VLXDContext db, HttpContextBase httpContext)
        {
            if (httpContext == null || db == null) return new CustomerAutofillInfo();

            var session = httpContext.Session;
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(httpContext) ?? session?["TaiKhoan"] as TaiKhoan;
            var currentKh = TabSessionManager.GetCurrentKhachHang(httpContext) ?? session?["KhachHang"] as KhachHang;
            var currentNv = TabSessionManager.GetCurrentNhanVien(httpContext) ?? session?["NhanVien"] as NhanVien;

            return ResolveForUser(db, currentKh, currentTk, currentNv);
        }

        public static CustomerAutofillInfo ResolveForUser(VLXDContext db, KhachHang currentKh, TaiKhoan currentTk = null, NhanVien currentNv = null)
        {
            var info = new CustomerAutofillInfo();
            if (db == null) return info;

            int? khId = currentKh?.MaKhachHang ?? currentTk?.MaKhachHang;
            KhachHang freshKh = null;
            if (khId.HasValue && khId.Value > 0)
            {
                freshKh = db.KhachHangs.AsNoTracking().FirstOrDefault(k => k.MaKhachHang == khId.Value);
            }

            if (freshKh != null)
            {
                info.HoTen = freshKh.HoTen;
                info.SoDienThoai = freshKh.SoDienThoai;
                info.Email = freshKh.Email;
                info.DiaChi = freshKh.DiaChi;

                // Bổ sung từ đơn hàng gần nhất nếu hồ sơ khách chưa lưu địa chỉ / tên / SĐT
                var lastOrder = db.DonHangs
                    .AsNoTracking()
                    .Where(d => d.MaKhachHang == freshKh.MaKhachHang && d.TrangThai != "Đã hủy")
                    .OrderByDescending(d => d.NgayDat)
                    .FirstOrDefault();

                if (lastOrder != null)
                {
                    if (string.IsNullOrWhiteSpace(info.HoTen)) info.HoTen = lastOrder.NguoiNhan;
                    if (string.IsNullOrWhiteSpace(info.SoDienThoai)) info.SoDienThoai = lastOrder.SoDienThoaiNhan;
                    if (string.IsNullOrWhiteSpace(info.DiaChi)) info.DiaChi = lastOrder.DiaChiGiao;
                }
            }
            else if (currentKh != null)
            {
                info.HoTen = currentKh.HoTen;
                info.SoDienThoai = currentKh.SoDienThoai;
                info.Email = currentKh.Email;
                info.DiaChi = currentKh.DiaChi;
            }
            else if (currentTk != null && currentTk.MaNhanVien.HasValue)
            {
                var freshNv = db.NhanViens.AsNoTracking().FirstOrDefault(n => n.MaNhanVien == currentTk.MaNhanVien.Value) ?? currentNv;
                if (freshNv != null)
                {
                    info.HoTen = freshNv.HoTen;
                    info.SoDienThoai = freshNv.SoDienThoai;
                    info.Email = !string.IsNullOrWhiteSpace(freshNv.Email) ? freshNv.Email : currentTk.Email;
                }
            }

            if (string.IsNullOrWhiteSpace(info.Email) && currentTk != null)
            {
                info.Email = currentTk.Email;
            }

            return info;
        }
    }
}
