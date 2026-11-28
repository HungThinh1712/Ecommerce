using Catalog.Domain.Enums;

namespace Catalog.Api.Contracts;

public sealed record ChangeStatusBody(ProductStatus Status);
