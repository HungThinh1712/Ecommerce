using Catalog.Application.Catalog.Categories;
using Catalog.Application.Common;
using Catalog.Domain.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

public sealed record CreateCategoryBody(string Name, string? Slug, string? Description, Guid? ParentCategoryId);
