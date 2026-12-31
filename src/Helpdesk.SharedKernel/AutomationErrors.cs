using Continuum.CSharpFunctionalExtensions;

using Grpc.Core;

namespace Helpdesk.SharedKernel;

/// <summary>How an automation treats a command that failed while it handled an event.</summary>
public static class AutomationErrors
{
    /// <summary>
    ///     Whether a command that failed with <paramref name="error"/> may succeed when it is retried; <see langword="false"/>
    ///     only when the event's data is invalid, the grain doesn't exist or can't take the command, or it was already done.
    /// </summary>
    public static bool IsRetryable(Error error)
        => error.GrpcStatusCode is not (StatusCode.InvalidArgument or StatusCode.OutOfRange or StatusCode.NotFound
            or StatusCode.FailedPrecondition or StatusCode.AlreadyExists);
}
