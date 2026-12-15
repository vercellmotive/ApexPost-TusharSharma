using ApexPost.Tracking.Domain;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ApexPost.Api.Hosting;

/// <summary>
/// One OpenAPI document per API version, made by the built-in generator from the API Explorer groups. There is no
/// second generator: Swagger UI only displays these documents.
/// </summary>
internal static class OpenApiDocuments
{
    public static IServiceCollection AddApexPostOpenApi(this IServiceCollection services)
    {
        foreach (var (documentName, _, deprecated) in ApiVersions.Documents)
        {
            services.AddOpenApi(documentName, options =>
            {
                // OpenAPI 3.0 rather than the default 3.1, because the NSwag client generator reads 3.0 fully.
                options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
                options.ShouldInclude = description => description.GroupName == documentName;
                options.AddDocumentTransformer(new DocumentInfoTransformer(documentName, deprecated));
                options.AddOperationTransformer<OperationTransformer>();
                options.AddSchemaTransformer(new EnumSchemaTransformer(documentName));
                options.AddDocumentTransformer<RequiredRequestFieldsTransformer>();
                options.AddDocumentTransformer<SecuritySchemesTransformer>();

                // Last, so it sees the descriptions every other transformer and the XML comments added.
                options.AddDocumentTransformer<LineEndingTransformer>();
            });
        }

        return services;
    }

    /// <summary>Sets the title, description, version and contact of a document.</summary>
    internal sealed class DocumentInfoTransformer(string documentName, bool deprecated) : IOpenApiDocumentTransformer
    {
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            var description = "Track ApexPost shipments and upload the scans couriers record offline. "
                + "Every error response is ProblemDetails (application/problem+json).";
            if (deprecated)
            {
                description += $" Version 1 is deprecated and will stop on {ApiVersions.V1Sunset:yyyy-MM-dd}. Move to version 2.";
            }

            document.Info = new OpenApiInfo
            {
                Title = "ApexPost Logistics API",
                Version = documentName,
                Description = description,
                Contact = new OpenApiContact
                {
                    Name = "ApexPost Platform Team",
                    Email = "platform-team@apexpost.example",
                    Url = new Uri("https://developer.apexpost.example"),
                },
            };

            // No server list: the document is the same on every machine, so the committed contract can be compared
            // with it. Swagger UI and generated clients use the address they were given.
            document.Servers = [];
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Describes the enums the same way wherever they appear. The generator otherwise takes the shape from the first
    /// property that uses an enum, which can add null as a value. In v1 the shipment status is a number and in v2 a
    /// name; the scan type is a name in both.
    /// </summary>
    internal sealed class EnumSchemaTransformer(string documentName) : IOpenApiSchemaTransformer
    {
        public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
        {
            var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
            if (type == typeof(ShipmentStatus) && documentName == "v1")
            {
                schema.Type = JsonSchemaType.Integer;
                schema.Format = "int32";
                schema.Enum = [.. Enum.GetValues<ShipmentStatus>().Select(value => (System.Text.Json.Nodes.JsonNode)(int)value)];
                schema.Description = string.Join(", ", Enum.GetValues<ShipmentStatus>().Select(value => $"{(int)value} = {value}"));
            }
            else if (type == typeof(ShipmentStatus) || type == typeof(ScanType))
            {
                schema.Type = JsonSchemaType.String;
                schema.Format = null;
                schema.Enum = [.. Enum.GetNames(type).Select(name => (System.Text.Json.Nodes.JsonNode)name)];
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Request DTO properties are nullable so that a missing value fails [Required] instead of becoming 0. In the
    /// document a required request field must not be null, so the null option is removed there. Responses keep
    /// theirs: a required response field such as latestScan is always present but can be null. This runs on the
    /// finished document, after the generator has written nullable references as "oneOf null or the reference".
    /// </summary>
    internal sealed class RequiredRequestFieldsTransformer : IOpenApiDocumentTransformer
    {
        private static readonly HashSet<string> RequestSchemas =
        [
            nameof(Contracts.CreateShipmentRequest),
            nameof(Contracts.UpdateShipmentRequest),
            nameof(Contracts.UpdateStatusRequest),
            nameof(Contracts.ScanUploadRequest),
            nameof(Contracts.ScanUploadItem),
            nameof(Contracts.V2.SignInRequest),
        ];

        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            foreach (var (schemaName, schema) in document.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>())
            {
                if (!RequestSchemas.Contains(schemaName) || schema is not OpenApiSchema { Properties: { } properties, Required: { } required })
                {
                    continue;
                }

                foreach (var name in required)
                {
                    switch (properties[name])
                    {
                        case OpenApiSchema { OneOf.Count: > 0 } wrapper when wrapper.OneOf.OfType<OpenApiSchemaReference>().SingleOrDefault() is { } reference:
                            properties[name] = reference;
                            break;
                        case OpenApiSchema { Type: { } propertyType } property:
                            property.Type = propertyType & ~JsonSchemaType.Null;
                            break;
                    }
                }
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Declares the two ways to authenticate. Swagger UI shows an Authorize button for each: paste a token from
    /// /dev/token for Bearer, or a partner key for ApiKey.
    /// </summary>
    internal sealed class SecuritySchemesTransformer : IOpenApiDocumentTransformer
    {
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "A JWT access token. In Development, get one from POST /dev/token.",
            };
            if (document.Paths.Keys.Any(path => path.Contains("/partner/", StringComparison.Ordinal)))
            {
                document.Components.SecuritySchemes[ApiKeyScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    Name = Security.PartnerApiKeyFilter.HeaderName,
                    In = ParameterLocation.Header,
                    Description = "A partner API key, for the read-only partner route.",
                };
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Week 6, DEBUGGING-LOG investigation 1. Multi-line XML comments keep the line endings of the source file, so on
    /// a Windows checkout (core.autocrlf=true) a description contained "\r\n" and the served document differed from the
    /// committed contract, which was made on a checkout with "\n". The document must be the same on every machine, so
    /// every description is normalised to "\n".
    /// </summary>
    internal sealed class LineEndingTransformer : IOpenApiDocumentTransformer
    {
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            if (document.Info is { } info)
            {
                info.Description = Normalise(info.Description);
            }

            foreach (var path in document.Paths.Values.OfType<OpenApiPathItem>())
            {
                path.Description = Normalise(path.Description);
                foreach (var operation in path.Operations?.Values.AsEnumerable() ?? [])
                {
                    NormaliseOperation(operation);
                }
            }

            var visited = new HashSet<OpenApiSchema>(ReferenceEqualityComparer.Instance);
            foreach (var schema in document.Components?.Schemas?.Values ?? [])
            {
                NormaliseSchema(schema, visited);
            }

            return Task.CompletedTask;
        }

        internal static string? Normalise(string? text) => text?.ReplaceLineEndings("\n");

        private static void NormaliseOperation(OpenApiOperation operation)
        {
            operation.Summary = Normalise(operation.Summary);
            operation.Description = Normalise(operation.Description);
            foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
            {
                parameter.Description = Normalise(parameter.Description);
            }

            if (operation.RequestBody is OpenApiRequestBody body)
            {
                body.Description = Normalise(body.Description);
            }

            foreach (var response in operation.Responses?.Values.OfType<OpenApiResponse>() ?? [])
            {
                response.Description = Normalise(response.Description);
            }
        }

        private static void NormaliseSchema(IOpenApiSchema? candidate, HashSet<OpenApiSchema> visited)
        {
            // References point at component schemas, which are normalised where they are defined.
            if (candidate is not OpenApiSchema schema || !visited.Add(schema))
            {
                return;
            }

            schema.Description = Normalise(schema.Description);
            foreach (var child in (schema.Properties?.Values ?? []).Concat(schema.AllOf ?? []).Concat(schema.OneOf ?? []).Concat(schema.AnyOf ?? []))
            {
                NormaliseSchema(child, visited);
            }

            NormaliseSchema(schema.Items, visited);
        }
    }

    private const string BearerScheme = "Bearer";
    private const string ApiKeyScheme = "ApiKey";

    /// <summary>
    /// Marks the operations of a deprecated version, gives the tracking number its format, and says which security
    /// scheme each operation needs.
    /// </summary>
    internal sealed class OperationTransformer : IOpenApiOperationTransformer
    {
        public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
        {
            if (context.Description.IsDeprecated)
            {
                operation.Deprecated = true;
            }

            // Anonymous routes are the partner route, which takes an API key, and sign-in, which takes nothing.
            var anonymous = context.Description.ActionDescriptor.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any();
            var partner = context.Description.RelativePath?.Contains("/partner/", StringComparison.Ordinal) == true;
            if (!anonymous || partner)
            {
                var scheme = anonymous ? ApiKeyScheme : BearerScheme;
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(scheme, context.Document)] = [] });
            }

            // The route constraint is invisible to the generator, so the pattern is added here.
            foreach (var parameter in operation.Parameters ?? [])
            {
                if (parameter is OpenApiParameter { Name: "trackingNumber", Schema: OpenApiSchema schema } named)
                {
                    schema.Pattern = TrackingNumber.Pattern;
                    named.Description ??= "The tracking number, APX- followed by eight digits.";
                }
            }

            return Task.CompletedTask;
        }
    }
}
