using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace TmsApi.Api.Controllers.V2;

[ApiController]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/transcripts")]
public class TranscriptsController : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("transcripts")]
    public async Task<IActionResult> RequestTranscript([FromBody] TranscriptRequest request, CancellationToken ct)
    {
        // Simulate processing delay so queued requests hold their spot long enough to trigger 429s on limit excess
        await Task.Delay(1000, ct);
        return Ok(new { message = "Transcript request received.", studentId = request.StudentId });
    }
}

public record TranscriptRequest(int StudentId);