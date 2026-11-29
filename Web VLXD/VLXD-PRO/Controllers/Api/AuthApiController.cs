using System;
using System.Linq;
using System.Web.Http;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Controllers.Api
{
    [RoutePrefix("api/auth")]
    public class AuthApiController : ApiController
    {
        private VLXDContext db = new VLXDContext();

        public class LoginApiRequest
        {
            public string TenDangNhap { get; set; }
            public string MatKhau { get; set; }
        }

        public class RegisterApiRequest
        {
            public string HoTen { get; set; }
            public string TenDangNhap { get; set; }
            public string MatKhau { get; set; }
            public string Email { get; set; }
            public string SoDienThoai { get; set; }
            public string DiaChi { get; set; }
        }

        public class ChangePasswordApiRequest
        {
            public int MaTaiKhoan { get; set; }
            public string MatKhauHienTai { get; set; }
            public string MatKhauMoi { get; set; }
        }

        public class UpdateProfileApiRequest
        {
            public int CustomerId { get; set; }
            public string HoTen { get; set; }
            public string SoDienThoai { get; set; }
            public string DiaChi { get; set; }
            public string Email { get; set; }
        }

        // GET: api/auth/profile?customerId=1
        [HttpGet]
        [Route("profile")]
        public IHttpActionResult GetProfile(int? customerId = null, int? userId = null)
        {
            KhachHang kh = null;
            TaiKhoan tk = null;

            if (customerId.HasValue && customerId.Value > 0)
            {
                kh = db.KhachHangs.Find(customerId.Value);
                if (kh != null)
                {
                    tk = db.TaiKhoans.FirstOrDefault(t => t.MaKhachHang == kh.MaKhachHang);
                }
            }
            else if (userId.HasValue && userId.Value > 0)
            {
                tk = db.TaiKhoans.Find(userId.Value);
                if (tk != null && tk.MaKhachHang.HasValue)
                {
                    kh = db.KhachHangs.Find(tk.MaKhachHang.Value);
                }
            }

            if (kh == null)
            {
                return NotFound();
            }

            int orderCount = db.DonHangs.Count(d => d.MaKhachHang == kh.MaKhachHang);

            return Ok(new
            {
                maKhachHang = kh.MaKhachHang,
                maTaiKhoan = tk != null ? (int?)tk.MaTaiKhoan : null,
                tenDangNhap = tk != null ? tk.TenDangNhap : "",
                hoTen = kh.HoTen,
                soDienThoai = kh.SoDienThoai,
                diaChi = kh.DiaChi,
                email = kh.Email,
                ngayTao = kh.NgayTao,
                tongDonHang = orderCount
            });
        }

        // POST: api/auth/profile
        [HttpPost]
        [Route("profile")]
        public IHttpActionResult UpdateProfile([FromBody] UpdateProfileApiRequest req)
        {
            if (req == null || req.CustomerId <= 0)
            {
                return BadRequest("Thông tin khách hàng không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(req.HoTen) || string.IsNullOrWhiteSpace(req.SoDienThoai))
            {
                return BadRequest("Họ tên và số điện thoại không được để trống.");
            }

            var kh = db.KhachHangs.Find(req.CustomerId);
            if (kh == null)
            {
                return NotFound();
            }

            kh.HoTen = req.HoTen.Trim();
            kh.SoDienThoai = req.SoDienThoai.Trim();
            kh.DiaChi = req.DiaChi != null ? req.DiaChi.Trim() : "";
            kh.Email = req.Email != null ? req.Email.Trim() : "";

            var tk = db.TaiKhoans.FirstOrDefault(t => t.MaKhachHang == kh.MaKhachHang);
            if (tk != null && !string.IsNullOrWhiteSpace(kh.Email))
            {
                tk.Email = kh.Email;
            }

            db.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Cập nhật thông tin cá nhân thành công!",
                user = new
                {
                    maKhachHang = kh.MaKhachHang,
                    maTaiKhoan = tk != null ? (int?)tk.MaTaiKhoan : null,
                    tenDangNhap = tk != null ? tk.TenDangNhap : "",
                    hoTen = kh.HoTen,
                    soDienThoai = kh.SoDienThoai,
                    diaChi = kh.DiaChi,
                    email = kh.Email
                }
            });
        }

        // POST: api/auth/login
        [HttpPost]
        [Route("login")]
        public IHttpActionResult Login([FromBody] LoginApiRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TenDangNhap) || string.IsNullOrWhiteSpace(req.MatKhau))
            {
                return BadRequest("Tên đăng nhập và mật khẩu không được rỗng.");
            }

            var tk = db.TaiKhoans.FirstOrDefault(t => t.TenDangNhap == req.TenDangNhap);
            if (tk == null || !PasswordHasher.VerifyPassword(req.MatKhau, tk.MatKhau))
            {
                return Unauthorized();
            }

            if (!tk.TrangThai)
            {
                return BadRequest("Tài khoản của bạn đã bị khóa.");
            }

            string fullName = tk.TenDangNhap;
            string phone = "";
            string address = "";

            if (tk.MaKhachHang.HasValue)
            {
                var kh = db.KhachHangs.Find(tk.MaKhachHang.Value);
                if (kh != null) { fullName = kh.HoTen; phone = kh.SoDienThoai; address = kh.DiaChi; }
            }
            else if (tk.MaNhanVien.HasValue)
            {
                var nv = db.NhanViens.Find(tk.MaNhanVien.Value);
                if (nv != null) { fullName = nv.HoTen; phone = nv.SoDienThoai; }
            }

            return Ok(new
            {
                success = true,
                message = "Đăng nhập thành công!",
                token = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(tk.TenDangNhap + ":" + tk.VaiTro)),
                user = new
                {
                    maTaiKhoan = tk.MaTaiKhoan,
                    tenDangNhap = tk.TenDangNhap,
                    email = tk.Email,
                    vaiTro = tk.VaiTro,
                    hoTen = fullName,
                    soDienThoai = phone,
                    diaChi = address,
                    maKhachHang = tk.MaKhachHang,
                    maNhanVien = tk.MaNhanVien
                }
            });
        }

        // POST: api/auth/register
        [HttpPost]
        [Route("register")]
        public IHttpActionResult Register([FromBody] RegisterApiRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TenDangNhap) || string.IsNullOrWhiteSpace(req.MatKhau) || string.IsNullOrWhiteSpace(req.SoDienThoai))
            {
                return BadRequest("Thông tin đăng ký không hợp lệ.");
            }

            if (db.TaiKhoans.Any(t => t.TenDangNhap.Equals(req.TenDangNhap, StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest("Tên đăng nhập đã tồn tại.");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var kh = new KhachHang
                    {
                        HoTen = req.HoTen,
                        SoDienThoai = req.SoDienThoai,
                        Email = req.Email,
                        DiaChi = req.DiaChi,
                        MatKhau = PasswordHasher.HashPassword(req.MatKhau),
                        NgayTao = DateTime.Now,
                        TrangThai = true
                    };
                    db.KhachHangs.Add(kh);
                    db.SaveChanges();

                    var tk = new TaiKhoan
                    {
                        TenDangNhap = req.TenDangNhap.Trim(),
                        MatKhau = PasswordHasher.HashPassword(req.MatKhau),
                        Email = req.Email,
                        VaiTro = "CUSTOMER",
                        TrangThai = true,
                        MaKhachHang = kh.MaKhachHang,
                        NgayTao = DateTime.Now
                    };
                    db.TaiKhoans.Add(tk);
                    db.SaveChanges();

                    transaction.Commit();

                    return Ok(new { success = true, message = "Đăng ký thành công!", maTaiKhoan = tk.MaTaiKhoan });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return InternalServerError(ex);
                }
            }
        }

        // POST: api/auth/change-password
        [HttpPost]
        [Route("change-password")]
        public IHttpActionResult ChangePassword([FromBody] ChangePasswordApiRequest req)
        {
            if (req == null || req.MaTaiKhoan <= 0 || string.IsNullOrWhiteSpace(req.MatKhauHienTai) || string.IsNullOrWhiteSpace(req.MatKhauMoi))
            {
                return BadRequest("Dữ liệu đổi mật khẩu không hợp lệ.");
            }

            var tk = db.TaiKhoans.Find(req.MaTaiKhoan);
            if (tk == null || !PasswordHasher.VerifyPassword(req.MatKhauHienTai, tk.MatKhau))
            {
                return BadRequest("Mật khẩu hiện tại không chính xác.");
            }

            tk.MatKhau = PasswordHasher.HashPassword(req.MatKhauMoi);
            db.SaveChanges();

            return Ok(new { success = true, message = "Đổi mật khẩu thành công!" });
        }

        public class ForgotPasswordApiRequest
        {
            public string Email { get; set; }
        }

        public class VerifyOtpApiRequest
        {
            public string Email { get; set; }
            public string Otp { get; set; }
        }

        public class ResetPasswordApiRequest
        {
            public string Email { get; set; }
            public string Otp { get; set; }
            public string MatKhauMoi { get; set; }
        }

        // POST: api/auth/forgot-password
        [HttpPost]
        [Route("forgot-password")]
        public IHttpActionResult ForgotPassword([FromBody] ForgotPasswordApiRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Email))
            {
                return BadRequest("Vui lòng cung cấp địa chỉ email hợp lệ.");
            }

            string emailClean = req.Email.Trim().ToLower();
            bool exists = db.TaiKhoans.Any(t => t.Email != null && t.Email.ToLower() == emailClean)
                       || db.KhachHangs.Any(k => k.Email != null && k.Email.ToLower() == emailClean)
                       || db.NhanViens.Any(n => n.Email != null && n.Email.ToLower() == emailClean);

            if (!exists)
            {
                return BadRequest("Địa chỉ email này chưa được đăng ký trong hệ thống VLXD-PRO.");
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

            string sendError;
            bool sent = Services.EmailService.SendOtpEmail(emailClean, otp, out sendError);
            if (!sent)
            {
                return BadRequest("Không thể gửi email OTP (Lỗi: " + sendError + "). Vui lòng thử lại sau.");
            }

            return Ok(new
            {
                success = true,
                message = "Mã xác thực OTP đã được gửi đến email " + emailClean + ". Vui lòng kiểm tra hộp thư."
            });
        }

        // POST: api/auth/verify-otp
        [HttpPost]
        [Route("verify-otp")]
        public IHttpActionResult VerifyOtp([FromBody] VerifyOtpApiRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Otp))
            {
                return BadRequest("Vui lòng nhập đầy đủ email và mã OTP.");
            }

            string emailClean = req.Email.Trim().ToLower();
            string otpInput = req.Otp.Trim();

            var otpRecord = db.XacThucOTPs
                .Where(x => x.Email.ToLower() == emailClean && !x.DaSuDung)
                .OrderByDescending(x => x.NgayTao)
                .FirstOrDefault();

            if (otpRecord == null || otpRecord.MaOTP != otpInput)
            {
                return BadRequest("Mã xác thực OTP không chính xác. Vui lòng kiểm tra lại.");
            }

            if (otpRecord.ThoiGianHetHan < DateTime.Now)
            {
                return BadRequest("Mã OTP đã hết hạn (quá 10 phút). Vui lòng yêu cầu cấp lại mã mới.");
            }

            return Ok(new
            {
                success = true,
                message = "Xác thực OTP thành công!"
            });
        }

        // POST: api/auth/reset-password
        [HttpPost]
        [Route("reset-password")]
        public IHttpActionResult ResetPassword([FromBody] ResetPasswordApiRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Otp) || string.IsNullOrWhiteSpace(req.MatKhauMoi))
            {
                return BadRequest("Dữ liệu đặt lại mật khẩu không hợp lệ.");
            }

            string emailClean = req.Email.Trim().ToLower();
            string otpInput = req.Otp.Trim();

            var otpRecord = db.XacThucOTPs
                .Where(x => x.Email.ToLower() == emailClean && !x.DaSuDung)
                .OrderByDescending(x => x.NgayTao)
                .FirstOrDefault();

            if (otpRecord == null || otpRecord.MaOTP != otpInput)
            {
                return BadRequest("Mã xác thực OTP không chính xác.");
            }

            if (otpRecord.ThoiGianHetHan < DateTime.Now)
            {
                return BadRequest("Mã OTP đã hết hạn. Vui lòng yêu cầu gửi lại mã.");
            }

            otpRecord.DaSuDung = true;
            string newPasswordHash = PasswordHasher.HashPassword(req.MatKhauMoi);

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

            foreach (var acc in accounts)
            {
                acc.MatKhau = newPasswordHash;
            }

            db.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới."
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
