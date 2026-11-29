using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN")]
    public class PaymentConfigController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/PaymentConfig
        public ActionResult Index()
        {
            var config = db.CauHinhThanhToans.FirstOrDefault();
            if (config == null)
            {
                config = new CauHinhThanhToan
                {
                    TenNganHang = "MBBank (Ngân Hàng Quân Đội)",
                    SoTaiKhoan = "0908123456",
                    ChuTaiKhoan = "CONG TY TNHH VLXD PRO",
                    HinhAnhQR = "/Images/qr-payment-default.png",
                    CuPhapNoiDung = "VLXD [MADONHANG]",
                    GhiChuHuongDan = "Vui lòng ghi đúng mã đơn hàng trong nội dung chuyển khoản để hệ thống tự động xác nhận.",
                    NgayCapNhat = DateTime.Now
                };
                db.CauHinhThanhToans.Add(config);
                db.SaveChanges();
            }

            return View(config);
        }

        // POST: Admin/PaymentConfig/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save(CauHinhThanhToan model, HttpPostedFileBase qrImageFile)
        {
            var config = db.CauHinhThanhToans.Find(model.MaCauHinh);
            if (config == null)
            {
                config = new CauHinhThanhToan();
                db.CauHinhThanhToans.Add(config);
            }

            if (string.IsNullOrWhiteSpace(model.TenNganHang))
            {
                ModelState.AddModelError("TenNganHang", "Vui lòng nhập tên ngân hàng.");
            }
            if (string.IsNullOrWhiteSpace(model.SoTaiKhoan))
            {
                ModelState.AddModelError("SoTaiKhoan", "Vui lòng nhập số tài khoản ngân hàng.");
            }
            if (string.IsNullOrWhiteSpace(model.ChuTaiKhoan))
            {
                ModelState.AddModelError("ChuTaiKhoan", "Vui lòng nhập tên chủ tài khoản.");
            }

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            // Handle QR Image upload
            if (qrImageFile != null && qrImageFile.ContentLength > 0)
            {
                string ext = Path.GetExtension(qrImageFile.FileName).ToLower();
                string[] allowedExts = { ".jpg", ".jpeg", ".png", ".webp", ".svg" };
                if (allowedExts.Contains(ext))
                {
                    string folderPath = Server.MapPath("~/Uploads/QR");
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    string newFileName = "qr_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ext;
                    string fullPath = Path.Combine(folderPath, newFileName);
                    qrImageFile.SaveAs(fullPath);

                    config.HinhAnhQR = "/Uploads/QR/" + newFileName;
                }
                else
                {
                    ModelState.AddModelError("", "Định dạng ảnh QR không hợp lệ. Chỉ chấp nhận .jpg, .jpeg, .png, .webp, .svg.");
                    return View("Index", model);
                }
            }
            else if (!string.IsNullOrWhiteSpace(model.HinhAnhQR))
            {
                config.HinhAnhQR = model.HinhAnhQR.Trim();
            }

            config.TenNganHang = model.TenNganHang.Trim();
            config.SoTaiKhoan = model.SoTaiKhoan.Trim();
            config.ChuTaiKhoan = model.ChuTaiKhoan.Trim().ToUpper();
            config.CuPhapNoiDung = string.IsNullOrWhiteSpace(model.CuPhapNoiDung) ? "VLXD [MADONHANG]" : model.CuPhapNoiDung.Trim();
            config.GhiChuHuongDan = model.GhiChuHuongDan;
            config.MaQRDuPhong = model.MaQRDuPhong;
            config.NgayCapNhat = DateTime.Now;

            db.SaveChanges();

            TempData["SuccessMessage"] = "Cập nhật cấu hình thanh toán QR chuyển khoản thành công!";
            return RedirectToAction("Index");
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
