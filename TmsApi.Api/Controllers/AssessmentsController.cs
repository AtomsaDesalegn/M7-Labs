using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Infrastructure.Persistence;
using  TmsApi.Domain.Entities;

namespace  TmsApi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssessmentsController(TmsDbContext context) : ControllerBase
{
    // GET: api/assessments
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Assessment>>> GetAssessments()
    {
        return await context.Assessments.Include(a => a.Course).ToListAsync();
    }
}