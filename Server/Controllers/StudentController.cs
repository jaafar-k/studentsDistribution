using Microsoft.AspNetCore.Mvc;

using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentController : ControllerBase
    {
        private readonly StudentService _students;

        public StudentController(StudentService students)
            => _students = students;

        [HttpGet]
        public MyResponse<IEnumerable<Student>> GetAllAsync()
            => MyResponse.Success(_students.GetAllAsync(), "Loaded Students");
        
        [HttpGet("{id}")]
        public async Task<MyResponse<Student>> GetAllAsync(int id, CancellationToken cancellationToken)
            => MyResponse.Success(await _students.GetByIdAsync(id, cancellationToken), "Loaded Student");
    }
}