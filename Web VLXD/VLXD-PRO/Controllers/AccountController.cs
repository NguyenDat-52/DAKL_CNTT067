﻿using System;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Controllers
{
    public class AccountController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Account/Register
        public ActionResult Register()
        {
            if (Session["TaiKhoan"] != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new RegisterViewModel());
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Check duplicate username
            if (db.TaiKhoans.Any(t => t.TenDangNhap.Equals(model.TenDangNhap, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError("TenDangNhap", "Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên khác.");
                return View(model);
            }

            // 2. Validate strictly 10 digits for phone number
            if (string.IsNullOrWhiteSpace(model.SoDienThoai) || !System.Text.RegularExpressions.Regex.IsMatch(model.SoDienThoai.Trim(), @"^[0-9]{10}$"))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại phải gồm đúng 10 chữ số (chỉ bao gồm số từ 0-9).");
                return View(model);
            }

            // 3. Check duplicate phone in KhachHang
            if (db.KhachHangs.Any(k => k.SoDienThoai == model.SoDienThoai))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại này đã được đăng ký tài khoản trong hệ thống.");
                return View(model);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // Create KhachHang record
                    var kh = new KhachHang
                    {
                        HoTen = model.HoTen,
                        SoDienThoai = model.SoDienThoai,
                        Email = model.Email,
                        DiaChi = model.DiaChi,
                        MatKhau = PasswordHasher.HashPassword(model.MatKhau),
                        NgayTao = DateTime.Now,
                        TrangThai = true
                    };
                    db.KhachHangs.Add(kh);
                    db.SaveChanges();

                    // Create TaiKhoan record (Role = CUSTOMER strictly)
                    var tk = new TaiKhoan
                    {
                        TenDangNhap = model.TenDangNhap.Trim(),
                        MatKhau = PasswordHasher.HashPassword(model.MatKhau),
                        Email = model.Email,
                        VaiTro = "CUSTOMER",
                        TrangThai = true,
                        MaKhachHang = kh.MaKhachHang,
                        NgayTao = DateTime.Now
                    };
                    db.TaiKhoans.Add(tk);
                    db.SaveChanges();

                    transaction.Commit();

                    // Auto login after registration with TabSessionManager
                    TabSessionManager.SetTabUser(HttpContext, null, tk, kh, null);

                    TempData["SuccessMessage"] = "Đăng ký tài khoản khách hàng VLXD-PRO thành công!";
                    return RedirectToAction("Index", "Home");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Đã xảy ra lỗi khi tạo tài khoản: " + ex.Message);
                    return View(model);
                }
            }
        }

        // GET: Account/Login
        public ActionResult Login(string returnUrl)
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            if (currentTk != null)
            {
                return RedirectToAction("Index", "Home");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var taiKhoan = db.TaiKhoans.FirstOrDefault(t => t.TenDangNhap == model.TenDangNhap);

            if (taiKhoan == null || !PasswordHasher.VerifyPassword(model.MatKhau, taiKhoan.MatKhau))
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không chính xác.");
                return View(model);
            }

            if (!taiKhoan.TrangThai)
            {
                ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
                return View(model);
            }

            // Set Tab-Isolated Session credentials
            KhachHang kh = null;
            NhanVien nv = null;

            if (taiKhoan.MaKhachHang.HasValue)
            {
                kh = db.KhachHangs.Find(taiKhoan.MaKhachHang.Value);
            }
            else if (taiKhoan.MaNhanVien.HasValue)
            {
                nv = db.NhanViens.Find(taiKhoan.MaNhanVien.Value);
            }

            string tabId = TabSessionManager.ResolveTabId(HttpContext);
            TabSessionManager.SetTabUser(HttpContext, tabId, taiKhoan, kh, nv);
            UserPresenceManager.SetOnline(taiKhoan.TenDangNhap);

            TempData["SuccessMessage"] = "Đăng nhập thành công! Chào mừng " + (taiKhoan.TenDangNhap) + ".";

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            if (RoleConstants.IsAdmin(taiKhoan.VaiTro) || RoleConstants.IsSales(taiKhoan.VaiTro) || RoleConstants.IsShipper(taiKhoan.VaiTro))
            {
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            if (currentTk != null && !string.IsNullOrEmpty(currentTk.TenDangNhap))
            {
                UserPresenceManager.SetOffline(currentTk.TenDangNhap);
            }
            string tabId = TabSessionManager.ResolveTabId(HttpContext);
            TabSessionManager.ClearTabUser(HttpContext, tabId);
            Session["VLXD_CART"] = null;
            Session["CartCount"] = 0;
            TempData["InfoMessage"] = "Đã đăng xuất tài khoản thành công.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Profile
        [VLXDAuthorize]
        public new ActionResult Profile()
        {
            var tk = TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? (TaiKhoan)Session["TaiKhoan"];
            var model = new ProfileViewModel
            {
                MaTaiKhoan = tk.MaTaiKhoan,
                TenDangNhap = tk.TenDangNhap,
                VaiTro = tk.VaiTro,
                Email = tk.Email
            };

            if (tk.MaKhachHang.HasValue)
            {
                var kh = db.KhachHangs.Find(tk.MaKhachHang.Value);
                if (kh != null)
                {
                    model.HoTen = kh.HoTen;
                    model.SoDienThoai = kh.SoDienThoai;
                    model.Email = kh.Email;
                    model.DiaChi = kh.DiaChi;
                }
            }
            else if (tk.MaNhanVien.HasValue)
            {
                var nv = db.NhanViens.Find(tk.MaNhanVien.Value);
                if (nv != null)
                {
                    model.HoTen = nv.HoTen;
                    model.SoDienThoai = nv.SoDienThoai;
                    model.Email = nv.Email;
                    model.DiaChi = "Văn phòng VLXD-PRO";
                }
            }
            else
            {
                model.HoTen = "Chủ cửa hàng (Admin)";
                model.SoDienThoai = "0908.123.456";
                model.DiaChi = "123 Lê Văn Việt, TP. Thủ Đức";
            }

            return View(model);
        }

        // POST: Account/Profile
        [HttpPost]
        [VLXDAuthorize]
        [ValidateAntiForgeryToken]
        public new ActionResult Profile(ProfileViewModel model)
        {
            var tkSession = TabSessionManager.GetCurrentTaiKhoan(HttpContext) ?? (TaiKhoan)Session["TaiKhoan"];
            var tk = tkSession != null ? db.TaiKhoans.Find(tkSession.MaTaiKhoan) : null;

            if (tk == null)
            {
                return HttpNotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.SoDienThoai) || !System.Text.RegularExpressions.Regex.IsMatch(model.SoDienThoai.Trim(), @"^[0-9]{10}$"))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại phải gồm đúng 10 chữ số (chỉ bao gồm số từ 0-9).");
                return View(model);
            }

            tk.Email = model.Email;

            KhachHang updatedKh = TabSessionManager.GetCurrentKhachHang(HttpContext) ?? Session["KhachHang"] as KhachHang;
            NhanVien updatedNv = TabSessionManager.GetCurrentNhanVien(HttpContext) ?? Session["NhanVien"] as NhanVien;

            if (tk.MaKhachHang.HasValue)
            {
                var kh = db.KhachHangs.Find(tk.MaKhachHang.Value);
                if (kh != null)
                {
                    kh.HoTen = model.HoTen;
                    kh.Email = model.Email;
                    kh.SoDienThoai = model.SoDienThoai;
                    kh.DiaChi = model.DiaChi;
                    updatedKh = kh;
                }
            }
            else if (tk.MaNhanVien.HasValue)
            {
                var nv = db.NhanViens.Find(tk.MaNhanVien.Value);
                if (nv != null)
                {
                    nv.HoTen = model.HoTen;
                    nv.Email = model.Email;
                    nv.SoDienThoai = model.SoDienThoai;
                    updatedNv = nv;
                }
            }

            db.SaveChanges();
            TabSessionManager.SetTabUser(HttpContext, TabSessionManager.ResolveTabId(HttpContext), tk, updatedKh, updatedNv);

            TempData["SuccessMessage"] = "Cập nhật thông tin cá nhân thành công!";
            return RedirectToAction("Profile");
        }

        // GET: Account/ChangePassword
        [VLXDAuthorize]
        public ActionResult ChangePassword()
        {
            return View();
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [VLXDAuthorize]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var tkSession = (TaiKhoan)Session["TaiKhoan"];
            var tk = db.TaiKhoans.Find(tkSession.MaTaiKhoan);

            if (tk == null || !PasswordHasher.VerifyPassword(model.MatKhauHienTai, tk.MatKhau))
            {
                ModelState.AddModelError("MatKhauHienTai", "Mật khẩu hiện tại không chính xác.");
                return View(model);
            }

            tk.MatKhau = PasswordHasher.HashPassword(model.MatKhauMoi);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Profile");
        }

        // GET: Account/ForgotPassword
        public ActionResult ForgotPassword()
        {
            if (TabSessionManager.GetCurrentTaiKhoan(HttpContext) != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new ForgotPasswordViewModel());
        }

        // POST: Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string emailClean = (model.Email ?? "").Trim().ToLower();

            // Check if email exists in database
            bool exists = db.TaiKhoans.Any(t => t.Email != null && t.Email.ToLower() == emailClean)
                       || db.KhachHangs.Any(k => k.Email != null && k.Email.ToLower() == emailClean)
                       || db.NhanViens.Any(n => n.Email != null && n.Email.ToLower() == emailClean);

            if (!exists)
            {
                ModelState.AddModelError("Email", "Địa chỉ email này chưa được đăng ký trong hệ thống VLXD-PRO.");
                return View(model);
            }

            // Invalidate previous unexpired OTPs
            var pendingOtps = db.XacThucOTPs.Where(x => x.Email.ToLower() == emailClean && !x.DaSuDung).ToList();
            foreach (var p in pendingOtps)
            {
                p.DaSuDung = true;
            }

            // Generate 6-digit OTP
            var rnd = new Random();
            string otp = rnd.Next(100000, 999999).ToString();

            var otpEntity = new XacThucOTP
            {
                Email = emailClean,
                MaOTP = otp,
                ThoiGianHetHan = DateTime.Now.AddMinutes(10),
                DaSuDung = false,
                NgayTao = DateTime.Now
            };
            db.XacThucOTPs.Add(otpEntity);
            db.SaveChanges();

            // Send via Gmail SMTP
            string sendError;
            bool sent = EmailService.SendOtpEmail(emailClean, otp, out sendError);
            if (!sent)
            {
                ModelState.AddModelError("", "Không thể gửi email OTP (Lỗi: " + sendError + "). Vui lòng thử lại sau.");
                return View(model);
            }

            TempData["SuccessMessage"] = "Mã xác thực OTP đã được gửi đến email " + emailClean + ". Vui lòng kiểm tra hộp thư (kể cả mục Spam).";
            return RedirectToAction("VerifyOtp", new { email = emailClean });
        }

        // GET: Account/VerifyOtp
        public ActionResult VerifyOtp(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction("ForgotPassword");
            }
            return View(new VerifyOtpViewModel { Email = email.Trim() });
        }

        // POST: Account/VerifyOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string emailClean = (model.Email ?? "").Trim().ToLower();
            string otpInput = (model.MaOTP ?? "").Trim();

            var otpRecord = db.XacThucOTPs
                .Where(x => x.Email.ToLower() == emailClean && !x.DaSuDung)
                .OrderByDescending(x => x.NgayTao)
                .FirstOrDefault();

            if (otpRecord == null || otpRecord.MaOTP != otpInput)
            {
                ModelState.AddModelError("MaOTP", "Mã xác thực OTP không chính xác. Vui lòng kiểm tra lại.");
                return View(model);
            }

            if (otpRecord.ThoiGianHetHan < DateTime.Now)
            {
                ModelState.AddModelError("MaOTP", "Mã OTP đã hết hạn (quá 10 phút). Vui lòng yêu cầu cấp lại mã mới.");
                return View(model);
            }

            // Mark OTP as used
            otpRecord.DaSuDung = true;
            db.SaveChanges();

            // Authorize password reset session
            Session["ResetPassword_Email"] = emailClean;
            Session["ResetPassword_Verified"] = true;

            TempData["SuccessMessage"] = "Xác thực OTP thành công! Vui lòng nhập mật khẩu mới.";
            return RedirectToAction("ResetPassword");
        }

        // GET: Account/ResetPassword
        public ActionResult ResetPassword()
        {
            if (Session["ResetPassword_Verified"] == null || (bool)Session["ResetPassword_Verified"] != true)
            {
                TempData["ErrorMessage"] = "Phiên xác thực đã hết hạn hoặc không hợp lệ. Vui lòng thực hiện lại từ đầu.";
                return RedirectToAction("ForgotPassword");
            }

            string email = Session["ResetPassword_Email"] as string;
            return View(new ResetPasswordViewModel { Email = email });
        }

        // POST: Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(ResetPasswordViewModel model)
        {
            if (Session["ResetPassword_Verified"] == null || (bool)Session["ResetPassword_Verified"] != true)
            {
                TempData["ErrorMessage"] = "Phiên xác thực đã hết hạn hoặc không hợp lệ. Vui lòng thực hiện lại từ đầu.";
                return RedirectToAction("ForgotPassword");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string emailClean = (model.Email ?? "").Trim().ToLower();
            string newPasswordHash = PasswordHasher.HashPassword(model.MatKhauMoi);

            // Update password in all matching accounts, customers, employees
            var accounts = db.TaiKhoans.Where(t => t.Email != null && t.Email.ToLower() == emailClean).ToList();

            var khs = db.KhachHangs.Where(k => k.Email != null && k.Email.ToLower() == emailClean).ToList();
            foreach (var kh in khs)
            {
                kh.MatKhau = newPasswordHash;
                var relatedTks = db.TaiKhoans.Where(t => t.MaKhachHang == kh.MaKhachHang).ToList();
                foreach (var r in relatedTks)
                {
                    if (!accounts.Contains(r)) accounts.Add(r);
                }
            }

            var nvs = db.NhanViens.Where(n => n.Email != null && n.Email.ToLower() == emailClean).ToList();
            foreach (var nv in nvs)
            {
                nv.MatKhau = newPasswordHash;
                var relatedTks = db.TaiKhoans.Where(t => t.MaNhanVien == nv.MaNhanVien).ToList();
                foreach (var r in relatedTks)
                {
                    if (!accounts.Contains(r)) accounts.Add(r);
                }
            }

            if (!accounts.Any() && !khs.Any())
            {
                ModelState.AddModelError("", "Không tìm thấy tài khoản tương ứng với email này.");
                return View(model);
            }

            foreach (var acc in accounts)
            {
                acc.MatKhau = newPasswordHash;
            }

            db.SaveChanges();

            // Clear reset session
            Session.Remove("ResetPassword_Email");
            Session.Remove("ResetPassword_Verified");

            TempData["SuccessMessage"] = "Khôi phục mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới ngay bây giờ.";
            return RedirectToAction("Login");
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
