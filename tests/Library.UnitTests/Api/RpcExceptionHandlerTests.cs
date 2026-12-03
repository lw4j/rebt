using Grpc.Core;
using Library.Api.ErrorHandling;
using Microsoft.AspNetCore.Http;

namespace Library.UnitTests.Api;

public class RpcExceptionHandlerTests
{
    [Theory]
    [InlineData(StatusCode.InvalidArgument, StatusCodes.Status400BadRequest)]
    [InlineData(StatusCode.OutOfRange, StatusCodes.Status400BadRequest)]
    [InlineData(StatusCode.FailedPrecondition, StatusCodes.Status400BadRequest)]
    [InlineData(StatusCode.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(StatusCode.Cancelled, StatusCodes.Status499ClientClosedRequest)]
    [InlineData(StatusCode.Unavailable, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(StatusCode.DeadlineExceeded, StatusCodes.Status504GatewayTimeout)]
    [InlineData(StatusCode.Internal, StatusCodes.Status502BadGateway)]
    [InlineData(StatusCode.Unknown, StatusCodes.Status502BadGateway)]
    public void ToHttpStatusCode_MapsGrpcStatus(StatusCode grpcStatus, int expectedHttpStatus)
    {
        Assert.Equal(expectedHttpStatus, RpcExceptionHandler.ToHttpStatusCode(grpcStatus));
    }
}
