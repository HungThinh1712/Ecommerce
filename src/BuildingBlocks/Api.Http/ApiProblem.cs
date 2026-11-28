namespace Ecommerce.Http;

public sealed record ApiProblem(int Status, string Title, int Code, IReadOnlyDictionary<string, string[]>? Errors);
