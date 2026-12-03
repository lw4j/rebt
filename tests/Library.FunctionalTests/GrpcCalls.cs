using Grpc.Core;

namespace Library.FunctionalTests;

/// <summary>
/// Builds <see cref="AsyncUnaryCall{TResponse}"/> instances for mocked gRPC client methods.
/// </summary>
internal static class GrpcCalls
{
    public static AsyncUnaryCall<T> Success<T>(T response) => Create(Task.FromResult(response));

    public static AsyncUnaryCall<T> Failure<T>(StatusCode code, string detail = "") =>
        Create(Task.FromException<T>(new RpcException(new Status(code, detail))));

    private static AsyncUnaryCall<T> Create<T>(Task<T> response) => new(
        response,
        Task.FromResult(new Metadata()),
        () => Status.DefaultSuccess,
        () => [],
        () => { });
}
