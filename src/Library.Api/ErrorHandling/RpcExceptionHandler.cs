using Grpc.Core;
using Microsoft.AspNetCore.Diagnostics;

namespace Library.Api.ErrorHandling;

/// <summary>
/// Converts gRPC errors from the service layer into RFC 7807 problem details. The service's error text is only
/// logged; clients get a fixed public message so internal wording never leaks through the API.
/// </summary>
public sealed class RpcExceptionHandler(IProblemDetailsService problemDetails, ILogger<RpcExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RpcException rpcException)
        {
            return false;
        }

        var statusCode = ToHttpStatusCode(rpcException.StatusCode);
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(rpcException, "Service layer call failed with {GrpcStatus}: {GrpcDetail}",
                rpcException.StatusCode, rpcException.Status.Detail);
        }
        else
        {
            logger.LogInformation("Service layer rejected request with {GrpcStatus}: {GrpcDetail}",
                rpcException.StatusCode, rpcException.Status.Detail);
        }

        httpContext.Response.StatusCode = statusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = statusCode,
                Detail = PublicDetail(statusCode),
            },
        });
    }

    private static string? PublicDetail(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "The request is invalid. Check the query parameters.",
        StatusCodes.Status404NotFound => "The requested resource was not found.",
        _ => null,
    };

    public static int ToHttpStatusCode(StatusCode statusCode) => statusCode switch
    {
        StatusCode.InvalidArgument or StatusCode.OutOfRange or StatusCode.FailedPrecondition =>
            StatusCodes.Status400BadRequest,
        StatusCode.NotFound => StatusCodes.Status404NotFound,
        StatusCode.Cancelled => StatusCodes.Status499ClientClosedRequest,
        StatusCode.Unavailable => StatusCodes.Status503ServiceUnavailable,
        StatusCode.DeadlineExceeded => StatusCodes.Status504GatewayTimeout,
        _ => StatusCodes.Status502BadGateway,
    };
}
