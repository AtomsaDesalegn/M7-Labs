using TmsApi.Application.Transcripts;

namespace TmsApi.Infrastructure.Transcripts;

public interface ITranscriptStatusStore
{
    Task<TranscriptStatus> CreateAsync(string reportId, int StudentId, CancellationToken ct);

    Task MarkProcessingAsync(string reportId, CancellationToken ct);

    Task MarkReadAsync(string reportId, string DownloadUrl, CancellationToken ct);

    Task MarkFailedAsync(string reportId, string error, CancellationToken ct);

    Task<TranscriptStatus?> GetAsync(string reportId, CancellationToken ct);

    //Idempotency
    Task<string?> GetReportIdForIdempotencyKeyAsync(string idemptencyKey, CancellationToken ct);

    Task LinkIdempotencyKeyAsync(string idemptencyKey, string reportId, CancellationToken ct);
    Task MarkReadyAsync(string reportId, string downloadUrl, CancellationToken ct);
}