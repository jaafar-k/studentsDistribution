using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Resources;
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
        public async Task<MyResponse<Distribution>> GetByIdAsync(int id, CancellationToken cancellationToken)
            => MyResponse.Success(await _distributions.GetByIdAsync(id, cancellationToken), Messages.Get("LoadedDistribution"));

        [HttpPut("{id}/seats")]
        public async Task<MyResponse<List<int?>>> PutSeatsAsync(int id, List<int?> seats, CancellationToken cancellationToken)
            => MyResponse.Success(await _distributions.SaveSeatsAsync(id, seats, cancellationToken), Messages.Get("SavedSeats"));

        [HttpDelete("{id}/seats")]
        public async Task<MyResponse<bool>> ResetSeatsAsync(int id, CancellationToken cancellationToken)
        {
            await _distributions.ResetSeatsAsync(id, cancellationToken);
            return MyResponse.Success(true, Messages.Get("ResetSeating"));
        }

        [HttpGet("subject/{subjectId}")]
        public async Task<MyResponse<List<DistributionViewModel>>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
            => MyResponse.Success(await _distributions.GetChartsBySubjectIdAsync(subjectId, cancellationToken), Messages.Get("LoadedDistributions"));

        //[HttpGet("{subjectId}")]
        //public async Task<List<Distribution>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
        //    => await _distributions.GetBySubjectIdAsync(subjectId, cancellationToken);

        [HttpPost("all")]
        public async Task<MyResponse<int>> PostAllAsync(CancellationToken cancellationToken)
        {
            var count = await _distributions.DistributeAllAsync(cancellationToken);
            return MyResponse.Success(count, Messages.Get("DistributedSubjects", count));
        }

        [HttpPost("{subjectId}")]
        public async Task<MyResponse<List<Distribution>>> PostAsync(int subjectId, CancellationToken cancellationToken) 
            => MyResponse.Success(await _distributions.DistrubuteAsync(subjectId, cancellationToken), Messages.Get("DistributedStudents"));
    }
}
