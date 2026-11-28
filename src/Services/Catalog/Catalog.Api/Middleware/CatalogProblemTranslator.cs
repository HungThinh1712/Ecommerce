using Catalog.Infrastructure.Exceptions;
using Ecommerce.Http;

namespace Catalog.Api.Middleware;

public sealed class CatalogProblemTranslator : IApiProblemTranslator
{
    private readonly IExceptionTranslator _translator;

    public CatalogProblemTranslator(IExceptionTranslator translator) => _translator = translator;

    public ApiProblem? Translate(Exception exception)
    {
        var translated = _translator.Translate(exception);
        return translated is null
            ? null
            : new ApiProblem(translated.Status, translated.Title, translated.Code, translated.Errors);
    }
}
