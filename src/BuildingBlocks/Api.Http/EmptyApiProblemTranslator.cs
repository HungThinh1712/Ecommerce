using System.Diagnostics;
using FluentValidation;
using Serilog.Context;

namespace Ecommerce.Http;

public sealed class EmptyApiProblemTranslator : IApiProblemTranslator
{
    public ApiProblem? Translate(Exception exception) => null;
}
