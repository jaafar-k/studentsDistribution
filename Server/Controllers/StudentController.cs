using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using System.Runtime.CompilerServices;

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
        public IEnumerable<Student> GetAllAsync()
            => _students.GetAllAsync();
        
        [HttpGet("{id}")]
        public async Task<Student> GetAllAsync(int id, CancellationToken cancellationToken)
            => await _students.GetByIdAsync(id, cancellationToken);
    }
}