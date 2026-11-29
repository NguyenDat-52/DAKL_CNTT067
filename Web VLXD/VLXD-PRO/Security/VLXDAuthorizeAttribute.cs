using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using VLXD_PRO.Models;

namespace VLXD_PRO.Security
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = true)]
    public class VLXDAuthorizeAttribute : AuthorizeAttribute
    {
        public new string Roles { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var taiKhoan = TabSessionManager.GetCurrentTaiKhoan(httpContext);
            if (taiKhoan == null || !taiKhoan.TrangThai)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(Roles))
            {
                return true;
            }

            var allowedRoles = Roles.Split(',').Select(r => r.Trim()).ToList();
            string userRole = taiKhoan.VaiTro ?? "";

            return allowedRoles.Any(r => RoleConstants.MatchesRole(userRole, r));
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var taiKhoan = TabSessionManager.GetCurrentTaiKhoan(filterContext.HttpContext);
            if (taiKhoan == null)
            {
                if (filterContext.HttpContext.Request.IsAjaxRequest())
                {
                    filterContext.HttpContext.Response.StatusCode = 401;
                    filterContext.Result = new JsonResult
                    {
                        Data = new { success = false, message = "Phiên làm việc đã hết hạn hoặc bạn chưa đăng nhập.", redirectUrl = "/Account/Login" },
                        JsonRequestBehavior = JsonRequestBehavior.AllowGet
                    };
                    return;
                }

                // Not logged in -> Redirect to Login
                string returnUrl = filterContext.HttpContext.Request.RawUrl;
                filterContext.Result = new RedirectToRouteResult(new System.Web.Routing.RouteValueDictionary
                {
                    { "area", "" },
                    { "controller", "Account" },
                    { "action", "Login" },
                    { "returnUrl", returnUrl }
                });
            }
            else
            {
                // Logged in but insufficient role -> 403 Forbidden
                filterContext.HttpContext.Response.StatusCode = 403;
                filterContext.HttpContext.Response.TrySkipIisCustomErrors = true;
                if (filterContext.HttpContext.Request.IsAjaxRequest())
                {
                    filterContext.Result = new JsonResult
                    {
                        Data = new { success = false, message = "Bạn không có quyền truy cập vào chức năng hoặc khu vực này (403 Forbidden)." },
                        JsonRequestBehavior = JsonRequestBehavior.AllowGet
                    };
                    return;
                }

                filterContext.Result = new ViewResult
                {
                    ViewName = "~/Views/Shared/Forbidden.cshtml"
                };
            }
        }
    }
}
