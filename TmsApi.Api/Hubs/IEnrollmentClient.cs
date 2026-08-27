namespace TmsApi.Api.Hubs;

public interface IEnrollmentClient
{
    Task ReceiveEnrollmentStatusUpdated(string enrollmentId, string status);
}