using System.Web.Mvc;

namespace VLXD_PRO.Security
{
    public class TabSessionFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            TabSessionManager.SyncSessionForTab(filterContext.HttpContext);

            var currentTk = TabSessionManager.GetCurrentTaiKhoan(filterContext.HttpContext);
            if (currentTk != null && !string.IsNullOrEmpty(currentTk.TenDangNhap))
            {
                UserPresenceManager.Heartbeat(currentTk.TenDangNhap);
            }

            base.OnActionExecuting(filterContext);
        }
    }
}
