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

        //[HttpGet]
        //public IEnumerable<Room> GetAll()
        //{
        //    _subjects.Distrubute();
        //}

        [HttpGet("{id}")]
        public async Task DistributeStudents(int id)
        {
            await _subjects.Distrubute(id);
        }

    }
}
