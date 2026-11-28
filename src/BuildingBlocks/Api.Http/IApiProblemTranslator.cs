using System.Diagnostics;
using FluentValidation;
using Serilog.Context;

namespace Ecommerce.Http;

public interface IApiProblemTranslator
{
    ApiProblem? Translate(Exception exception);
}
