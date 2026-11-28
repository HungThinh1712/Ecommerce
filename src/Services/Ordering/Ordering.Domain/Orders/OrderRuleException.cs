namespace Ordering.Domain.Orders;

public sealed class OrderRuleException : Exception
{
    public int Code { get; }

    public OrderRuleException(int code, string message) : base(message) => Code = code;
}
