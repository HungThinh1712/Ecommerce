namespace Identity.Application.Common;

public sealed class CommitAndThrowException : Exception
{
    public Exception Failure { get; }

    public CommitAndThrowException(Exception failure) : base(failure.Message, failure) => Failure = failure;
}
