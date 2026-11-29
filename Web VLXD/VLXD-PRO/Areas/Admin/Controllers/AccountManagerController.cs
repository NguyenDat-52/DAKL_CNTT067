﻿using System;
using System.Linq;
using System.Web.Mvc;
using VLXD_PRO.Models;
using VLXD_PRO.Security;

namespace VLXD_PRO.Areas.Admin.Controllers
{
    [VLXDAuthorize(Roles = "ADMIN")]
    public class AccountManagerController : Controller
    {
        private VLXDContext db = new VLXDContext();

        // GET: Admin/AccountManager
        public ActionResult Index(string search, string role)
        {
            var query = db.TaiKhoans.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string kw = search.Trim();
                query = query.Where(t => t.TenDangNhap.Contains(kw) || t.Email.Contains(kw) ||
                    (t.KhachHang != null && t.KhachHang.HoTen.Contains(kw)) ||
                    (t.NhanVien != null && t.NhanVien.HoTen.Contains(kw)));
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                query = query.Where(t => t.VaiTro == role);
            }

            var list = query.OrderByDescending(t => t.NgayTao)
                .Select(t => new AccountListItemViewModel
                {
                    MaTaiKhoan = t.MaTaiKhoan,
                    TenDangNhap = t.TenDangNhap,
                    Email = t.Email,
                    VaiTro = t.VaiTro,
                    TrangThai = t.TrangThai,
                    HoTen = t.KhachHang != null ? t.KhachHang.HoTen : (t.NhanVien != null ? t.NhanVien.HoTen : "Admin Hệ Thống"),
                    SoDienThoai = t.KhachHang != null ? t.KhachHang.SoDienThoai : (t.NhanVien != null ? t.NhanVien.SoDienThoai : "---"),
                    NgayTao = t.NgayTao
                }).ToList();

            foreach (var item in list)
            {
                item.IsOnline = UserPresenceManager.IsUserOnline(item.TenDangNhap);
            }

            ViewBag.CurrentSearch = search;
            ViewBag.CurrentRole = role;
            return View(list);
        }

        // GET: Admin/AccountManager/CreateEmployee
        public ActionResult CreateEmployee()
        {
            return View(new CreateEmployeeViewModel());
        }

        // POST: Admin/AccountManager/CreateEmployee
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateEmployee(CreateEmployeeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (db.TaiKhoans.Any(t => t.TenDangNhap.Equals(model.TenDangNhap, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError("TenDangNhap", "Tên đăng nhập này đã tồn tại trong hệ thống.");
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.SoDienThoai) || !System.Text.RegularExpressions.Regex.IsMatch(model.SoDienThoai.Trim(), @"^[0-9]{10}$"))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại phải gồm đúng 10 chữ số (chỉ bao gồm số từ 0-9).");
                return View(model);
            }

            if (db.NhanViens.Any(n => n.SoDienThoai == model.SoDienThoai))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại này đã trùng với một nhân viên khác.");
                return View(model);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. Create NhanVien entity
                    var nv = new NhanVien
                    {
                        HoTen = model.HoTen,
                        ChucVu = model.ChucVu,
                        SoDienThoai = model.SoDienThoai,
                        Email = model.Email,
                        MatKhau = PasswordHasher.HashPassword(model.MatKhau),
                        TrangThai = true
                    };
                    db.NhanViens.Add(nv);
                    db.SaveChanges();

                    // 2. Create TaiKhoan entity with EMPLOYEE role
                    var tk = new TaiKhoan
                    {
                        TenDangNhap = model.TenDangNhap.Trim(),
                        MatKhau = PasswordHasher.HashPassword(model.MatKhau),
                        Email = model.Email,
                        VaiTro = "EMPLOYEE",
                        TrangThai = true,
                        MaNhanVien = nv.MaNhanVien,
                        NgayTao = DateTime.Now
                    };
                    db.TaiKhoans.Add(tk);
                    db.SaveChanges();

                    transaction.Commit();

                    TempData["SuccessMessage"] = "Đã tạo tài khoản Nhân viên thành công cho " + model.HoTen;
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Lỗi khi tạo tài khoản nhân viên: " + ex.Message);
                    return View(model);
                }
            }
        }

        // POST: Admin/AccountManager/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(int id)
        {
            var tk = db.TaiKhoans.Find(id);
            if (tk == null)
            {
                return HttpNotFound();
            }

            // Cannot lock self
            var currentSession = (TaiKhoan)Session["TaiKhoan"];
            if (currentSession != null && currentSession.MaTaiKhoan == id)
            {
                TempData["ErrorMessage"] = "Bạn không thể tự khóa tài khoản Admin đang đăng nhập của chính mình!";
                return RedirectToAction("Index");
            }

            tk.TrangThai = !tk.TrangThai;
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã " + (tk.TrangThai ? "mở khóa" : "khóa") + " tài khoản " + tk.TenDangNhap + " thành công.";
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
