using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Web.Http;
using VLXD_PRO.Models;

namespace VLXD_PRO.Controllers.Api
{
    /// <summary>
    /// Endpoint giám sát độ sẵn sàng hệ thống (>= 99.5% Availability SLA) và thời gian phản hồi CSDL (< 1.5s).
    /// </summary>
    [RoutePrefix("api/health")]
    public class HealthApiController : ApiController
    {
        private static readonly DateTime AppStartedUtc = DateTime.UtcNow;

        [HttpGet]
        [Route("")]
        [AllowAnonymous]
        public IHttpActionResult CheckHealth()
        {
            var sw = Stopwatch.StartNew();
            try
            {
                using (var db = new VLXDContext())
                {
                    db.Database.CommandTimeout = 5;
                    int activeProducts = db.SanPhams.AsNoTracking().Count(p => p.TrangThai);
                    sw.Stop();

                    return Ok(new
                    {
                        status = "Healthy",
                        database = "Connected",
                        activeProducts = activeProducts,
                        latencyMs = sw.ElapsedMilliseconds,
                        withinSlaTarget = sw.ElapsedMilliseconds < 1500,
                        uptimeSeconds = Math.Round((DateTime.UtcNow - AppStartedUtc).TotalSeconds, 0),
                        timestampUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                return Content(HttpStatusCode.ServiceUnavailable, new
                {
                    status = "Unhealthy",
                    database = "Disconnected",
                    error = ex.Message,
                    latencyMs = sw.ElapsedMilliseconds,
                    timestampUtc = DateTime.UtcNow
                });
            }
        }
    }
}
