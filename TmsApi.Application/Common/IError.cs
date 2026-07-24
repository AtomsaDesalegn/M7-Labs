namespace TmsApi.Application.Common;

public interface IError
{
    string Message { get; }
    string? Code { get; }
}