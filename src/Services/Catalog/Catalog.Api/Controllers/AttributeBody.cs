using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Catalog.Attributes;
using Catalog.Application.Catalog.Inventory;
using Catalog.Application.Catalog.Products;
using Catalog.Application.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

public sealed record AttributeBody(string Name, string Code, AttributeDataType DataType, bool IsRequired, int SortOrder);
