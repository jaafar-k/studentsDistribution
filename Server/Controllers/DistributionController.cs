using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DistributionController : ControllerBase
    {
        private readonly DistributionService _distributions;

        public DistributionController(DistributionService distributions) 
            => _distributions = distributions;

        [HttpGet]
        public async Task<List<Distribution>> GetAsync(CancellationToken cancellationToken) 
            => await _distributions.GetAllAsync(cancellationToken);

        [HttpGet("{id}")]
        public async Task<Distribution> GetByIdAsync(int id, CancellationToken cancellationToken)
            => await _distributions.GetByIdAsync(id, cancellationToken);

        //[HttpGet("{subjectId}")]
        //public async Task<List<Distribution>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
        //    => await _distributions.GetBySubjectIdAsync(subjectId, cancellationToken);

        [HttpPost("{subjectId}")]
        public async Task<MyResponse<List<Distribution>>> PostAsync(int subjectId, CancellationToken cancellationToken) 
            => MyResponse.Success(await _distributions.DistrubuteAsync(subjectId, cancellationToken), "Distributed students");
    }
}
