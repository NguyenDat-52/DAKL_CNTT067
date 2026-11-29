using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN,EMPLOYEE,SALES")]
    public class CustomerManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/CustomerManager
        public ActionResult Index(string search)
        {
            var query = db.KhachHangs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                query = query.Where(k => k.HoTen.Contains(kw) || k.SoDienThoai.Contains(kw) || k.Email.Contains(kw));
            }

            var customers = query.OrderByDescending(k => k.MaKhachHang).ToList();

            ViewBag.CurrentSearch = search;
            return View(customers);
        }

        // GET: Admin/CustomerManager/Detail/5 (Purchase history & Debt management per customer)
        public ActionResult Detail(int id, string timeFilter = "all")
        {
            var kh = db.KhachHangs.Find(id);
            if (kh == null)
            {
                return HttpNotFound();
            }

            var allOrders = db.DonHangs
                .Where(o => o.MaKhachHang == id)
                .OrderByDescending(o => o.NgayDat)
                .ToList();

            // Overall stats (always computed from entire customer history for financial accuracy)
            decimal totalOrders = allOrders.Where(o => o.TrangThai != "Đã hủy").Sum(o => (decimal?)o.TongTien) ?? 0;

            var allOrderIds = allOrders.Select(o => o.MaDonHang).ToList();
            decimal totalPaid = db.ThanhToans
                .Where(t => allOrderIds.Contains(t.MaDonHang) && t.TrangThai == "Đã thanh toán")
                .Sum(t => (decimal?)t.SoTien) ?? 0;

            decimal congNo = Math.Max(0, totalOrders - totalPaid);

            // Apply purchase history time filter
            var filteredOrders = allOrders.AsEnumerable();
            DateTime today = DateTime.Today;

            switch ((timeFilter ?? "all").ToLower())
            {
                case "today":
                    filteredOrders = filteredOrders.Where(o => o.NgayDat >= today && o.NgayDat < today.AddDays(1));
                    break;
                case "yesterday":
                    filteredOrders = filteredOrders.Where(o => o.NgayDat >= today.AddDays(-1) && o.NgayDat < today);
                    break;
                case "7days":
                    filteredOrders = filteredOrders.Where(o => o.NgayDat >= today.AddDays(-7));
                    break;
                case "thismonth":
                    var startOfMonth = new DateTime(today.Year, today.Month, 1);
                    filteredOrders = filteredOrders.Where(o => o.NgayDat >= startOfMonth);
                    break;
                default:
                    timeFilter = "all";
                    break;
            }

            ViewBag.KhachHang = kh;
            ViewBag.TotalOrdersAmount = totalOrders;
            ViewBag.TotalPaidAmount = totalPaid;
            ViewBag.CongNo = congNo;
            ViewBag.TimeFilter = timeFilter;
            ViewBag.AllOrdersCount = allOrders.Count;

            return View(filteredOrders.ToList());
        }

        // POST: Admin/CustomerManager/AddPaymentRecord
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddPaymentRecord(int maDonHang, decimal soTien, string phuongThuc)
        {
            var donHang = db.DonHangs.Find(maDonHang);
            if (donHang == null)
            {
                return HttpNotFound();
            }

            var tt = db.ThanhToans.FirstOrDefault(t => t.MaDonHang == maDonHang);
            if (tt == null)
            {
                tt = new ThanhToan
                {
                    MaDonHang = maDonHang,
                    PhuongThuc = string.IsNullOrWhiteSpace(phuongThuc) ? "Tiền mặt" : phuongThuc,
                    SoTien = soTien,
                    NgayThanhToan = DateTime.Now,
                    TrangThai = "Đã thanh toán"
                };
                db.ThanhToans.Add(tt);
            }
            else
            {
                tt.PhuongThuc = string.IsNullOrWhiteSpace(phuongThuc) ? tt.PhuongThuc : phuongThuc;
                tt.SoTien = soTien > 0 ? soTien : donHang.TongTien;
                tt.NgayThanhToan = DateTime.Now;
                tt.TrangThai = "Đã thanh toán";
            }

            db.SaveChanges();
            TempData["SuccessMessage"] = $"Đã ghi nhận thanh toán {soTien:N0} đ cho đơn hàng #{maDonHang}.";
            return RedirectToAction("Detail", new { id = donHang.MaKhachHang });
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
