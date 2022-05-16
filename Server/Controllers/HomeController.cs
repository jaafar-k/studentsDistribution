using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HomeController : ControllerBase
    {
        private readonly SubjectService _subjects;
        public HomeController(SubjectService subject) => _subjects = subject;
    }
}
