using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using  TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;

namespace  TmsApi.Api.Controllers;
[ApiController]
[Route("api/[controller]")]
public class CertificatesController(TmsDbContext context) : ControllerBase
{
    // GET: api/certificates
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Certificate>>> GetCertificates()
    {
        return await context.Certificates
            .Include(c => c.Student)
            .Include(c => c.Course)
            .ToListAsync();
    }
}