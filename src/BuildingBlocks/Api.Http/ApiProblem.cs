using System.Diagnostics;
using FluentValidation;
using Serilog.Context;

namespace Ecommerce.Http;

public sealed record ApiProblem(int Status, string Title, string Code, IReadOnlyDictionary<string, string[]>? Errors);
