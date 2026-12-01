using Backoffice.Web.Client.Models;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Serialization;

namespace Backoffice.Web.Api;

/// <summary>
/// What a failed API call tells the user: the title of the ProblemDetails,
/// and the messages per field when the backend refused the input.
/// </summary>
internal sealed record ApiProblem(string Title, int? Status, string? Code, IReadOnlyList<ApiFieldError> FieldErrors)
{
    public bool IsSignedOut => Status == 401;

    public static ApiProblem From(Exception error) => error switch
    {
        HttpValidationProblemDetails validation => new ApiProblem(
            validation.Title ?? "The input was refused.",
            validation.Status ?? validation.ResponseStatusCode,
            ReadCode(validation.AdditionalData),
            ReadFieldErrors(validation.Errors)),

        ProblemDetails problem => new ApiProblem(
            problem.Title ?? problem.Detail ?? TitleFor(problem.ResponseStatusCode),
            problem.Status ?? problem.ResponseStatusCode,
            ReadCode(problem.AdditionalData),
            []),

        // The backend answered with a status the OpenAPI document gives no body for,
        // or with a body the client could not read.
        ApiException api => new ApiProblem(TitleFor(api.ResponseStatusCode), api.ResponseStatusCode, null, []),

        _ => new ApiProblem("The server could not be reached.", null, null, []),
    };

    private static string TitleFor(int status) => status switch
    {
        401 => "You are not signed in.",
        403 => "You are not allowed to do this.",
        404 => "This was not found.",
        >= 200 and < 300 => "The server sent an answer the app could not read.",
        _ => $"The server answered with status {status}.",
    };

    private static string? ReadCode(IDictionary<string, object> additionalData) =>
        additionalData.TryGetValue("code", out var code) ? code as string : null;

    private static List<ApiFieldError> ReadFieldErrors(HttpValidationProblemDetails_errors? errors)
    {
        var result = new List<ApiFieldError>();
        if (errors is null)
        {
            return result;
        }

        // The errors object has no fixed properties, so Kiota hands over each field as an untyped JSON array.
        foreach (var (field, value) in errors.AdditionalData)
        {
            var messages = value switch
            {
                UntypedArray array => array.GetValue().OfType<UntypedString>().Select(message => message.GetValue() ?? "").ToArray(),
                string message => [message],
                _ => [],
            };

            if (messages.Length > 0)
            {
                result.Add(new ApiFieldError(field, messages));
            }
        }

        return result;
    }
}

internal sealed record ApiFieldError(string Field, IReadOnlyList<string> Messages);
