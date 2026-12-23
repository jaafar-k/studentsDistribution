using Microsoft.AspNetCore.Mvc;

using StudentsDistribution.Server.Resources;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly DashboardService _dashboard;

        public DashboardController(DashboardService dashboard)
            => _dashboard = dashboard;

        [HttpGet]
        public async Task<MyResponse<DashboardViewModel>> GetAsync(CancellationToken cancellationToken)
            => MyResponse.Success(await _dashboard.GetAsync(cancellationToken), Messages.Get("LoadedDashboard"));
    }
}
