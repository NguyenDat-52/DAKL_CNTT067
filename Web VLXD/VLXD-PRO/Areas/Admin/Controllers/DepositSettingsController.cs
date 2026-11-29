using System;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;
using VLXD_PRO.Services;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = RoleConstants.Admin)]
    public class DepositSettingsController : Controller
    {
        // GET: Admin/DepositSettings
        [HttpGet]
        public ActionResult Index()
        {
            var settings = DepositSettingsService.GetSettings();
            return View(settings);
        }

        // POST: Admin/DepositSettings/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save(DepositSettings model)
        {
            if (model.MinOrderAmount <= 0)
            {
                ModelState.AddModelError("MinOrderAmount", "Ngưỡng tiền đơn hàng tối thiểu phải lớn hơn 0 và không được bắt đầu bằng số 0.");
            }

            if (model.DepositPercent < 1 || model.DepositPercent > 100)
            {
                ModelState.AddModelError("DepositPercent", "Tỷ lệ đặt cọc (%) phải nằm trong khoảng từ 1% đến 100%.");
            }

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            var currentTk = TabSessionManager.GetCurrentTaiKhoan(HttpContext);
            var currentNv = TabSessionManager.GetCurrentNhanVien(HttpContext);
            string adminName = currentNv?.HoTen ?? currentTk?.TenDangNhap ?? "Quản trị viên";
            model.UpdatedBy = adminName;

            bool ok = DepositSettingsService.SaveSettings(model, out string error);
            if (!ok)
            {
                TempData["ErrorMessage"] = error;
                return View("Index", model);
            }

            TempData["SuccessMessage"] = "Đã lưu cài đặt chính sách đặt cọc tự động thành công!";
            return RedirectToAction("Index");
        }
    }
}
