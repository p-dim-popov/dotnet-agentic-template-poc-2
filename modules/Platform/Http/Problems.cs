using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Kernel;

namespace Platform.Http;

public static class Problems
{
    /// <summary>Maps an expected failure to ProblemDetails. The code has the form <c>module.snake_case_error</c>.</summary>
    public static ProblemHttpResult ToProblem(this Error error) => TypedResults.Problem(
        title: error.Message,
        statusCode: error.Kind switch
        {
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status422UnprocessableEntity,
        },
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });

    /// <summary>
    /// ASP.NET Core's validation names a field as C# does: <c>Sku</c>. The frontend knows it as JSON does: <c>sku</c>.
    /// </summary>
    internal static void UseJsonFieldNames(ProblemDetailsContext context)
    {
        if (context.ProblemDetails is HttpValidationProblemDetails validation)
        {
            foreach (var (field, messages) in validation.Errors.ToList())
            {
                validation.Errors.Remove(field);
                validation.Errors[JsonFieldName(field)] = messages;
            }
        }
    }

    internal static string JsonFieldName(string name) => string.Join(
        '.', name.Split('.').Select(part => part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
}

/// <summary>
/// A failed command validator comes back in the same form as a failed request attribute:
/// <c>errors: { field: [...] }</c>.
/// </summary>
internal sealed class ValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validation)
        {
            return false;
        }

        var errors = validation.Errors
            .GroupBy(failure => Problems.JsonFieldName(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        await TypedResults.ValidationProblem(errors).ExecuteAsync(httpContext);
        return true;
    }
}
