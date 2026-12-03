using Grpc.Core;
using Grpc.Net.Client.Configuration;

namespace Library.Api.Grpc;

/// <summary>
/// gRPC channel configuration for calls to the service layer.
/// </summary>
public static class UpstreamServiceConfig
{
    public const int MaxAttempts = 3;

    /// <summary>
    /// Retries transient <see cref="StatusCode.Unavailable"/> failures of all methods. Every RPC is a read-only
    /// query, so retrying is safe. All attempts share the call's deadline (see <see cref="DefaultDeadlineInterceptor"/>).
    /// </summary>
    public static ServiceConfig Create() => new()
    {
        MethodConfigs =
        {
            new MethodConfig
            {
                Names = { MethodName.Default },
                RetryPolicy = new RetryPolicy
                {
                    MaxAttempts = MaxAttempts,
                    InitialBackoff = TimeSpan.FromMilliseconds(200),
                    MaxBackoff = TimeSpan.FromSeconds(1),
                    BackoffMultiplier = 2,
                    RetryableStatusCodes = { StatusCode.Unavailable },
                },
            },
        },
    };
}
