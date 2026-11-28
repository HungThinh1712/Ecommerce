using Ecommerce.Http;
using Identity.Application.Common;

namespace Identity.Api.Security;

public sealed class IdentityProblemTranslator : IApiProblemTranslator
{
    public ApiProblem? Translate(Exception exception)
    {
        if (exception is CommitAndThrowException commit)
            exception = commit.Failure;

        return exception is AppException app
            ? new ApiProblem(app.StatusCode, app.Message, app.Code, null)
            : null;
    }
}
