using Grpc.Core;
using Library.Service.Grpc;
using Library.Service.Insights;
using Microsoft.Extensions.Logging.Abstractions;

namespace Library.UnitTests.Service;

public class ExceptionMappingInterceptorTests
{
    private readonly ExceptionMappingInterceptor _interceptor = new(NullLogger<ExceptionMappingInterceptor>.Instance);

    [Fact]
    public async Task PassesThroughSuccessfulResponse()
    {
        var response = await _interceptor.UnaryServerHandler<string, string>(
            "request", new TestServerCallContext(), (req, _) => Task.FromResult(req + "-ok"));

        Assert.Equal("request-ok", response);
    }

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task MapsDomainExceptionsToStatusCodes(Exception thrown, StatusCode expected)
    {
        var ex = await Assert.ThrowsAsync<RpcException>(() => _interceptor.UnaryServerHandler<string, string>(
            "request", new TestServerCallContext(), (_, _) => throw thrown));

        Assert.Equal(expected, ex.StatusCode);
    }

    [Fact]
    public async Task HidesDetailsOfUnexpectedExceptions()
    {
        var ex = await Assert.ThrowsAsync<RpcException>(() => _interceptor.UnaryServerHandler<string, string>(
            "request", new TestServerCallContext(), (_, _) => throw new InvalidOperationException("secret")));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.DoesNotContain("secret", ex.Status.Detail);
    }

    [Fact]
    public async Task RethrowsRpcExceptionUnchanged()
    {
        var original = new RpcException(new Status(StatusCode.PermissionDenied, "nope"));

        var ex = await Assert.ThrowsAsync<RpcException>(() => _interceptor.UnaryServerHandler<string, string>(
            "request", new TestServerCallContext(), (_, _) => throw original));

        Assert.Same(original, ex);
    }

    public static TheoryData<Exception, StatusCode> MappedExceptions => new()
    {
        { new NotFoundException("missing"), StatusCode.NotFound },
        { new InvalidQueryException("bad"), StatusCode.InvalidArgument },
    };
}
