using Microsoft.AspNetCore.Mvc;
using TmsApi.Application.Common;

namespace TmsApi.Api.Extensions;
// Ensure this matches the namespace of where you create the file

public static class ErrorExtensions
{
    public static ActionResult ToProblemDetails(this IError error)
    {
        return new BadRequestObjectResult(new { message = error.Message });
    }
}