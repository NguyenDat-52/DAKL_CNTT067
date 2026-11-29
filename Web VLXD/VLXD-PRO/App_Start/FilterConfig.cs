using System.Web;
using System.Web.Mvc;

namespace VLXD_PRO
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new VLXD_PRO.Security.TabSessionFilter());
        }
    }
}
