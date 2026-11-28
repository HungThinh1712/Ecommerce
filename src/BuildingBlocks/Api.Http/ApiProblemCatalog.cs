using FluentValidation;

namespace Ecommerce.Http;

public static class ApiProblemCatalog
{
    public static IReadOnlyDictionary<string, string[]> FieldErrors(ValidationException exception) =>
        exception.Errors
            .GroupBy(error => ToCamelCase(error.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray());

    public static ApiProblem From(Exception exception, IApiProblemTranslator translator, ApiService service)
    {
        if (exception is ValidationException validation)
            return new ApiProblem(StatusCodes.Status400BadRequest, "One or more validation errors occurred.", service.Code(ApiService.Validation), FieldErrors(validation));

        if (exception is ApiException api)
            return new ApiProblem(api.StatusCode, api.Message, api.Code, api.Errors);

        return translator.Translate(exception)
            ?? new ApiProblem(StatusCodes.Status500InternalServerError, "An unexpected error occurred.", service.Code(ApiService.Unexpected), null);
    }

    private static string ToCamelCase(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;

        return string.Join('.', name.Split('.').Select(segment =>
        {
            if (segment.Length == 0 || char.IsLower(segment[0]))
                return segment;

            return char.ToLowerInvariant(segment[0]) + segment[1..];
        }));
    }
}
