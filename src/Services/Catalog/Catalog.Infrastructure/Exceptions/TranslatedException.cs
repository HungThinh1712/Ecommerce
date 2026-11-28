using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace Catalog.Infrastructure.Exceptions;

public sealed record TranslatedException(int Status, string Title, string Code, IReadOnlyDictionary<string, string[]>? Errors);
