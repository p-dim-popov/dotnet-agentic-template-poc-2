using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Platform.Http;

public static class OpenApiDocuments
{
    /// <summary>The document of an app carries the app's name in lower case: <c>backoffice</c>.</summary>
    public static string NameOf(string app) => app.ToLowerInvariant();
}

/// <summary>Sets the operation id to the name of the slice.</summary>
internal sealed class OperationIdTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<OperationName>().LastOrDefault() is { } name)
        {
            operation.OperationId = name.Value;
        }

        return Task.CompletedTask;
    }
}
