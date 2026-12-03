using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Options;

namespace Library.Api.Grpc;

/// <summary>
/// Applies <see cref="LibraryServiceOptions.UpstreamCallTimeout"/> as the deadline of calls that do not set one,
/// so a hanging service layer cannot block API requests indefinitely.
/// </summary>
public sealed class DefaultDeadlineInterceptor(IOptions<LibraryServiceOptions> options, TimeProvider time)
    : Interceptor
{
    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        if (context.Options.Deadline == null)
        {
            var deadline = time.GetUtcNow().UtcDateTime + options.Value.UpstreamCallTimeout;
            context = new ClientInterceptorContext<TRequest, TResponse>(
                context.Method, context.Host, context.Options.WithDeadline(deadline));
        }

        return continuation(request, context);
    }
}
