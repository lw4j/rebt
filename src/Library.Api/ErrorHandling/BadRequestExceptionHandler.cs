using Microsoft.AspNetCore.Diagnostics;

namespace Library.Api.ErrorHandling;

/// <summary>
/// Converts request binding failures (missing or malformed parameters) into 400 problem details that name the
/// offending parameter. Requires <see cref="RouteHandlerOptions.ThrowOnBadRequest"/> so binding failures throw.
/// </summary>
public sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = badRequest.StatusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = badRequest.StatusCode,
                Detail = badRequest.Message,
            },
        });
    }
}
