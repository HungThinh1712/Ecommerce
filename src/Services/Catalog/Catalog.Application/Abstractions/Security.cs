namespace Catalog.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
    bool CanViewUnpublished { get; }
    bool HasPermission(string permission);
}
