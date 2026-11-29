using System;
using System.Net;
using System.Net.Mail;

namespace VLXD_PRO.Services
{
    public static class EmailService
    {
        private const string SmtpHost = "smtp.gmail.com";
        private const int SmtpPort = 587;
        private const string SmtpUser = "nguyendat522k5@gmail.com";
        private const string SmtpPass = "wbgm shkb kqrv djqp";
        private const string SenderDisplayName = "VLXD-PRO Vật Liệu Xây Dựng";

        public static bool SendOtpEmail(string recipientEmail, string otpCode, out string errorMessage)
        {
            errorMessage = null;
            try
            {
                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(SmtpUser, SenderDisplayName);
                    mail.To.Add(recipientEmail);
                    mail.Subject = "[VLXD-PRO] Mã OTP xác thực khôi phục mật khẩu";
                    mail.IsBodyHtml = true;

                    mail.Body = $@"
<div style=""font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 12px rgba(0,0,0,0.08);"">
    <div style=""background: #0f172a; padding: 24px; text-align: center;"">
        <h1 style=""color: #f59e0b; margin: 0; font-size: 24px; font-weight: 800; letter-spacing: 1px;"">VLXD-PRO</h1>
        <p style=""color: #94a3b8; margin: 6px 0 0 0; font-size: 13px;"">Hệ thống Quản lý Cửa hàng Vật liệu Xây dựng</p>
    </div>
    <div style=""padding: 32px 24px;"">
        <h2 style=""color: #1e293b; margin-top: 0; font-size: 20px; font-weight: 700;"">Khôi phục mật khẩu tài khoản</h2>
        <p style=""color: #475569; font-size: 14px; line-height: 1.6;"">
            Xin chào bạn,<br/>
            Chúng tôi đã nhận được yêu cầu cấp lại mật khẩu cho tài khoản liên kết với email <strong>{recipientEmail}</strong>.
            Dưới đây là mã xác thực OTP của bạn:
        </p>
        <div style=""margin: 28px 0; text-align: center;"">
            <div style=""display: inline-block; background: #fef3c7; border: 2px dashed #f59e0b; border-radius: 10px; padding: 14px 32px;"">
                <span style=""font-family: 'Courier New', monospace; font-size: 34px; font-weight: 800; color: #b45309; letter-spacing: 8px;"">{otpCode}</span>
            </div>
            <p style=""color: #dc2626; font-size: 13px; font-weight: 600; margin-top: 10px;"">
                <i style=""font-style: normal;"">⏱</i> Mã OTP có hiệu lực trong vòng <strong>10 phút</strong>.
            </p>
        </div>
        <p style=""color: #64748b; font-size: 13px; line-height: 1.5;"">
            <strong>Lưu ý bảo mật:</strong> Tuyệt đối không chia sẻ mã này cho bất kỳ ai, kể cả nhân viên hỗ trợ của VLXD-PRO. Nếu bạn không yêu cầu hành động này, vui lòng bỏ qua email hoặc liên hệ với chúng tôi ngay lập tức.
        </p>
    </div>
    <div style=""background: #f8fafc; padding: 16px 24px; text-align: center; border-top: 1px solid #e2e8f0; color: #94a3b8; font-size: 12px;"">
        &copy; {DateTime.Now.Year} VLXD-PRO. Hotline hỗ trợ: 1900 6868 - 0908.123.456
    </div>
</div>";

                    using (var client = new SmtpClient(SmtpHost, SmtpPort))
                    {
                        client.EnableSsl = true;
                        client.DeliveryMethod = SmtpDeliveryMethod.Network;
                        client.UseDefaultCredentials = false;
                        client.Credentials = new NetworkCredential(SmtpUser, SmtpPass);
                        client.Send(mail);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
