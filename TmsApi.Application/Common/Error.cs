namespace TmsApi.Application.Common;

public record Error(string Message, string? Code = null) : IError;