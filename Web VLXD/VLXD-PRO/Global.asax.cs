using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace VLXD_PRO
{
    public class WebApiApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            // Tối ưu hóa ThreadPool & ServicePoint cho >= 500 người dùng đồng thời (High Concurrency)
            ServicePointManager.DefaultConnectionLimit = 512;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ThreadPool.GetMinThreads(out int minWorker, out int minIocp);
            if (minWorker < 250 || minIocp < 250)
            {
                ThreadPool.SetMinThreads(Math.Max(minWorker, 250), Math.Max(minIocp, 250));
            }

            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            // Làm nóng EF6 EDMX & SQL Connection Pool ngầm khi khởi động AppPool để request đầu tiên < 1.5s
            Task.Run(() =>
            {
                try
                {
                    using (var db = new Models.VLXDContext())
                    {
                        db.Database.SqlQuery<int>("SELECT 1").FirstOrDefault();
                        db.DanhMucs.AsNoTracking().Count();
                    }
                }
                catch
                {
                    // Bỏ qua nếu DB tạm thời chưa sẵn sàng lúc khởi động IIS
                }
            });
        }
    }
}
