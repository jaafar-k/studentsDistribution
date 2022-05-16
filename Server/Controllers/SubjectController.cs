using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubjectController : ControllerBase
    {
        private readonly SubjectService _subjects;

        public SubjectController(SubjectService subjects)
        {
            _subjects = subjects;
        }

        [HttpGet]
        public async Task<IList<Subject>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _subjects.GetAll(cancellationToken);

        }

        [HttpGet("{id}")]
        public async Task DistributeStudents(int subjectId, CancellationToken cancellationToken)
        {
            await _subjects.DistrubuteAsync(subjectId, cancellationToken);
        }
    }
}
